using System.Globalization;
using System.Resources;

namespace System.Web
{
    internal static class SR
    {
        internal const string CollectionCountExceeded_JavaScriptObjectDeserializer = "The maximum number of items has already been deserialized into a single dictionary by the JavaScriptSerializer. To change the maximum allowed JSON dictionary entry count from its current value of {0}, change the \"aspnet:MaxJsonDeserializerMembers\" setting. See http://go.microsoft.com/fwlink/?LinkId=238386 for more information.";
        internal static string GetString(string format, params object[] args) { return string.Format(CultureInfo.CurrentCulture, format, args); }
    }
}

namespace System.Web.Util
{
    internal static class AppSettings
    {
        internal static int MaxJsonDeserializerMembers { get { return 1000; } }
        internal static bool AllowRelaxedUnicodeDecoding { get { return false; } }
    }

    internal static class Debug
    {
        [System.Diagnostics.Conditional("DEBUG")]
        internal static void Assert(bool condition) { }
    }
}

namespace System.Web.Script.Serialization
{
    using System.IO;
    using System.Reflection;

    public partial class JavaScriptSerializer
    {
        internal JavaScriptSerializer(JavaScriptTypeResolver resolver, bool registerConverters) : this(resolver) { }

        internal static readonly JavaScriptSerializer DefaultSerializer = new JavaScriptSerializer();

        internal object DeserializeObjectInternal(TextReader input) { return DeserializeObject(input.ReadToEnd()); }
        internal object DeserializeObjectInternal(string input) { return DeserializeObject(input); }
        internal void Serialize(object obj, TextWriter output) { output.Write(Serialize(obj)); }
    }

    internal static class SecurityUtils
    {
        internal static object FieldInfoGetValue(FieldInfo field, object target) { return field.GetValue(target); }
        internal static object MethodInfoInvoke(MethodInfo method, object target, object[] args) { return method.Invoke(target, args); }
    }
}
