//
// System.IO.WindowsWatcher.cs: FileSystemWatcher on top of ReadDirectoryChangesW (what the .NET Framework uses)
//

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;

namespace System.IO {
	sealed class WindowsWatcher : IFileWatcher {
		static WindowsWatcher instance;
		readonly Dictionary<FileSystemWatcher, Session> sessions = new Dictionary<FileSystemWatcher, Session> ();

		const uint FILE_LIST_DIRECTORY = 1;
		const uint FILE_SHARE_ALL = 7;
		const uint OPEN_EXISTING = 3;
		const uint FILE_FLAG_BACKUP_SEMANTICS = 0x02000000;
		const uint FILE_FLAG_OVERLAPPED = 0x40000000;
		const int ERROR_IO_PENDING = 997;
		const uint WAIT_OBJECT_0 = 0;

		[DllImport ("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
		static extern IntPtr CreateFileW (string name, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);

		[DllImport ("kernel32.dll", SetLastError = true)]
		static extern bool ReadDirectoryChangesW (IntPtr dir, IntPtr buffer, int size, bool subtree, int filter, out int returned, IntPtr overlapped, IntPtr completion);

		[DllImport ("kernel32.dll", SetLastError = true)]
		static extern bool GetOverlappedResult (IntPtr file, IntPtr overlapped, out int transferred, bool wait);

		[DllImport ("kernel32.dll", SetLastError = true)]
		static extern bool CancelIoEx (IntPtr file, IntPtr overlapped);

		[DllImport ("kernel32.dll", SetLastError = true)]
		static extern IntPtr CreateEventW (IntPtr attributes, bool manualReset, bool initialState, string name);

		[DllImport ("kernel32.dll", SetLastError = true)]
		static extern bool ResetEvent (IntPtr handle);

		[DllImport ("kernel32.dll", SetLastError = true)]
		static extern bool SetEvent (IntPtr handle);

		[DllImport ("kernel32.dll", SetLastError = true)]
		static extern bool CloseHandle (IntPtr handle);

		[DllImport ("kernel32.dll", SetLastError = true)]
		static extern uint WaitForMultipleObjects (uint count, IntPtr [] handles, bool waitAll, uint milliseconds);

		public static bool GetInstance (out IFileWatcher watcher)
		{
			if (instance == null)
				instance = new WindowsWatcher ();
			watcher = instance;
			return true;
		}

		public void StartDispatching (object handle)
		{
			var fsw = (FileSystemWatcher) handle;
			Session session;
			lock (sessions) {
				if (sessions.TryGetValue (fsw, out session))
					return;
				session = new Session (fsw);
				sessions [fsw] = session;
			}
			session.Start ();
		}

		public void StopDispatching (object handle)
		{
			var fsw = (FileSystemWatcher) handle;
			Session session;
			lock (sessions) {
				if (!sessions.TryGetValue (fsw, out session))
					return;
				sessions.Remove (fsw);
			}
			session.Stop ();
		}

		public void Dispose (object handle)
		{
			StopDispatching (handle);
		}

		sealed class Session {
			readonly FileSystemWatcher fsw;
			IntPtr dir = new IntPtr (-1);
			IntPtr stopEvent, readEvent, overlapped, buffer;
			int bufferSize;
			Thread thread;

			public Session (FileSystemWatcher fsw)
			{
				this.fsw = fsw;
			}

			public void Start ()
			{
				string path = fsw.FullPath;
				dir = CreateFileW (path, FILE_LIST_DIRECTORY, FILE_SHARE_ALL, IntPtr.Zero, OPEN_EXISTING, FILE_FLAG_BACKUP_SEMANTICS | FILE_FLAG_OVERLAPPED, IntPtr.Zero);
				if (dir == new IntPtr (-1))
					throw new ArgumentException ("The directory name " + path + " is invalid.");

				bufferSize = Math.Max (4096, fsw.InternalBufferSize) & ~3;
				buffer = Marshal.AllocHGlobal (bufferSize);
				overlapped = Marshal.AllocHGlobal (64);
				stopEvent = CreateEventW (IntPtr.Zero, true, false, null);
				readEvent = CreateEventW (IntPtr.Zero, true, false, null);
				if (!IssueRead ())
					throw new ArgumentException ("The directory name " + path + " is invalid.");
				thread = new Thread (Run) { IsBackground = true, Name = "FileSystemWatcher " + path };
				thread.Start ();
			}

			public void Stop ()
			{
				if (thread == null)
					return;
				SetEvent (stopEvent);
				if (Thread.CurrentThread != thread)
					thread.Join (2000);
			}

			void Cleanup ()
			{
				CloseHandle (dir);
				CloseHandle (readEvent);
				CloseHandle (stopEvent);
				Marshal.FreeHGlobal (buffer);
				Marshal.FreeHGlobal (overlapped);
			}

			bool Matches (string name)
			{
				return fsw.Pattern.IsMatch (name, true);
			}

			void Dispatch (FileAction action, string name, ref RenamedEventArgs renamed)
			{
				fsw.DispatchEvents (action, name, ref renamed);
				lock (fsw) {
					if (fsw.Waiting) {
						fsw.Waiting = false;
						System.Threading.Monitor.PulseAll (fsw);
					}
				}
			}

			bool IssueRead ()
			{
				for (int i = 0; i < 64; i += 4)
					Marshal.WriteInt32 (overlapped, i, 0);
				Marshal.WriteIntPtr (overlapped, 2 * IntPtr.Size + 8, readEvent);
				ResetEvent (readEvent);
				int ignored;
				return ReadDirectoryChangesW (dir, buffer, bufferSize, fsw.IncludeSubdirectories, (int) fsw.NotifyFilter, out ignored, overlapped, IntPtr.Zero) || Marshal.GetLastWin32Error () == ERROR_IO_PENDING;
			}

			void Run ()
			{
				try {
					IntPtr [] waits = new IntPtr [] { stopEvent, readEvent };
					while (true) {
						if (WaitForMultipleObjects (2, waits, false, 0xFFFFFFFF) == WAIT_OBJECT_0) {
							CancelIoEx (dir, overlapped);
							int dummy;
							GetOverlappedResult (dir, overlapped, out dummy, true);
							return;
						}

						int bytes;
						if (!GetOverlappedResult (dir, overlapped, out bytes, false)) {
							fsw.DispatchErrorEvents (new ErrorEventArgs (new Win32Exception (Marshal.GetLastWin32Error ())));
							return;
						}
						if (bytes == 0)
							fsw.DispatchErrorEvents (new ErrorEventArgs (new InternalBufferOverflowException ("Too many changes at once in directory:" + fsw.FullPath + ".")));
						else
							ParseBuffer ();
						if (!IssueRead ()) {
							fsw.DispatchErrorEvents (new ErrorEventArgs (new Win32Exception (Marshal.GetLastWin32Error ())));
							return;
						}
					}
				} catch (ThreadAbortException) {
				} finally {
					Cleanup ();
				}
			}

			void ParseBuffer ()
			{
				int offset = 0;
				string oldName = null;
				RenamedEventArgs renamed = null;
				while (true) {
					int next = Marshal.ReadInt32 (buffer, offset);
					int action = Marshal.ReadInt32 (buffer, offset + 4);
					int nameBytes = Marshal.ReadInt32 (buffer, offset + 8);
					string name = Marshal.PtrToStringUni (buffer + offset + 12, nameBytes / 2);
					switch (action) {
					case 1:
						if (Matches (name))
							Dispatch (FileAction.Added, name, ref renamed);
						break;
					case 2:
						if (Matches (name))
							Dispatch (FileAction.Removed, name, ref renamed);
						break;
					case 3:
						if (Matches (name))
							Dispatch (FileAction.Modified, name, ref renamed);
						break;
					case 4:
						oldName = name;
						break;
					case 5:
						if (oldName != null && (Matches (oldName) || Matches (name)))
							fsw.DispatchRenamed (oldName, name);
						oldName = null;
						break;
					}
					if (next == 0)
						break;
					offset += next;
				}
			}
		}
	}
}
