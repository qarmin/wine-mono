using System;
using System.Data;
using System.Data.Common;
using System.Data.Odbc;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

// System.Data connection strings, SqlClient surface (keywords, synonyms, validation texts), DbConnectionStringBuilder, SqlParameter, SqlCommand and SqlConnection state without a server.
class P {
    static void Case(string id, Func<object> body) {
        string r = null;
        Action run = () => { try { var o = body(); r = o == null ? "null" : Convert.ToString(o, CultureInfo.InvariantCulture); } catch (Exception e) { r = "THROW " + e.GetType().FullName + ": " + e.Message; } };
        var t = new Thread(() => run(), 4 << 20); t.IsBackground = true; t.Start();
        if (!t.Join(30000)) r = "HANG";
        Console.WriteLine(id + "\t" + r.Replace("\r", "").Replace("\n", "\\n"));
    }
    static void Case(string id, Action a) { Case(id, () => { a(); return "ok"; }); }
    static readonly string[] Keywords = {
        "Application Name", "ApplicationName", "App", "Asynchronous Processing", "Async", "AttachDbFilename", "Extended Properties", "Initial File Name", "Connect Timeout", "Connection Timeout", "Timeout",
        "Connection Reset", "Context Connection", "Current Language", "Language", "Data Source", "Server", "Address", "Addr", "Network Address", "Encrypt", "Enlist", "Failover Partner",
        "Initial Catalog", "Database", "Integrated Security", "Trusted_Connection", "Load Balance Timeout", "Connection Lifetime", "MultipleActiveResultSets", "Multiple Active Result Sets",
        "Max Pool Size", "Min Pool Size", "Network Library", "Net", "Network", "Packet Size", "Password", "Pwd", "Persist Security Info", "Persistsecurityinfo", "Pooling", "Replication",
        "Transaction Binding", "TrustServerCertificate", "Trust Server Certificate", "Type System Version", "User ID", "UID", "User", "User Instance", "Workstation ID", "WSID",
        "ApplicationIntent", "Application Intent", "MultiSubnetFailover", "Multi Subnet Failover", "ConnectRetryCount", "Connect Retry Count", "ConnectRetryInterval", "Connect Retry Interval",
        "TransparentNetworkIPResolution", "Transparent Network IP Resolution", "Column Encryption Setting", "ColumnEncryptionSetting", "Authentication", "PoolBlockingPeriod", "Pool Blocking Period",
        "Enclave Attestation Url", "Attestation Protocol", "IPAddressPreference", "Foo", "", " Data Source ", "DATA SOURCE"
    };
    static string[] Values = { "true", "false", "1", "0", "yes", "no", "x", "5", "-1", "ReadOnly", "ReadWrite", "Explicit Unbind", "Implicit Unbind", "Latest", "SQL Server 2005", "SQL Server 2008", "SQL Server 2012", "Enabled", "Disabled", "dbmssocn", "np:\\\\.\\pipe\\x", "", "100000", "4000" };
    static string Dump(DbConnectionStringBuilder b) {
        var sb = new StringBuilder();
        sb.Append(b.ConnectionString).Append("|").Append(b.Count).Append("|").Append(string.Join(",", b.Keys.Cast<string>().ToArray()));
        return sb.ToString();
    }
    static void Main() {
        Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true });
        int n = 0;
        foreach (var kw in Keywords) {
            Case("sqlkw." + kw, () => { var b = new SqlConnectionStringBuilder(); return string.Join(",", b.Keys.Cast<string>().ToArray()) + "|" + b.ContainsKey(kw); });
            foreach (var v in Values) {
                string cs = kw + "=" + v;
                Case("sqlcsb." + (n++) + " " + cs, () => { var b = new SqlConnectionStringBuilder(cs); return Dump(b); });
                Case("sqlset." + (n++) + " " + cs, () => { var b = new SqlConnectionStringBuilder(); b[kw] = v; return Dump(b); });
            }
        }
        foreach (var kw in Keywords.Where(k => k.Length > 0)) {
            Case("sqlconn." + kw, () => { var c = new SqlConnection(kw + "=1;Data Source=x"); return c.ConnectionString + "|" + c.DataSource + "|" + c.Database + "|" + c.State; });
            Case("sqlremove." + kw, () => { var b = new SqlConnectionStringBuilder("Data Source=a;Initial Catalog=b"); var r = b.Remove(kw); return r + "|" + Dump(b); });
            Case("sqltryget." + kw, () => { var b = new SqlConnectionStringBuilder("Data Source=a;Initial Catalog=b"); object o; var r = b.TryGetValue(kw, out o); return r + "|" + (o == null ? "null" : o.GetType().Name + ":" + o); });
            Case("sqlget." + kw, () => { var b = new SqlConnectionStringBuilder(); var o = b[kw]; return o == null ? "null" : o.GetType().Name + ":" + o; });
            Case("odbc." + kw, () => { var b = new OdbcConnectionStringBuilder(); b[kw] = "v"; return Dump(b); });
            Case("dbcsb." + kw, () => { var b = new DbConnectionStringBuilder(); b[kw] = "v;x=1"; b["q"] = "a'b\"c"; return Dump(b); });
        }
        string[] raw = { "Data Source=a;;Initial Catalog=b", "Data Source=a;Initial Catalog", "Data Source=\"a;b\"", "Data Source='a;b'", "Data Source=a=b", "=x", "Data Source=a;Data Source=b", "Data Source = a ; Initial Catalog = b ;",
            "Data Source={a;b}", "Data Source=a;Pwd=\"\"\"x\"", "Data Source=a;Pwd='''x'", "Server=(local);Database=x;Integrated Security=SSPI", "Server=tcp:h,1433;User Id=sa;Password=p;", "Data Source=.\\SQLEXPRESS;AttachDbFilename=|DataDirectory|\\x.mdf;User Instance=True",
            "Provider=SQLOLEDB;Data Source=x", "Driver={SQL Server};Server=x", "Data Source=a;MultipleActiveResultSets=True;Connect Timeout=30;Pooling=false;Max Pool Size=5;Min Pool Size=1", "  ", "", ";", "Data Source=a;Max Pool Size=0", "Data Source=a;Min Pool Size=-1", "Data Source=a;Packet Size=100", "Data Source=a;Packet Size=40000", "Data Source=a;Connect Timeout=-1", "Data Source=a;Load Balance Timeout=-1", "Data Source=a;Application Intent=ReadWrite;Multi Subnet Failover=true;Failover Partner=b" };
        int m = 0;
        foreach (var cs in raw) {
            Case("raw.sqlcsb." + (m++) + " " + cs, () => Dump(new SqlConnectionStringBuilder(cs)));
            Case("raw.sqlconn." + (m++) + " " + cs, () => { var c = new SqlConnection(cs); return c.ConnectionString + "|" + c.DataSource + "|" + c.Database + "|" + c.ConnectionTimeout + "|" + c.PacketSize + "|" + c.WorkstationId; });
            Case("raw.dbcsb." + (m++) + " " + cs, () => Dump(new DbConnectionStringBuilder { ConnectionString = cs }));
            Case("raw.dbcsbodbc." + (m++) + " " + cs, () => { var b = new DbConnectionStringBuilder(true) { ConnectionString = cs }; return Dump(b); });
            Case("raw.odbc." + (m++) + " " + cs, () => { var b = new OdbcConnectionStringBuilder(cs); return Dump(b) + "|" + b.Driver + "|" + b.Dsn; });
            Case("raw.odbcconn." + (m++) + " " + cs, () => { var c = new OdbcConnection(cs); return c.ConnectionString + "|" + c.Driver + "|" + c.DataSource + "|" + c.Database; });
        }
        Case("sqlcsb.props", () => { var b = new SqlConnectionStringBuilder(); return string.Join(",", b.GetType().GetProperties().Select(p => p.Name).OrderBy(x => x, StringComparer.Ordinal).ToArray()); });
        Case("sqlcsb.defaults", () => { var b = new SqlConnectionStringBuilder(); var sb = new StringBuilder(); foreach (var p in b.GetType().GetProperties().OrderBy(x => x.Name, StringComparer.Ordinal)) { if (p.GetIndexParameters().Length > 0 || p.DeclaringType != typeof(SqlConnectionStringBuilder)) continue; try { sb.Append(p.Name + "=" + p.GetValue(b, null) + ";"); } catch (Exception e) { sb.Append(p.Name + "=THROW " + e.InnerException.GetType().Name + ";"); } } return sb.ToString(); });
        Case("sqlconn.defaults", () => { var c = new SqlConnection(); return c.State + "|" + c.ConnectionString + "|" + c.ConnectionTimeout + "|" + c.Database + "|" + c.DataSource + "|" + c.PacketSize + "|" + c.ServerVersion; });
        Case("sqlconn.serverversion.closed", () => new SqlConnection("Data Source=x").ServerVersion);
        Case("sqlconn.open.noconnstr", () => new SqlConnection().Open());
        Case("sqlconn.open.twice", () => { var c = new SqlConnection("Data Source=127.0.0.1,1;Connect Timeout=2"); try { c.Open(); } catch (Exception e) { return e.GetType().Name; } return "ok"; });
        Case("sqlconn.open.refused", () => { var c = new SqlConnection("Data Source=127.0.0.1,1;Connect Timeout=3;Pooling=false"); c.Open(); });
        Case("sqlconn.open.badhost", () => { var c = new SqlConnection("Data Source=nosuchhost.invalid;Connect Timeout=3;Pooling=false"); c.Open(); });
        Case("sqlconn.begintrans.closed", () => new SqlConnection("Data Source=x").BeginTransaction());
        Case("sqlconn.changedb.closed", () => new SqlConnection("Data Source=x").ChangeDatabase("a"));
        Case("sqlconn.setcs.empty", () => { var c = new SqlConnection(); c.ConnectionString = ""; return c.ConnectionString; });
        Case("sqlconn.setcs.null", () => { var c = new SqlConnection(); c.ConnectionString = null; return c.ConnectionString; });
        Case("sqlconn.setcs.open", () => { var c = new SqlConnection("Data Source=x"); c.ConnectionString = "Data Source=y"; return c.ConnectionString; });
        Case("sqlconn.createcommand", () => { var c = new SqlConnection("Data Source=x"); var cmd = c.CreateCommand(); return cmd.Connection == c; });
        Case("sqlconn.clone", () => { var c = new SqlConnection("Data Source=x;Password=p;Persist Security Info=false"); return ((ICloneable)c).Clone().GetType().Name + "|" + c.ConnectionString; });
        Case("sqlconn.credential", () => { var pw = new System.Security.SecureString(); pw.AppendChar('a'); pw.MakeReadOnly(); var c = new SqlConnection("Data Source=x", new SqlCredential("u", pw)); return c.Credential.UserId; });
        Case("sqlconn.credential.withuid", () => { var pw = new System.Security.SecureString(); pw.MakeReadOnly(); var c = new SqlConnection("Data Source=x;UID=a", new SqlCredential("u", pw)); return c.Credential.UserId; });
        Case("sqlconn.statistics", () => { var c = new SqlConnection("Data Source=x"); c.StatisticsEnabled = true; var s = c.RetrieveStatistics(); return s.Count + "|" + string.Join(",", s.Keys.Cast<string>().OrderBy(x => x, StringComparer.Ordinal).ToArray()); });
        Case("sqlconn.clearpool", () => SqlConnection.ClearAllPools());
        Case("sqlconn.getschema.closed", () => new SqlConnection("Data Source=x").GetSchema());
        Case("sqlconn.workstationid", () => new SqlConnection("Data Source=x").WorkstationId == Environment.MachineName);
        Case("sqlconn.fireinfomsg", () => { var c = new SqlConnection(); c.FireInfoMessageEventOnUserErrors = true; return c.FireInfoMessageEventOnUserErrors; });
        Case("sqlconn.accesstoken", () => { var c = new SqlConnection("Data Source=x"); c.AccessToken = "t"; return c.AccessToken; });
        Case("sqlconn.accesstoken.pwd", () => { var c = new SqlConnection("Data Source=x;Password=p"); c.AccessToken = "t"; return c.AccessToken; });
    }
}
