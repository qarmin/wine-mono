//
// X509ChainStatus.cs - System.Security.Cryptography.X509Certificates.X509ChainStatus
//
// Author:
//	Sebastien Pouliot  <sebastien@ximian.com>
//
// (C) 2003 Motus Technologies Inc. (http://www.motus.com)
// Copyright (C) 2006 Novell Inc. (http://www.novell.com)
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

#if SECURITY_DEP

namespace System.Security.Cryptography.X509Certificates {

	public struct X509ChainStatus {

		private X509ChainStatusFlags status;
		private string info;

		internal X509ChainStatus (X509ChainStatusFlags flag)
		{
			status = flag;
			info = GetInformation (flag);
		}

		// properties

		public X509ChainStatusFlags Status {
			get { return status; }
			set { status = value; }
		}

		public string StatusInformation {
			get { return info; }
			set { info = value; }
		}

		// private stuff

		// the Framework reports the Windows text of the CAPI chain error
		static string GetWindowsInformation (X509ChainStatusFlags flags)
		{
			if (System.IO.Path.DirectorySeparatorChar != '\\')
				return null;
			uint hr;
			switch (flags) {
			case X509ChainStatusFlags.NotTimeValid: hr = 0x800B0101; break;
			case X509ChainStatusFlags.NotTimeNested: hr = 0x800B0102; break;
			case X509ChainStatusFlags.Revoked: hr = 0x80092010; break;
			case X509ChainStatusFlags.NotSignatureValid: hr = 0x80096004; break;
			case X509ChainStatusFlags.NotValidForUsage: hr = 0x800B0110; break;
			case X509ChainStatusFlags.UntrustedRoot: hr = 0x800B0109; break;
			case X509ChainStatusFlags.RevocationStatusUnknown: hr = 0x80092012; break;
			case X509ChainStatusFlags.Cyclic: hr = 0x800B010A; break;
			case X509ChainStatusFlags.InvalidExtension: hr = 0x800B0105; break;
			case X509ChainStatusFlags.InvalidPolicyConstraints: hr = 0x800B0113; break;
			case X509ChainStatusFlags.InvalidBasicConstraints: hr = 0x80096019; break;
			case X509ChainStatusFlags.InvalidNameConstraints:
			case X509ChainStatusFlags.HasNotSupportedNameConstraint:
			case X509ChainStatusFlags.HasNotDefinedNameConstraint:
			case X509ChainStatusFlags.HasNotPermittedNameConstraint:
			case X509ChainStatusFlags.HasExcludedNameConstraint: hr = 0x800B0114; break;
			case X509ChainStatusFlags.PartialChain: hr = 0x800B010A; break;
			case X509ChainStatusFlags.CtlNotTimeValid: hr = 0x800B0101; break;
			case X509ChainStatusFlags.CtlNotSignatureValid: hr = 0x80096004; break;
			case X509ChainStatusFlags.CtlNotValidForUsage: hr = 0x800B0110; break;
			case X509ChainStatusFlags.OfflineRevocation: hr = 0x80092013; break;
			default: return null;
			}
			string message = new CryptographicException (unchecked ((int)hr)).Message;
			return message.StartsWith ("Unknown error") ? null : message;
		}

		// note: flags isn't a flag (i.e. multiple values) when used here
		static internal string GetInformation (X509ChainStatusFlags flags)
		{
			switch (flags) {
			case X509ChainStatusFlags.NotTimeValid:
			case X509ChainStatusFlags.NotTimeNested:
			case X509ChainStatusFlags.Revoked:
			case X509ChainStatusFlags.NotSignatureValid:
			case X509ChainStatusFlags.NotValidForUsage:
			case X509ChainStatusFlags.UntrustedRoot:
			case X509ChainStatusFlags.RevocationStatusUnknown:
			case X509ChainStatusFlags.Cyclic:
			case X509ChainStatusFlags.InvalidExtension:
			case X509ChainStatusFlags.InvalidPolicyConstraints:
			case X509ChainStatusFlags.InvalidBasicConstraints:
			case X509ChainStatusFlags.InvalidNameConstraints:
			case X509ChainStatusFlags.HasNotSupportedNameConstraint:
			case X509ChainStatusFlags.HasNotDefinedNameConstraint:
			case X509ChainStatusFlags.HasNotPermittedNameConstraint:
			case X509ChainStatusFlags.HasExcludedNameConstraint:
			case X509ChainStatusFlags.PartialChain:
			case X509ChainStatusFlags.CtlNotTimeValid:
			case X509ChainStatusFlags.CtlNotSignatureValid:
			case X509ChainStatusFlags.CtlNotValidForUsage:
			case X509ChainStatusFlags.OfflineRevocation:
			case X509ChainStatusFlags.NoIssuanceChainPolicy:
				return GetWindowsInformation (flags) ?? Locale.GetText (flags.ToString ()); // FIXME - add a better description
			case X509ChainStatusFlags.NoError:
			default:
				// should never happen
				return String.Empty;
			}
		}
	}
}

#endif
