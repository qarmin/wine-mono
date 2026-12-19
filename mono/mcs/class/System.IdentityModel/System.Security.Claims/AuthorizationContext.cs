using System.Collections.ObjectModel;

namespace System.Security.Claims
{
	public class AuthorizationContext
	{
		readonly Collection<Claim> action = new Collection<Claim> ();
		readonly Collection<Claim> resource = new Collection<Claim> ();
		readonly ClaimsPrincipal principal;

		public AuthorizationContext (ClaimsPrincipal principal, string resource, string action)
		{
			if (principal == null)
				throw new ArgumentNullException ("principal");
			if (string.IsNullOrEmpty (resource))
				throw new ArgumentNullException ("resource");
			this.principal = principal;
			this.resource.Add (new Claim (ClaimTypes.Name, resource));
			if (action != null)
				this.action.Add (new Claim (ClaimTypes.Name, action));
		}

		public AuthorizationContext (ClaimsPrincipal principal, Collection<Claim> resource, Collection<Claim> action)
		{
			if (principal == null)
				throw new ArgumentNullException ("principal");
			if (resource == null)
				throw new ArgumentNullException ("resource");
			if (action == null)
				throw new ArgumentNullException ("action");
			this.principal = principal;
			this.resource = resource;
			this.action = action;
		}

		public Collection<Claim> Action {
			get { return action; }
		}

		public Collection<Claim> Resource {
			get { return resource; }
		}

		public ClaimsPrincipal Principal {
			get { return principal; }
		}
	}
}
