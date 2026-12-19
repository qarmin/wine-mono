//
// EventSource.cs
//
// Authors:
//	Marek Safar  <marek.safar@gmail.com>
//	Frederik Carlier <frederik.carlier@quamotion.mobi>
//
// Copyright (C) 2014 Xamarin Inc (http://www.xamarin.com)
// Copyrithg (C) 2015 Quamotion (http://quamotion.mobi)
//
// Permission is hereby granted, free of charge, to any person obtaining
// a copy of this software and associated documentation files (the
// "Software"), to deal in the Software without restriction, including
// without limitation the rights to use, copy, modify, merge, publish,
// distribute, sublicense, and/or sell copies of the Software, and to
// permit persons to whom the Software is furnished to do so, subject to
// the following conditions:
//
// The above copyright notice and this permission notice shall be
// included in all copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
// EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF
// MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND
// NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE
// LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION
// OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION
// WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
//

using System.Collections.Generic;

namespace System.Diagnostics.Tracing
{
	public class EventSource : IDisposable
	{
		protected internal struct EventData
		{
			public IntPtr DataPointer { get; set; }
			public int Size { get; set; }
			internal int Reserved { get; set; }
		}

		static readonly byte[] GuidNamespace = { 0x48, 0x2C, 0x2D, 0xB2, 0xC3, 0x90, 0x47, 0xC8, 0x87, 0xF8, 0x1A, 0x15, 0xBF, 0xC1, 0x30, 0xFB };
		const int GuidLength = 16;
		const int GuidVersionByte = 7;
		const byte GuidVersionMask = 0x0F;
		const byte GuidVersion5 = 0x50;

		Guid guid;

		static EventSourceAttribute GetAttribute (Type eventSourceType)
		{
			var attributes = eventSourceType.GetCustomAttributes (typeof (EventSourceAttribute), false);
			return attributes.Length > 0 ? (EventSourceAttribute) attributes [0] : null;
		}

		// Name-based GUID the Framework derives for an event source without an explicit Guid
		static Guid GenerateGuidFromName (string name)
		{
			byte[] nameBytes = System.Text.Encoding.BigEndianUnicode.GetBytes (name.ToUpperInvariant ());
			var input = new byte [GuidNamespace.Length + nameBytes.Length];
			Buffer.BlockCopy (GuidNamespace, 0, input, 0, GuidNamespace.Length);
			Buffer.BlockCopy (nameBytes, 0, input, GuidNamespace.Length, nameBytes.Length);
			byte[] hash;
			using (var sha1 = new System.Security.Cryptography.SHA1Managed ())
				hash = sha1.ComputeHash (input);
			var bytes = new byte [GuidLength];
			Buffer.BlockCopy (hash, 0, bytes, 0, GuidLength);
			bytes [GuidVersionByte] = (byte) ((bytes [GuidVersionByte] & GuidVersionMask) | GuidVersion5);
			return new Guid (bytes);
		}

		void Initialize (string name, Guid explicitGuid)
		{
			Name = name;
			guid = explicitGuid != Guid.Empty ? explicitGuid : GenerateGuidFromName (name);
		}

		protected EventSource ()
		{
			var attribute = GetAttribute (this.GetType ());
			Initialize (attribute != null && attribute.Name != null ? attribute.Name : this.GetType ().Name,
				attribute != null && attribute.Guid != null ? new Guid (attribute.Guid) : Guid.Empty);
		}

		protected EventSource (bool throwOnEventWriteErrors)
			: this ()
		{
		}

		protected EventSource (EventSourceSettings settings)
			: this ()
		{
			this.Settings = settings;
		}

		protected EventSource (EventSourceSettings settings, params string[] traits)
			: this (settings)
		{
		}

		public EventSource (string eventSourceName)
			: this (eventSourceName, EventSourceSettings.Default)
		{
		}

		public EventSource (string eventSourceName, EventSourceSettings config)
		{
			if (eventSourceName == null)
				throw new ArgumentNullException ("eventSourceName");
			Initialize (eventSourceName, Guid.Empty);
			if ((config & (EventSourceSettings.EtwManifestEventFormat | EventSourceSettings.EtwSelfDescribingEventFormat)) == 0)
				config |= EventSourceSettings.EtwSelfDescribingEventFormat;
			this.Settings = config;
		}

		public EventSource (string eventSourceName, EventSourceSettings config, params string[] traits)
			: this (eventSourceName, config)
		{
		}

		internal EventSource (Guid eventSourceGuid, string eventSourceName)
			: this (eventSourceName)
		{
			if (eventSourceGuid != Guid.Empty)
				guid = eventSourceGuid;
		}

		~EventSource ()
		{
			Dispose (false);
		}

		public Exception ConstructionException
		{
			get { return null; }
		}

		public static Guid CurrentThreadActivityId
		{
			get { return Guid.Empty; }
		}

		public Guid Guid
		{
			get { return guid; }
		}

		public string Name
		{
			get;
			private set;
		}

		public EventSourceSettings Settings
		{
			get;
			private set;
		}

		public bool IsEnabled ()
		{
			return false;
		}

		public bool IsEnabled (EventLevel level, EventKeywords keywords)
		{
			return false;
		}

		public bool IsEnabled (EventLevel level, EventKeywords keywords, EventChannel channel)
		{
			return false;
		}

		public void Dispose ()
		{
			Dispose (true);
			GC.SuppressFinalize (this);
		}

		public string GetTrait (string key)
		{
			return null;
		}

		public void Write (string eventName)
		{
		}

		public void Write (string eventName, EventSourceOptions options)
		{
		}

		public void Write<T> (string eventName, T data)
		{
		}

		public void Write<T> (string eventName, EventSourceOptions options, T data)
		{
		}

		[CLSCompliant (false)]
		public void Write<T> (string eventName, ref EventSourceOptions options, ref T data)
		{
		}

		public void Write<T> (string eventName, ref EventSourceOptions options, ref Guid activityId, ref Guid relatedActivityId, ref T data)
		{
		}

		protected virtual void Dispose (bool disposing)
		{
		}

		protected virtual void OnEventCommand (EventCommandEventArgs command)
		{
		}

		internal void ReportOutOfBandMessage (string msg, bool flush)
		{
		}

		protected void WriteEvent (int eventId)
		{
			WriteEvent (eventId, new object[] { } );
		}

		protected void WriteEvent (int eventId, byte[] arg1)
		{
			WriteEvent (eventId, new object[] { arg1 } );
		}

		protected void WriteEvent (int eventId, int arg1)
		{
			WriteEvent (eventId, new object[] { arg1 } );
		}

		protected void WriteEvent (int eventId, string arg1)
		{
			WriteEvent (eventId, new object[] { arg1 } );
		}

		protected void WriteEvent (int eventId, int arg1, int arg2)
		{
			WriteEvent (eventId, new object[] { arg1, arg2 } );
		}

		protected void WriteEvent (int eventId, int arg1, int arg2, int arg3)
		{
			WriteEvent (eventId, new object[] { arg1, arg2, arg3 } );
		}

		protected void WriteEvent (int eventId, int arg1, string arg2)
		{
			WriteEvent (eventId, new object[] { arg1, arg2 } );
		}

		protected void WriteEvent (int eventId, long arg1)
		{
			WriteEvent (eventId, new object[] { arg1 } );
		}

		protected void WriteEvent (int eventId, long arg1, byte[] arg2)
		{
			WriteEvent (eventId, new object[] { arg1, arg2 } );
		}

		protected void WriteEvent (int eventId, long arg1, long arg2)
		{
			WriteEvent (eventId, new object[] { arg1, arg2 } );
		}

		protected void WriteEvent (int eventId, long arg1, long arg2, long arg3)
		{
			WriteEvent (eventId, new object[] { arg1, arg2, arg3 } );
		}

		protected void WriteEvent (int eventId, long arg1, string arg2)
		{
			WriteEvent (eventId, new object[] { arg1, arg2 } );
		}

		protected void WriteEvent (int eventId, params object[] args)
		{
		}

		protected void WriteEvent (int eventId, string arg1, int arg2)
		{
			WriteEvent (eventId, new object[] { arg1, arg2 } );
		}

		protected void WriteEvent (int eventId, string arg1, int arg2, int arg3)
		{
			WriteEvent (eventId, new object[] { arg1, arg2, arg3 } );
		}

		protected void WriteEvent (int eventId, string arg1, long arg2)
		{
			WriteEvent (eventId, new object[] { arg1, arg2 } );
		}

		protected void WriteEvent (int eventId, string arg1, string arg2)
		{
			WriteEvent (eventId, new object[] { arg1, arg2 } );
		}

		protected void WriteEvent (int eventId, string arg1, string arg2, string arg3)
		{
			WriteEvent (eventId, new object[] { arg1, arg2, arg3 } );
		}

		[CLSCompliant (false)]
		protected unsafe void WriteEventCore (int eventId, int eventDataCount, EventData* data)
		{
		}

		protected unsafe void WriteEventWithRelatedActivityId (int eventId, Guid relatedActivityId, params object[] args)
		{
		}

		[CLSCompliant (false)]
		protected unsafe void WriteEventWithRelatedActivityIdCore (int eventId, Guid* relatedActivityId, int eventDataCount, EventSource.EventData* data)
		{
		}

//		[MonoTODO]
		public event EventHandler<EventCommandEventArgs> EventCommandExecuted
		{
#if WASM
			add { throw new PlatformNotSupportedException (); }
			remove { throw new PlatformNotSupportedException (); }
#else
			add { throw new NotImplementedException (); }
			remove { throw new NotImplementedException (); }
#endif
		}

//		[MonoTODO]
		public static string GenerateManifest (Type eventSourceType, string assemblyPathToIncludeInManifest)
		{
#if WASM
			throw new PlatformNotSupportedException ();
#else
			throw new NotImplementedException ();
#endif
		}

//		[MonoTODO]
		public static string GenerateManifest (Type eventSourceType, string assemblyPathToIncludeInManifest, EventManifestOptions flags)
		{
#if WASM
			throw new PlatformNotSupportedException ();
#else
			throw new NotImplementedException ();
#endif
		}

//		[MonoTODO]
		public static Guid GetGuid (Type eventSourceType)
		{
			if (eventSourceType == null)
				throw new ArgumentNullException ("eventSourceType");
			var attribute = GetAttribute (eventSourceType);
			if (attribute != null && attribute.Guid != null)
				return new Guid (attribute.Guid);
			return GenerateGuidFromName (GetName (eventSourceType));
		}

//		[MonoTODO]
		public static string GetName (Type eventSourceType)
		{
			if (eventSourceType == null)
				throw new ArgumentNullException ("eventSourceType");
			var attribute = GetAttribute (eventSourceType);
			return attribute != null && attribute.Name != null ? attribute.Name : eventSourceType.Name;
		}

//		[MonoTODO]
		public static IEnumerable<EventSource> GetSources ()
		{
#if WASM
			throw new PlatformNotSupportedException ();
#else
			throw new NotImplementedException ();
#endif
		}

//		[MonoTODO]
		public static void SendCommand (EventSource eventSource, EventCommand command, IDictionary<string, string> commandArguments)
		{
#if WASM
			throw new PlatformNotSupportedException ();
#else
			throw new NotImplementedException ();
#endif
		}

//		[MonoTODO]
		public static void SetCurrentThreadActivityId (Guid activityId)
		{
#if WASM
			throw new PlatformNotSupportedException ();
#else
			throw new NotImplementedException ();
#endif
		}

//		[MonoTODO]
		public static void SetCurrentThreadActivityId (Guid activityId, out Guid oldActivityThatWillContinue)
		{
#if WASM
			throw new PlatformNotSupportedException ();
#else
			throw new NotImplementedException ();
#endif
		}
	}
}

