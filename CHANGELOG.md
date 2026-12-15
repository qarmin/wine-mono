## Unreleased (fork of wine-mono 9.4.0, difftest work)

### Harness
- Added the difftest harness in `tools/difftest/` that runs the same program on the .NET Framework 4.8 and on this Mono on a Windows VM and compares the results
- Added `stats.py`, which generates `DIFFTESTS.md` (tests, case counts, open differences, API coverage per assembly)
- Added checks of third-party applications on the VM (`apps.sh`, JIT pass over every method)

### Class library behaviour (now like the Framework)
- `System.Net`: protocol error texts, `Set-Cookie` splitting, `HttpWebRequest` defaults, `SmtpClient` recipient failures, `Dns` host-not-found message
- WCF: text message encoder (no XML declaration or BOM, UTF-16 charset names), concurrent first calls on one proxy, message contract body members
- Cryptography: `PasswordDeriveBytes` and `Rfc2898DeriveBytes.CryptDeriveKey` implemented, Framework error texts of the symmetric algorithms
- Globalization: calendar data from the Windows locale database, `IdnMapping` through the Windows API, `RegionInfo` native layout fix
- Remoting and assembly loading: Framework exception texts for `RealProxy`, `RemotingServices.GetObjRefForProxy`, `Assembly.Load(byte[])` and `LoadFrom`
