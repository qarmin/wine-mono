using System;
using System.ComponentModel;
using System.Configuration;
using System.Security.Principal;
using System.ServiceModel.Configuration;

namespace System.ServiceModel.Activation.Configuration
{
	static class ConfigurationStrings
	{
		internal const string SectionGroupName = "system.serviceModel.activation";
		internal const string IisIusrsSid = "S-1-5-32-568";
		internal const string DiagnosticSectionName = "diagnostics";
		internal const string NetTcpSectionName = "net.tcp";
		internal const string NetPipeSectionName = "net.pipe";
		internal const string AllowAccounts = "allowAccounts";
		internal const string ListenBacklog = "listenBacklog";
		internal const string MaxPendingAccepts = "maxPendingAccepts";
		internal const string MaxPendingConnections = "maxPendingConnections";
		internal const string PerformanceCountersEnabled = "performanceCountersEnabled";
		internal const string ReceiveTimeout = "receiveTimeout";
		internal const string SecurityIdentifier = "securityIdentifier";
		internal const string TeredoEnabled = "teredoEnabled";
		internal const string TimeSpanZero = "00:00:00";
		internal const string DefaultReceiveTimeout = "00:00:30";
		internal const int DefaultMaxPendingConnections = 100;
		internal const int DefaultMaxPendingAccepts = 0;
		internal const int DefaultListenBacklog = 0;
	}

	public sealed class ServiceModelActivationSectionGroup : ConfigurationSectionGroup
	{
		public DiagnosticSection Diagnostics {
			get { return (DiagnosticSection) Sections [ConfigurationStrings.DiagnosticSectionName]; }
		}

		public NetPipeSection NetPipe {
			get { return (NetPipeSection) Sections [ConfigurationStrings.NetPipeSectionName]; }
		}

		public NetTcpSection NetTcp {
			get { return (NetTcpSection) Sections [ConfigurationStrings.NetTcpSectionName]; }
		}

		public static ServiceModelActivationSectionGroup GetSectionGroup (System.Configuration.Configuration config)
		{
			if (config == null)
				throw new ArgumentNullException ("config");
			return (ServiceModelActivationSectionGroup) config.SectionGroups [ConfigurationStrings.SectionGroupName];
		}
	}

	public sealed class DiagnosticSection : ConfigurationSection
	{
		[ConfigurationProperty (ConfigurationStrings.PerformanceCountersEnabled, DefaultValue = true)]
		public bool PerformanceCountersEnabled {
			get { return (bool) base [ConfigurationStrings.PerformanceCountersEnabled]; }
			set { base [ConfigurationStrings.PerformanceCountersEnabled] = value; }
		}
	}

	public sealed class NetPipeSection : ConfigurationSection
	{
		[ConfigurationProperty (ConfigurationStrings.AllowAccounts)]
		public SecurityIdentifierElementCollection AllowAccounts {
			get { return (SecurityIdentifierElementCollection) base [ConfigurationStrings.AllowAccounts]; }
		}

		[ConfigurationProperty (ConfigurationStrings.MaxPendingConnections, DefaultValue = ConfigurationStrings.DefaultMaxPendingConnections)]
		[IntegerValidator (MinValue = 0)]
		public int MaxPendingConnections {
			get { return (int) base [ConfigurationStrings.MaxPendingConnections]; }
			set { base [ConfigurationStrings.MaxPendingConnections] = value; }
		}

		[ConfigurationProperty (ConfigurationStrings.MaxPendingAccepts, DefaultValue = ConfigurationStrings.DefaultMaxPendingAccepts)]
		[IntegerValidator (MinValue = 0)]
		public int MaxPendingAccepts {
			get {
				int value = (int) base [ConfigurationStrings.MaxPendingAccepts];
				return value != ConfigurationStrings.DefaultMaxPendingAccepts ? value : 2 * 2 * Environment.ProcessorCount;
			}
			set { base [ConfigurationStrings.MaxPendingAccepts] = value; }
		}

		[ConfigurationProperty (ConfigurationStrings.ReceiveTimeout, DefaultValue = ConfigurationStrings.DefaultReceiveTimeout)]
		public TimeSpan ReceiveTimeout {
			get { return (TimeSpan) base [ConfigurationStrings.ReceiveTimeout]; }
			set { base [ConfigurationStrings.ReceiveTimeout] = value; }
		}

		protected override void InitializeDefault ()
		{
			AllowAccounts.SetDefaultIdentifiers ();
		}
	}

	public sealed class NetTcpSection : ConfigurationSection
	{
		[ConfigurationProperty (ConfigurationStrings.AllowAccounts)]
		public SecurityIdentifierElementCollection AllowAccounts {
			get { return (SecurityIdentifierElementCollection) base [ConfigurationStrings.AllowAccounts]; }
		}

		[ConfigurationProperty (ConfigurationStrings.ListenBacklog, DefaultValue = ConfigurationStrings.DefaultListenBacklog)]
		[IntegerValidator (MinValue = 0)]
		public int ListenBacklog {
			get {
				int value = (int) base [ConfigurationStrings.ListenBacklog];
				return value != ConfigurationStrings.DefaultListenBacklog ? value : 12 * Environment.ProcessorCount;
			}
			set { base [ConfigurationStrings.ListenBacklog] = value; }
		}

		[ConfigurationProperty (ConfigurationStrings.MaxPendingConnections, DefaultValue = ConfigurationStrings.DefaultMaxPendingConnections)]
		[IntegerValidator (MinValue = 0)]
		public int MaxPendingConnections {
			get { return (int) base [ConfigurationStrings.MaxPendingConnections]; }
			set { base [ConfigurationStrings.MaxPendingConnections] = value; }
		}

		[ConfigurationProperty (ConfigurationStrings.MaxPendingAccepts, DefaultValue = ConfigurationStrings.DefaultMaxPendingAccepts)]
		[IntegerValidator (MinValue = 0)]
		public int MaxPendingAccepts {
			get {
				int value = (int) base [ConfigurationStrings.MaxPendingAccepts];
				return value != ConfigurationStrings.DefaultMaxPendingAccepts ? value : 2 * 2 * Environment.ProcessorCount;
			}
			set { base [ConfigurationStrings.MaxPendingAccepts] = value; }
		}

		[ConfigurationProperty (ConfigurationStrings.ReceiveTimeout, DefaultValue = ConfigurationStrings.DefaultReceiveTimeout)]
		public TimeSpan ReceiveTimeout {
			get { return (TimeSpan) base [ConfigurationStrings.ReceiveTimeout]; }
			set { base [ConfigurationStrings.ReceiveTimeout] = value; }
		}

		[ConfigurationProperty (ConfigurationStrings.TeredoEnabled, DefaultValue = false)]
		public bool TeredoEnabled {
			get { return (bool) base [ConfigurationStrings.TeredoEnabled]; }
			set { base [ConfigurationStrings.TeredoEnabled] = value; }
		}

		protected override void InitializeDefault ()
		{
			AllowAccounts.SetDefaultIdentifiers ();
		}
	}

	public sealed class SecurityIdentifierElement : ConfigurationElement
	{
		public SecurityIdentifierElement ()
		{
		}

		public SecurityIdentifierElement (SecurityIdentifier sid)
		{
			SecurityIdentifier = sid;
		}

		[ConfigurationProperty (ConfigurationStrings.SecurityIdentifier, DefaultValue = null, Options = ConfigurationPropertyOptions.IsKey)]
		[TypeConverter (typeof (SecurityIdentifierConverter))]
		public SecurityIdentifier SecurityIdentifier {
			get { return (SecurityIdentifier) base [ConfigurationStrings.SecurityIdentifier]; }
			set { base [ConfigurationStrings.SecurityIdentifier] = value; }
		}
	}

	[ConfigurationCollection (typeof (SecurityIdentifierElement))]
	public sealed class SecurityIdentifierElementCollection : ServiceModelConfigurationElementCollection<SecurityIdentifierElement>
	{
		protected override object GetElementKey (ConfigurationElement element)
		{
			if (element == null)
				throw new ArgumentNullException ("element");
			return ((SecurityIdentifierElement) element).SecurityIdentifier.Value;
		}

		internal void SetDefaultIdentifiers ()
		{
			Add (new SecurityIdentifierElement (new SecurityIdentifier (ConfigurationStrings.IisIusrsSid)));
			Add (new SecurityIdentifierElement (new SecurityIdentifier (WellKnownSidType.LocalSystemSid, null)));
			Add (new SecurityIdentifierElement (new SecurityIdentifier (WellKnownSidType.BuiltinAdministratorsSid, null)));
			Add (new SecurityIdentifierElement (new SecurityIdentifier (WellKnownSidType.LocalServiceSid, null)));
			Add (new SecurityIdentifierElement (new SecurityIdentifier (WellKnownSidType.NetworkServiceSid, null)));
		}
	}

	class SecurityIdentifierConverter : TypeConverter
	{
		public override bool CanConvertFrom (ITypeDescriptorContext context, Type sourceType)
		{
			return sourceType == typeof (string) || base.CanConvertFrom (context, sourceType);
		}

		public override bool CanConvertTo (ITypeDescriptorContext context, Type destinationType)
		{
			return destinationType == typeof (string) || base.CanConvertTo (context, destinationType);
		}

		public override object ConvertFrom (ITypeDescriptorContext context, System.Globalization.CultureInfo culture, object value)
		{
			var text = value as string;
			return text != null ? new SecurityIdentifier (text) : base.ConvertFrom (context, culture, value);
		}

		public override object ConvertTo (ITypeDescriptorContext context, System.Globalization.CultureInfo culture, object value, Type destinationType)
		{
			var sid = value as SecurityIdentifier;
			if (destinationType == typeof (string) && sid != null)
				return sid.Value;
			return base.ConvertTo (context, culture, value, destinationType);
		}
	}
}
