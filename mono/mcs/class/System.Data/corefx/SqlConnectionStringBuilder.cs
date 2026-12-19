// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections;
using System.Data;
using System.Data.Common;

namespace System.Data.SqlClient
{
	partial class SqlConnectionStringBuilder
	{
		[Obsolete("This property is ignored beginning in .NET Framework 4.5." +
			"For more information about SqlClient support for asynchronous programming, see" +
			"https://docs.microsoft.com/en-us/dotnet/framework/data/adonet/asynchronous-programming")]
		public bool AsynchronousProcessing {
			get => (bool) this["Asynchronous Processing"];
			set => this["Asynchronous Processing"] = value;
		}

		[Obsolete("ConnectionReset has been deprecated.  SqlConnection will ignore the 'connection reset'" +
			"keyword and always reset the connection")]
		public bool ConnectionReset {
			get => (bool) this["Connection Reset"];
			set => this["Connection Reset"] = value;
		}

		public SqlAuthenticationMethod Authentication {
			get => (SqlAuthenticationMethod) this[AuthenticationKeyword];
			set => this[AuthenticationKeyword] = value;
		}

		public bool ContextConnection {
			get => (bool) this["Context Connection"];
			set => this["Context Connection"] = value;
		}

		public string NetworkLibrary {
			get => (string) this["Network Library"];
			set => this["Network Library"] = value;
		}

		public PoolBlockingPeriod PoolBlockingPeriod {
			get => (PoolBlockingPeriod) this[PoolBlockingPeriodKeyword];
			set => this[PoolBlockingPeriodKeyword] = value;
		}

		public bool TransparentNetworkIPResolution {
			get => (bool) this[TransparentNetworkIPResolutionKeyword];
			set => this[TransparentNetworkIPResolutionKeyword] = value;
		}

		public SqlConnectionColumnEncryptionSetting ColumnEncryptionSetting {
			get => (SqlConnectionColumnEncryptionSetting) this[ColumnEncryptionSettingKeyword];
			set => this[ColumnEncryptionSettingKeyword] = value;
		}

		public string EnclaveAttestationUrl {
			get => (string) this[EnclaveAttestationUrlKeyword];
			set => this[EnclaveAttestationUrlKeyword] = value;
		}
	}
}
