// 
// System.Web.HttpUtility
//
// Authors:
//   Patrik Torstensson (Patrik.Torstensson@labs2.com)
//   Wictor Wilén (decode/encode functions) (wictor@ibizkit.se)
//   Tim Coleman (tim@timcoleman.com)
//   Gonzalo Paniagua Javier (gonzalo@ximian.com)
//
// Copyright (C) 2005-2010 Novell, Inc (http://www.novell.com)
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

using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.Security.Permissions;
using System.Text;
using System.Web.Util;

namespace System.Web {

#if !MOBILE
	// CAS - no InheritanceDemand here as the class is sealed
	[AspNetHostingPermission (SecurityAction.LinkDemand, Level = AspNetHostingPermissionLevel.Minimal)]
#endif
	public sealed class HttpUtility
	{
		sealed class HttpQSCollection : NameValueCollection
		{
			public override string ToString ()
			{
				int count = Count;
				if (count == 0)
					return "";
				StringBuilder sb = new StringBuilder ();
				for (int i = 0; i < count; i++) {
					string key = GetKey (i);
					if (key != null)
						key = UrlEncodeUnicode (key);
					string keyPrefix = key != null ? key + "=" : "";
					string[] values = GetValues (i);
					if (sb.Length > 0)
						sb.Append ('&');
					if (values == null || values.Length == 0) {
						sb.Append (keyPrefix);
						continue;
					}
					for (int j = 0; j < values.Length; j++) {
						if (j > 0)
							sb.Append ('&');
						sb.Append (keyPrefix);
						sb.Append (UrlEncodeUnicode (values [j]));
					}
				}
				return sb.ToString ();
			}
		}
		
		#region Constructors

		public HttpUtility () 
		{
		}
	
		#endregion // Constructors
	
		#region Methods
	
		public static void HtmlAttributeEncode (string s, TextWriter output) 
		{
			HttpEncoder.Current.HtmlAttributeEncode (s, output);
		}

		public static string HtmlAttributeEncode (string s) 
		{
			return HttpEncoder.Current.HtmlAttributeEncode (s);
		}

		public static string UrlDecode (string str) 
		{
			if (str == null)
				return null;
			return UrlDecode (str, Encoding.UTF8);
		}

		public static string UrlDecode (string str, Encoding e)
		{
			return HttpEncoder.Current.UrlDecode (str, e);
		}

		public static string UrlDecode (byte [] bytes, Encoding e)
		{
			if (bytes == null)
				return null;
			return UrlDecode (bytes, 0, bytes.Length, e);
		}

		public static string UrlDecode (byte [] bytes, int offset, int count, Encoding e)
		{
			return HttpEncoder.Current.UrlDecode (bytes, offset, count, e);
		}

		public static byte [] UrlDecodeToBytes (string str)
		{
			if (str == null)
				return null;
			return UrlDecodeToBytes (str, Encoding.UTF8);
		}

		public static byte [] UrlDecodeToBytes (string str, Encoding e)
		{
			if (str == null)
				return null;
			return UrlDecodeToBytes (e.GetBytes (str));
		}

		public static byte [] UrlDecodeToBytes (byte [] bytes)
		{
			if (bytes == null)
				return null;
			return UrlDecodeToBytes (bytes, 0, bytes.Length);
		}

		public static byte [] UrlDecodeToBytes (byte [] bytes, int offset, int count)
		{
			return HttpEncoder.Current.UrlDecode (bytes, offset, count);
		}

		public static string UrlEncode (string str) 
		{
			if (str == null)
				return null;
			return UrlEncode (str, Encoding.UTF8);
		}

		public static string UrlEncode (string str, Encoding e) 
		{
			if (str == null)
				return null;
			return Encoding.ASCII.GetString (UrlEncodeToBytes (str, e));
		}

		public static string UrlEncode (byte [] bytes)
		{
			if (bytes == null)
				return null;
			return Encoding.ASCII.GetString (UrlEncodeToBytes (bytes));
		}

		public static string UrlEncode (byte [] bytes, int offset, int count)
		{
			if (bytes == null)
				return null;
			return Encoding.ASCII.GetString (UrlEncodeToBytes (bytes, offset, count));
		}

		public static byte [] UrlEncodeToBytes (string str)
		{
			if (str == null)
				return null;
			return UrlEncodeToBytes (str, Encoding.UTF8);
		}

		public static byte [] UrlEncodeToBytes (string str, Encoding e)
		{
			if (str == null)
				return null;
			byte [] bytes = e.GetBytes (str);
			return HttpEncoder.Current.UrlEncode (bytes, 0, bytes.Length, false);
		}

		public static byte [] UrlEncodeToBytes (byte [] bytes)
		{
			if (bytes == null)
				return null;
			return UrlEncodeToBytes (bytes, 0, bytes.Length);
		}

		public static byte [] UrlEncodeToBytes (byte [] bytes, int offset, int count)
		{
			return HttpEncoder.Current.UrlEncode (bytes, offset, count, true);
		}

		public static string UrlEncodeUnicode (string str)
		{
			return HttpEncoder.Current.UrlEncodeUnicode (str, false);
		}

		public static byte [] UrlEncodeUnicodeToBytes (string str)
		{
			if (str == null)
				return null;
			return Encoding.ASCII.GetBytes (UrlEncodeUnicode (str));
		}

		public static string HtmlDecode (string s) 
		{
			return HttpEncoder.Current.HtmlDecode (s);
		}

		public static void HtmlDecode (string s, TextWriter output) 
		{
			HttpEncoder.Current.HtmlDecode (s, output);
		}

		public static string HtmlEncode (string s)
		{
			return HttpEncoder.Current.HtmlEncode (s);
		}

		public static void HtmlEncode (string s, TextWriter output) 
		{
			HttpEncoder.Current.HtmlEncode (s, output);
		}

		public static string HtmlEncode (object value)
		{
			if (value == null)
				return null;
			var htmlString = value as IHtmlString;
			if (htmlString != null)
				return htmlString.ToHtmlString ();
			return HtmlEncode (Convert.ToString (value, System.Globalization.CultureInfo.CurrentCulture));
		}

		public static string JavaScriptStringEncode (string value)
		{
			return JavaScriptStringEncode (value, false);
		}

		public static string JavaScriptStringEncode (string value, bool addDoubleQuotes)
		{
			string encoded = HttpEncoder.Current.JavaScriptStringEncode (value);
			return addDoubleQuotes ? "\"" + encoded + "\"" : encoded;
		}

		internal static string UrlEncodeNonAscii (string str, Encoding e)
		{
			return HttpEncoder.Current.UrlEncodeNonAscii (str, e);
		}

		public static string UrlPathEncode (string str)
		{
			return HttpEncoder.Current.UrlPathEncode (str);
		}

		public static NameValueCollection ParseQueryString (string query)
		{
			return ParseQueryString (query, Encoding.UTF8);
		}

		public static NameValueCollection ParseQueryString (string query, Encoding encoding)
		{
			if (query == null)
				throw new ArgumentNullException ("query");
			if (encoding == null)
				throw new ArgumentNullException ("encoding");
			if (query.Length == 0 || (query.Length == 1 && query[0] == '?'))
				return new HttpQSCollection ();
			if (query[0] == '?')
				query = query.Substring (1);
				
			NameValueCollection result = new HttpQSCollection ();
			ParseQueryString (query, encoding, result);
			return result;
		}

		internal static void ParseQueryString (string query, Encoding encoding, NameValueCollection result)
		{
			if (query.Length == 0)
				return;

			int l = query.Length;
			int i = 0;
			while (i < l) {
				int si = i;
				int ti = -1;
				while (i < l) {
					char ch = query [i];
					if (ch == '=') {
						if (ti < 0)
							ti = i;
					} else if (ch == '&') {
						break;
					}
					i++;
				}

				string name = null;
				string value;
				if (ti >= 0) {
					name = query.Substring (si, ti - si);
					value = query.Substring (ti + 1, i - ti - 1);
				} else {
					value = query.Substring (si, i - si);
				}

				result.Add (name == null ? null : UrlDecode (name, encoding), UrlDecode (value, encoding));

				if (i == l - 1 && query [i] == '&')
					result.Add (null, "");
				i++;
			}
		}
		#endregion // Methods
	}
}

