//
// Copyright (C) 2005, 2007 Novell, Inc (http://www.novell.com)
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
// Authors:
//	Jordi Mas i Hernandez <jordimash@gmail.com>
//	Sebastien Pouliot  <sebastien@ximian.com>
//


using System.Runtime.InteropServices;

namespace System.Drawing {

	public sealed class SystemFonts {
		
		static SystemFonts ()
		{
		}

		private SystemFonts()
		{
		}

		public static Font GetFontByName (string systemFontName)
		{
			if (systemFontName == "CaptionFont")
				return CaptionFont;

			if (systemFontName == "DefaultFont")
				return DefaultFont;

			if (systemFontName == "DialogFont")
				return DialogFont;	

			if (systemFontName == "IconTitleFont")
				return IconTitleFont;

			if (systemFontName == "MenuFont")
				return MenuFont;

			if (systemFontName == "MessageBoxFont")
				return MessageBoxFont;

			if (systemFontName == "SmallCaptionFont")
				return SmallCaptionFont;

			if (systemFontName == "StatusFont")
				return StatusFont;			
			
			return null;
		}

		public static Font CaptionFont { 
			get { return FromSystemFont (0, "CaptionFont", "Microsoft Sans Serif", 11); }
		}

		public static Font DefaultFont  { 
			get {
				var font = new Font ("Microsoft Sans Serif", 8.25f, FontStyle.Regular, GraphicsUnit.Point, 0);
				font.SetSystemFontName ("DefaultFont");
				return font;
			}
		}

		public static Font DialogFont  { 
			get { return new Font ("Tahoma", 8, "DialogFont"); }
		}

		public static Font IconTitleFont  { 
			get { return FromSystemFont (-1, "IconTitleFont", "Microsoft Sans Serif", 11); }
		}

		public static Font MenuFont  { 
			get { return FromSystemFont (2, "MenuFont", "Microsoft Sans Serif", 11); }
		}

		public static Font MessageBoxFont  { 
			get { return FromSystemFont (4, "MessageBoxFont", "Microsoft Sans Serif", 11); }
		}

		public static Font SmallCaptionFont  { 
			get { return FromSystemFont (1, "SmallCaptionFont", "Microsoft Sans Serif", 11); }
		}

		public static Font StatusFont  { 
			get { return FromSystemFont (3, "StatusFont", "Microsoft Sans Serif", 11); }
		}	      

		[StructLayout (LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		struct LogFontW {
			public int Height, Width, Escapement, Orientation, Weight;
			public byte Italic, Underline, StrikeOut, GdiCharSet, OutPrecision, ClipPrecision, Quality, PitchAndFamily;
			[MarshalAs (UnmanagedType.ByValTStr, SizeConst = 32)]
			public string FaceName;
		}

		[StructLayout (LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		struct NonClientMetricsW {
			public int Size, BorderWidth, ScrollWidth, ScrollHeight, CaptionWidth, CaptionHeight;
			public LogFontW CaptionFont;
			public int SmCaptionWidth, SmCaptionHeight;
			public LogFontW SmCaptionFont;
			public int MenuWidth, MenuHeight;
			public LogFontW MenuFont, StatusFont, MessageFont;
			public int PaddedBorderWidth;
		}

		[DllImport ("user32.dll", EntryPoint = "SystemParametersInfoW", CharSet = CharSet.Unicode, SetLastError = true)]
		static extern bool SystemParametersInfoNcm (uint action, uint param, ref NonClientMetricsW value, uint winIni);

		[DllImport ("user32.dll", EntryPoint = "SystemParametersInfoW", CharSet = CharSet.Unicode, SetLastError = true)]
		static extern bool SystemParametersInfoLogFont (uint action, uint param, ref LogFontW value, uint winIni);

		[DllImport ("user32.dll")]
		static extern IntPtr GetDC (IntPtr hwnd);

		[DllImport ("user32.dll")]
		static extern int ReleaseDC (IntPtr hwnd, IntPtr hdc);

		[DllImport ("gdi32.dll")]
		static extern int GetDeviceCaps (IntPtr hdc, int index);

		const uint SPI_GETNONCLIENTMETRICS = 0x29, SPI_GETICONTITLELOGFONT = 0x1F;

		// Reads the fonts the way the .NET Framework does (from the user's NONCLIENTMETRICS / ICONMETRICS); which = -1 is the icon title font.
		static Font FromSystemFont (int which, string systemName, string fallbackName, float fallbackSize)
		{
			try {
				if (Environment.OSVersion.Platform == PlatformID.Win32NT) {
					LogFontW lf;
					bool ok;
					if (which < 0) {
						lf = new LogFontW ();
						ok = SystemParametersInfoLogFont (SPI_GETICONTITLELOGFONT, (uint) Marshal.SizeOf (typeof (LogFontW)), ref lf, 0);
					} else {
						var ncm = new NonClientMetricsW ();
						ncm.Size = Marshal.SizeOf (typeof (NonClientMetricsW));
						ok = SystemParametersInfoNcm (SPI_GETNONCLIENTMETRICS, (uint) ncm.Size, ref ncm, 0);
						lf = which == 0 ? ncm.CaptionFont : which == 1 ? ncm.SmCaptionFont : which == 2 ? ncm.MenuFont : which == 3 ? ncm.StatusFont : ncm.MessageFont;
					}
					if (ok && !string.IsNullOrEmpty (lf.FaceName) && lf.Height != 0) {
						int dpi = 96;
						IntPtr hdc = GetDC (IntPtr.Zero);
						if (hdc != IntPtr.Zero) {
							int caps = GetDeviceCaps (hdc, 90 /* LOGPIXELSY */);
							if (caps > 0)
								dpi = caps;
							ReleaseDC (IntPtr.Zero, hdc);
						}
						FontStyle style = FontStyle.Regular;
						if (lf.Weight >= 700) style |= FontStyle.Bold;
						if (lf.Italic != 0) style |= FontStyle.Italic;
						if (lf.Underline != 0) style |= FontStyle.Underline;
						if (lf.StrikeOut != 0) style |= FontStyle.Strikeout;
						var font = new Font (lf.FaceName, Math.Abs (lf.Height) * 72f / dpi, style, GraphicsUnit.Point, lf.GdiCharSet);
						font.SetSystemFontName (systemName);
						return font;
					}
				}
			} catch (Exception) {
			}
			return new Font (fallbackName, fallbackSize, systemName);
		}
	}
}

