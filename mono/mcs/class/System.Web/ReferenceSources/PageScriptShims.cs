namespace System.Web.UI
{
	// Framework Page registers its client script libraries here; the Mono Page has no such helpers.
	internal static class PageScriptShims
	{
		internal static void RegisterWebFormsScript (this Page page) { }
		internal static void RegisterPostBackScript (this Page page) { }
		internal static void RegisterFocusScript (this Page page) { }
	}
}
