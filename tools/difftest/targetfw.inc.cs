// Without this the native CLR runs the test exes in .NET 4.0 quirks mode (legacy XML settings, UTC "z" formatting...), unlike a real 4.8 application.
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]
