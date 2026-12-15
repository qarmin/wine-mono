//
// System.Configuration.ClientConfigurationSystem.cs
//
// Authors:
//  Chris Toshok (toshok@ximian.com)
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
// Copyright (C) 2006 Novell, Inc (http://www.novell.com)
//

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Configuration.Internal;

namespace System.Configuration
{
	internal class ClientConfigurationSystem : IInternalConfigSystem
	{
		Configuration cfg;

		public ClientConfigurationSystem ()
		{
		}

		private Configuration Configuration {
			get {
				if (cfg == null) {
					Assembly a = Assembly.GetEntryAssembly();

					try {
						cfg = ConfigurationManager.OpenExeConfigurationInternal (
							ConfigurationUserLevel.None, a, null);
					} catch (Exception ex) {
						throw new ConfigurationErrorsException (SR.GetString (SR.Config_client_config_init_error), ex);
					}
				}
				return cfg;
			}
		}

		readonly Dictionary<string, object> runtimeObjects = new Dictionary<string, object> ();

		object IInternalConfigSystem.GetSection (string configKey)
		{
			lock (runtimeObjects) {
				object obj;
				if (runtimeObjects.TryGetValue (configKey, out obj))
					return obj;
				ConfigurationSection s = Configuration.GetSection (configKey);
				obj = s != null ? s.GetRuntimeObject () : null;
				if (obj != null)
					runtimeObjects [configKey] = obj;
				return obj;
			}
		}

		void IInternalConfigSystem.RefreshConfig (string sectionName)
		{
			lock (runtimeObjects)
				runtimeObjects.Remove (sectionName);
		}

		bool IInternalConfigSystem.SupportsUserConfig {
			get { return true; }
		}
	}
}
