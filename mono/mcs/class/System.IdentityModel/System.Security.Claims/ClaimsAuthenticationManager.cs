using System.IdentityModel.Configuration;
using System.Xml;

namespace System.Security.Claims
{
	public class ClaimsAuthenticationManager : ICustomIdentityConfiguration
	{
		public virtual ClaimsPrincipal Authenticate (string resourceName, ClaimsPrincipal incomingPrincipal)
		{
			return incomingPrincipal;
		}

		public virtual void LoadCustomConfiguration (XmlNodeList nodelist)
		{
			throw new NotImplementedException (string.Format (ClaimsAuthorizationManager.LoadCustomConfigurationMessage, GetType ().AssemblyQualifiedName));
		}
	}
}
