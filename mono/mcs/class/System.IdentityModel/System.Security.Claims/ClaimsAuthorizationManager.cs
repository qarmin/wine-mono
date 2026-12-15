using System.IdentityModel.Configuration;
using System.Xml;

namespace System.Security.Claims
{
	public class ClaimsAuthorizationManager : ICustomIdentityConfiguration
	{
		internal const string LoadCustomConfigurationMessage = "ID0023: Failed to create an instance of '{0}' from configuration. A custom configuration element was specified, but the method LoadCustomConfiguration was not implemented. Override LoadCustomConfiguration to handle custom configuration loading.";

		public virtual bool CheckAccess (AuthorizationContext context)
		{
			return true;
		}

		public virtual void LoadCustomConfiguration (XmlNodeList nodelist)
		{
			throw new NotImplementedException (string.Format (LoadCustomConfigurationMessage, GetType ().AssemblyQualifiedName));
		}
	}
}
