//
// System.Drawing.FontConverter.cs
//
// Authors:
//	Dennis Hayes (dennish@Raytek.com)
//	Gonzalo Paniagua Javier (gonzalo@ximian.com)
//	Ravindra (rkumar@novell.com)
//
// Copyright (C) 2002,2003 Ximian, Inc.  http://www.ximian.com
//
// Copyright (C) 2004-2006 Novell, Inc (http://www.novell.com)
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

using System;
using System.Text;
using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Drawing.Text;
using System.ComponentModel.Design.Serialization;
using System.Reflection;

namespace System.Drawing
{
	public class FontConverter : TypeConverter
	{
		public FontConverter ()
		{
		}
		~FontConverter ()
		{
			// required to match API definition
		}	
		public override bool CanConvertFrom (ITypeDescriptorContext context, Type sourceType)
		{
			if (sourceType == typeof (string))
				return true;

			return base.CanConvertFrom (context, sourceType);
		}

		public override bool CanConvertTo (ITypeDescriptorContext context, Type destinationType)
		{
			if (destinationType == typeof (String))
				return true;

			if (destinationType == typeof (InstanceDescriptor))
				return true;

			return base.CanConvertTo (context, destinationType);
		}

		static string UnitName (GraphicsUnit unit)
		{
			switch (unit) {
			case GraphicsUnit.Display: return "display";
			case GraphicsUnit.Document: return "doc";
			case GraphicsUnit.Point: return "pt";
			case GraphicsUnit.Inch: return "in";
			case GraphicsUnit.Millimeter: return "mm";
			case GraphicsUnit.Pixel: return "px";
			case GraphicsUnit.World: return "world";
			}
			return "";
		}

		public override object ConvertTo (ITypeDescriptorContext context,
			CultureInfo culture,
			object value,
			Type destinationType)
		{
			if (destinationType == null)
				throw new ArgumentNullException ("destinationType");

			if (culture == null)
				culture = CultureInfo.CurrentCulture;

			if (destinationType == typeof (string)) {
				Font font = value as Font;
				if (font == null)
					return "(none)";
				string sep = culture.TextInfo.ListSeparator;
				StringBuilder sb = new StringBuilder ();
				sb.Append (font.Name).Append (sep).Append (" ");
				sb.Append (font.Size.ToString (culture));
								sb.Append (UnitName (font.Unit));
				if (font.Style != FontStyle.Regular)
					sb.Append (sep).Append (" style=").Append (font.Style);
				return sb.ToString ();
			}

			if ((destinationType == typeof (InstanceDescriptor)) && (value is Font)) {
				Font font = (Font) value;
				int argCount = 2;
				if (font.GdiVerticalFont)
					argCount = 6;
				else if (font.GdiCharSet != 1)
					argCount = 5;
				else if (font.Unit != GraphicsUnit.Point)
					argCount = 4;
				else if (font.Style != FontStyle.Regular)
					argCount = 3;
				Type[] types = new Type[] { typeof (string), typeof (float), typeof (FontStyle), typeof (GraphicsUnit), typeof (byte), typeof (bool) };
				object[] args = new object[] { font.Name, font.Size, font.Style, font.Unit, font.GdiCharSet, font.GdiVerticalFont };
				Type[] ctorTypes = new Type[argCount];
				object[] ctorArgs = new object[argCount];
				Array.Copy (types, ctorTypes, argCount);
				Array.Copy (args, ctorArgs, argCount);
				ConstructorInfo met = typeof (Font).GetTypeInfo ().GetConstructor (ctorTypes);
				return new InstanceDescriptor (met, ctorArgs);
			}

			return base.ConvertTo (context, culture, value, destinationType);
		}

		public override object ConvertFrom (ITypeDescriptorContext context, CultureInfo culture, object value)
		{
			string text = value as string;
			if (text == null)
				return base.ConvertFrom (context, culture, value);

			text = text.Trim ();
			if (text.Length == 0)
				return null;

			if (culture == null)
				culture = CultureInfo.CurrentCulture;

			char sep = culture.TextInfo.ListSeparator[0];
			string name = text;
			string sizeStr = null;
			string styleStr = null;
			float size = 8.25f;
			FontStyle style = FontStyle.Regular;
			GraphicsUnit units = GraphicsUnit.Point;

			int nameIndex = text.IndexOf (sep);
			if (nameIndex > 0) {
				name = text.Substring (0, nameIndex);
				if (nameIndex < text.Length - 1) {
					int styleIndex = text.IndexOf ("style=");
					if (styleIndex != -1) {
						styleStr = text.Substring (styleIndex);
						if (!styleStr.StartsWith ("style=", StringComparison.Ordinal))
							throw new ArgumentException (string.Format ("Text \"{0}\" cannot be parsed. The expected text format is \"{1}\".", text, "name" + sep + " size[units[" + sep + " style=style1[" + sep + " style2" + sep + " ...]]]"));
						sizeStr = text.Substring (nameIndex + 1, styleIndex - nameIndex - 1);
					} else {
						sizeStr = text.Substring (nameIndex + 1);
					}
					if (sizeStr != null) {
						sizeStr = sizeStr.Trim ();
						if (sizeStr.Length > 0 && sizeStr[sizeStr.Length - 1] == sep)
							sizeStr = sizeStr.Substring (0, sizeStr.Length - 1).Trim ();
						if (sizeStr.Length == 0)
							sizeStr = null;
					}
				}
			} else if (nameIndex == 0) {
				name = "";
			}

			if (sizeStr != null) {
				int unitStart = -1;
				for (int i = 0; i < sizeStr.Length; i++) {
					if (char.IsLetter (sizeStr[i])) { unitStart = i; break; }
				}
				string numStr = unitStart < 0 ? sizeStr : sizeStr.Substring (0, unitStart).Trim ();
				if (unitStart >= 0) {
					string unitStr = sizeStr.Substring (unitStart).Trim ();
					switch (unitStr) {
					case "display": units = GraphicsUnit.Display; break;
					case "doc": units = GraphicsUnit.Document; break;
					case "pt": units = GraphicsUnit.Point; break;
					case "in": units = GraphicsUnit.Inch; break;
					case "mm": units = GraphicsUnit.Millimeter; break;
					case "px": units = GraphicsUnit.Pixel; break;
					case "world": units = GraphicsUnit.World; break;
					default: throw new ArgumentException (string.Format ("Text \"{0}\" cannot be parsed. The expected text format is \"{1}\".", text, "name" + sep + " size[units[" + sep + " style=style1[" + sep + " style2" + sep + " ...]]]"));
					}
				}
				if (numStr.Length > 0)
					size = (float) TypeDescriptor.GetConverter (typeof (float)).ConvertFromString (context, culture, numStr);
			}

			if (styleStr != null) {
				string[] parts = styleStr.Substring (6).Split (sep);
				foreach (string part in parts) {
					string p = part.Trim ();
					if (p.Length > 0)
						style |= (FontStyle) Enum.Parse (typeof (FontStyle), p, true);
				}
			}

			name = name.Trim ();
			if (name.Length >= 2 && name[0] == '"' && name[name.Length - 1] == '"')
				name = name.Substring (1, name.Length - 2);

			return new Font (name, size, style, units);
		}

		public override object CreateInstance (ITypeDescriptorContext context, IDictionary propertyValues)
		{
			Object value;
			byte charSet = 1;
			float size = 8;
			String name = null;
			bool vertical = false;
			FontStyle style = FontStyle.Regular;
			FontFamily fontFamily = null;
			GraphicsUnit unit = GraphicsUnit.Point;

			if ((value = propertyValues ["GdiCharSet"]) != null)
				charSet = (byte) value;

			if ((value = propertyValues ["Size"]) != null)
				size = (float) value;

			if ((value = propertyValues ["Unit"]) != null)
				unit = (GraphicsUnit) value;

			if ((value = propertyValues ["Name"]) != null)
				name = (String) value;

			if ((value = propertyValues ["GdiVerticalFont"]) != null)
				vertical = (bool) value;

			if ((value = propertyValues ["Bold"]) != null) {
				bool bold = (bool) value;
				if (bold == true)
					style |= FontStyle.Bold;
			}

			if ((value = propertyValues ["Italic"]) != null) {
				bool italic = (bool) value;
				if (italic == true)
					style |= FontStyle.Italic;
			}

			if ((value = propertyValues ["Strikeout"]) != null) {
				bool strike = (bool) value;
				if (strike == true)
					style |= FontStyle.Strikeout;
			}

			if ((value = propertyValues ["Underline"]) != null) {
				bool underline = (bool) value;
				if (underline == true)
					style |= FontStyle.Underline;
			}

			/* ?? Should default font be culture dependent ?? */
			if (name == null)
				fontFamily = new FontFamily ("Tahoma");
			else {
				name = name.ToLower ();
				FontCollection collection = new InstalledFontCollection ();
				FontFamily [] installedFontList = collection.Families;
				foreach (FontFamily font in installedFontList) {
					if (name == font.Name.ToLower ()) {
						fontFamily = font;
						break;
					}
				}

				// font family not found in installed fonts
				if (fontFamily == null) {
					collection = new PrivateFontCollection ();
					FontFamily [] privateFontList = collection.Families;
					foreach (FontFamily font in privateFontList) {
						if (name == font.Name.ToLower ()) {
							fontFamily = font;
							break;
						}
					}
				}

				// font family not found in private fonts also
				if (fontFamily == null)
					fontFamily = FontFamily.GenericSansSerif;
			}

			return new Font (fontFamily, size, style, unit, charSet, vertical);
		}

		public override bool GetCreateInstanceSupported (ITypeDescriptorContext context)
		{
			return true;
		}

		public override PropertyDescriptorCollection GetProperties
			(ITypeDescriptorContext context,
			object value, Attribute [] attributes)
		{
			if (value is Font)
				return TypeDescriptor.GetProperties (value, attributes);

			return base.GetProperties (context, value, attributes);
		}

		public override bool GetPropertiesSupported (ITypeDescriptorContext context)
		{
			return true;
		}

		public sealed class FontNameConverter : TypeConverter
		, IDisposable		
		{
			FontFamily [] fonts;
			
			public FontNameConverter ()
			{
				fonts = FontFamily.Families;
			}	
			void IDisposable.Dispose ()
			{
			}
			public override bool CanConvertFrom (ITypeDescriptorContext context, Type sourceType)
			{
				if (sourceType == typeof (string))
					return true;

				return base.CanConvertFrom (context, sourceType);
			}

			public override object ConvertFrom (ITypeDescriptorContext context, CultureInfo culture, object value)
			{
				if (value is string)
					return value;
				return base.ConvertFrom (context, culture, value);
			}

			public override StandardValuesCollection GetStandardValues (ITypeDescriptorContext context)
			{
				string [] values = new string [fonts.Length];
				for (int i = fonts.Length; i > 0;){
					i--;
					values [i] = fonts [i].Name;
				}
				
				return new TypeConverter.StandardValuesCollection (values);
			}

			public override bool GetStandardValuesExclusive (ITypeDescriptorContext context)
			{
				// We allow other values other than those in the font list.
				return false;
			}

			public override bool GetStandardValuesSupported (ITypeDescriptorContext context)
			{
				// Yes, we support picking an element from the list. 
				return true;
			}
		}

		public class FontUnitConverter : EnumConverter
		{
			public FontUnitConverter () : base (typeof (GraphicsUnit)) {}
			
			public override StandardValuesCollection GetStandardValues (ITypeDescriptorContext context)
			{
				return base.GetStandardValues (context);
			}
				
		}
	}
}
