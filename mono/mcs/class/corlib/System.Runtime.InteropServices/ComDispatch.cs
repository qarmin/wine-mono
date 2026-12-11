using System.Reflection;
using System.Runtime.CompilerServices;

#if FEATURE_COMINTEROP
namespace System.Runtime.InteropServices
{
	// Late-bound IDispatch::Invoke for Type.InvokeMember on COM objects.
	static class ComDispatch
	{
		const int DISPATCH_METHOD = 1, DISPATCH_PROPERTYGET = 2, DISPATCH_PROPERTYPUT = 4, DISPATCH_PROPERTYPUTREF = 8;
		const int DISPID_PROPERTYPUT = -3;
		const int DISP_E_EXCEPTION = unchecked ((int)0x80020009);

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate int GetIDsOfNamesFn (IntPtr self, ref Guid riid, [In, MarshalAs (UnmanagedType.LPArray, ArraySubType = UnmanagedType.LPWStr)] string[] names, uint cNames, int lcid, [Out, MarshalAs (UnmanagedType.LPArray, SizeParamIndex = 2)] int[] dispIds);

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate int InvokeFn (IntPtr self, int dispId, ref Guid riid, int lcid, ushort flags, IntPtr dispParams, IntPtr result, IntPtr excepInfo, out uint argErr);

		[StructLayout (LayoutKind.Sequential)]
		struct EXCEPINFO
		{
			public short wCode;
			public short wReserved;
			public IntPtr bstrSource;
			public IntPtr bstrDescription;
			public IntPtr bstrHelpFile;
			public int dwHelpContext;
			public IntPtr pvReserved;
			public IntPtr pfnDeferredFillIn;
			public int scode;
		}

		[DllImport ("oleaut32.dll")]
		static extern int VariantClear (IntPtr variant);

		static T Slot<T> (IntPtr pDisp, int index) where T : class
		{
			IntPtr vtbl = Marshal.ReadIntPtr (pDisp);
			return (T)(object)Marshal.GetDelegateForFunctionPointer (Marshal.ReadIntPtr (vtbl, index * IntPtr.Size), typeof (T));
		}

		public static object InvokeDispMethod (object target, string name, BindingFlags flags, object[] args, int lcid, string[] namedParams)
		{
			if (args == null)
				args = new object[0];
			int namedCount = namedParams == null ? 0 : namedParams.Length;

			int dispFlags = 0;
			if ((flags & BindingFlags.InvokeMethod) != 0) dispFlags |= DISPATCH_METHOD;
			if ((flags & BindingFlags.GetProperty) != 0) dispFlags |= DISPATCH_PROPERTYGET;
			if ((flags & (BindingFlags.SetProperty | BindingFlags.PutDispProperty)) != 0) dispFlags |= DISPATCH_PROPERTYPUT;
			if ((flags & BindingFlags.PutRefDispProperty) != 0) dispFlags |= DISPATCH_PROPERTYPUTREF;
			bool isPut = (dispFlags & (DISPATCH_PROPERTYPUT | DISPATCH_PROPERTYPUTREF)) != 0;

			IntPtr pDisp = Marshal.GetIDispatchForObject (target);
			int variantSize = 8 + 2 * IntPtr.Size;
			IntPtr argv = IntPtr.Zero, dispParams = IntPtr.Zero, namedIds = IntPtr.Zero, result = IntPtr.Zero, excep = IntPtr.Zero;
			int filled = 0;
			try {
				Guid iidNull = Guid.Empty;
				var names = new string[1 + namedCount];
				names[0] = name;
				for (int i = 0; i < namedCount; i++)
					names[1 + i] = namedParams[i];
				var ids = new int[names.Length];
				int hr = Slot<GetIDsOfNamesFn> (pDisp, 5) (pDisp, ref iidNull, names, (uint)names.Length, lcid, ids);
				if (hr < 0)
					throw new COMException (Marshal.GetExceptionForHR (hr).Message, hr);

				int putNamed = isPut ? 1 : 0;
				int cNamed = namedCount + putNamed;
				argv = Marshal.AllocCoTaskMem (Math.Max (1, args.Length) * variantSize);
				for (int i = 0; i < args.Length; i++)
					Marshal.WriteInt64 (argv, i * variantSize, 0);
				// named arguments come first in rgvarg, the positional ones follow in reverse order
				int pos = 0;
				if (isPut && args.Length > 0 && namedCount == 0) {
					Marshal.GetNativeVariantForObject (args[args.Length - 1], argv);
					filled = 1;
				} else {
					for (int i = 0; i < namedCount && i < args.Length; i++, pos++)
						Marshal.GetNativeVariantForObject (args[i], argv + pos * variantSize);
					for (int i = args.Length - 1; i >= namedCount; i--, pos++)
						Marshal.GetNativeVariantForObject (args[i], argv + pos * variantSize);
					filled = pos;
				}
				if (isPut && namedCount == 0 && args.Length > 1) {
					for (int i = args.Length - 2, p = 1; i >= 0; i--, p++)
						Marshal.GetNativeVariantForObject (args[i], argv + p * variantSize);
					filled = args.Length;
				}

				namedIds = Marshal.AllocCoTaskMem (Math.Max (1, cNamed) * 4);
				int n = 0;
				if (isPut)
					Marshal.WriteInt32 (namedIds, n++ * 4, DISPID_PROPERTYPUT);
				for (int i = 0; i < namedCount; i++)
					Marshal.WriteInt32 (namedIds, n++ * 4, ids[1 + i]);

				dispParams = Marshal.AllocCoTaskMem (2 * IntPtr.Size + 8);
				Marshal.WriteIntPtr (dispParams, 0, argv);
				Marshal.WriteIntPtr (dispParams, IntPtr.Size, cNamed == 0 ? IntPtr.Zero : namedIds);
				Marshal.WriteInt32 (dispParams, 2 * IntPtr.Size, args.Length);
				Marshal.WriteInt32 (dispParams, 2 * IntPtr.Size + 4, cNamed);

				result = Marshal.AllocCoTaskMem (variantSize);
				for (int i = 0; i < variantSize; i += 4)
					Marshal.WriteInt32 (result, i, 0);
				excep = Marshal.AllocCoTaskMem (Marshal.SizeOf (typeof (EXCEPINFO)));
				Marshal.StructureToPtr (new EXCEPINFO (), excep, false);

				uint argErr;
				hr = Slot<InvokeFn> (pDisp, 6) (pDisp, ids[0], ref iidNull, lcid, (ushort)dispFlags, dispParams, isPut ? IntPtr.Zero : result, excep, out argErr);
				if (hr == DISP_E_EXCEPTION) {
					var info = (EXCEPINFO)Marshal.PtrToStructure (excep, typeof (EXCEPINFO));
					string desc = info.bstrDescription == IntPtr.Zero ? null : Marshal.PtrToStringBSTR (info.bstrDescription);
					int code = info.scode != 0 ? info.scode : info.wCode;
					if (info.bstrSource != IntPtr.Zero) Marshal.FreeBSTR (info.bstrSource);
					if (info.bstrDescription != IntPtr.Zero) Marshal.FreeBSTR (info.bstrDescription);
					if (info.bstrHelpFile != IntPtr.Zero) Marshal.FreeBSTR (info.bstrHelpFile);
					throw new TargetInvocationException (new COMException (desc, code));
				}
				if (hr < 0)
					throw new TargetInvocationException (new COMException (Marshal.GetExceptionForHR (hr).Message, hr));

				return isPut ? null : Marshal.GetObjectForNativeVariant (result);
			} finally {
				for (int i = 0; i < filled; i++)
					VariantClear (argv + i * variantSize);
				if (result != IntPtr.Zero) { VariantClear (result); Marshal.FreeCoTaskMem (result); }
				if (argv != IntPtr.Zero) Marshal.FreeCoTaskMem (argv);
				if (namedIds != IntPtr.Zero) Marshal.FreeCoTaskMem (namedIds);
				if (dispParams != IntPtr.Zero) Marshal.FreeCoTaskMem (dispParams);
				if (excep != IntPtr.Zero) Marshal.FreeCoTaskMem (excep);
				Marshal.Release (pDisp);
			}
		}
	}
}
#endif
