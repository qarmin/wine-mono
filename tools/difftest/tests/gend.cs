using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Data.SqlClient;
using System.Data.SqlTypes;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;

// Seeded generated cases, part 3: System.Data (DataSet/DataTable/SqlTypes/connection strings) and System.Xml (readers, writers, schema, XLinq).
public static class GenD
{
    static ulong s = 0x7F4A7C15D1B3E2A9UL;
    static uint Next() { s ^= s << 13; s ^= s >> 7; s ^= s << 17; return (uint)(s >> 16); }
    static int R(int n) { return (int)(Next() % (uint)n); }
    static T Pick<T>(T[] a) { return a[R(a.Length)]; }
    static string Esc(string x)
    {
        var b = new StringBuilder();
        foreach (char c in x) b.Append(c < 127 && c >= 32 ? c.ToString() : "\\u" + ((int)c).ToString("x4"));
        return b.ToString();
    }
    static int n;
    static string Exc(Exception e)
    {
        var sb = new StringBuilder();
        for (int d = 0; e != null && d < 4; d++, e = e.InnerException) sb.Append(d > 0 ? " <- " : "").Append(e.GetType().FullName).Append(": ").Append(e.Message.Replace("\r", "").Replace("\n", "|"));
        return sb.ToString();
    }
    static void Run(string kind, string input, Func<object> f)
    {
        string r;
        try { r = Fmt(f()); } catch (Exception e) { r = "THROW " + Exc(e); }
        Console.Out.Write(kind + "." + (n++).ToString("d5") + " " + Esc(input) + "\t" + Esc(r) + "\n");
    }
    static string Fmt(object o)
    {
        if (o == null) return "null";
        if (o is string) return "\"" + (string)o + "\"";
        if (o is DBNull) return "DBNull";
        if (o is Array) return "[" + string.Join(",", ((Array)o).Cast<object>().Select(Fmt).ToArray()) + "]";
        if (o is INullable && ((INullable)o).IsNull) return o.GetType().Name + ":Null";
        if (o is IFormattable) return o.GetType().Name + ":" + ((IFormattable)o).ToString(null, CultureInfo.InvariantCulture);
        return o.GetType().Name + ":" + o;
    }
    static string Tok(string[] toks, int max)
    {
        var b = new StringBuilder(); int k = 1 + R(max);
        for (int i = 0; i < k; i++) b.Append(Pick(toks));
        return b.ToString();
    }

    static readonly string[] CsTok = { "Server=", "Data Source=", "Initial Catalog=", "Database=", "User ID=", "Password=", "Integrated Security=", "Trusted_Connection=", "Connect Timeout=", "Pooling=", "Max Pool Size=", "Min Pool Size=", "Application Name=", "Encrypt=", "MultipleActiveResultSets=", "Persist Security Info=", "Packet Size=", "AttachDBFilename=", "Failover Partner=", "Asynchronous Processing=", "Network Library=", "Workstation ID=", "TrustServerCertificate=", "ApplicationIntent=", ";", "=", "'", "\"", " ", "x", "y z", "true", "false", "yes", "no", "sspi", "10", "-1", "0", "100000", "(local)", ".", "localhost,1433", "tcp:host", "np:\\\\.\\pipe\\x", "ReadOnly", "ReadWrite", "{", "}", "a;b", "'a;b'", "\"a=b\"", "foo=bar", "Type System Version=", "Context Connection=", "Load Balance Timeout=", "Connection Lifetime=", "Enlist=", "Replication=", "Current Language=", "NET=" };
    static readonly string[] SqlStrTok = { "0", "1", "-1", "12.5", "1e3", "abc", "ABC", "", " ", "2020-01-02", "2020-01-02 10:20:30.123", "99999999999", "-0", "0.000001", "1,5", "NULL", "Null", "true", "false", "00000000-0000-0000-0000-000000000000", "é", "12345678901234567890123456789012345678", "3.14159265358979", "255", "256", "-129", "0x1F" };
    static readonly string[] SchTok = { "<xs:element name='a' type='xs:int'/>", "<xs:element name='b' type='xs:string'/>", "<xs:element name='c' type='xs:date' minOccurs='0'/>", "<xs:element name='d' type='xs:decimal' maxOccurs='3'/>", "<xs:element name='e' type='xs:boolean' nillable='true'/>", "<xs:element name='f' type='xs:dateTime'/>", "<xs:element name='g' type='xs:double'/>", "<xs:element name='h' type='xs:NCName'/>", "<xs:element name='i' type='xs:anyURI'/>", "<xs:element name='j' type='xs:hexBinary'/>", "<xs:element name='k' type='xs:duration'/>", "<xs:element name='l' type='xs:positiveInteger'/>", "<xs:element name='m'><xs:simpleType><xs:restriction base='xs:string'><xs:maxLength value='3'/></xs:restriction></xs:simpleType></xs:element>", "<xs:element name='n'><xs:simpleType><xs:restriction base='xs:int'><xs:minInclusive value='5'/><xs:maxExclusive value='10'/></xs:restriction></xs:simpleType></xs:element>", "<xs:element name='o'><xs:simpleType><xs:restriction base='xs:string'><xs:pattern value='[a-c]+'/></xs:restriction></xs:simpleType></xs:element>", "<xs:element name='p'><xs:simpleType><xs:restriction base='xs:string'><xs:enumeration value='x'/><xs:enumeration value='y'/></xs:restriction></xs:simpleType></xs:element>", "<xs:element name='q'><xs:simpleType><xs:list itemType='xs:int'/></xs:simpleType></xs:element>", "<xs:element name='r' type='xs:time'/>", "<xs:element name='s' type='xs:gYearMonth'/>", "<xs:element name='t' type='xs:float'/>", "<xs:element name='u' type='xs:unsignedByte'/>", "<xs:element name='v' type='xs:language'/>", "<xs:element name='w' type='xs:base64Binary'/>", "<xs:element name='x' type='xs:QName'/>", "<xs:element name='y' type='xs:ID'/>", "<xs:element name='z' type='xs:token'/>" };
    static readonly string[] ValTok = { "1", "0", "-3", "7", "12", "abc", "", "x", "y", "true", "false", "1.5", "2020-01-02", "2020-02-30", "2020-01-02T10:20:30", "2020-01-02T10:20:30Z", "NaN", "INF", "1e3", "ABCD", "abcd", "PT1H", "P1Y2M", "10:20:30", "2020-05", "http://x/y", "a:b", "  trim  ", "ab c", "255", "256", "1 2 3", "aab", "-0", "+5", "00012", "en-US", "xx" };
    static readonly string[] XmlTok = { "<a>", "</a>", "<b x='1'>", "</b>", "<c/>", "text", " ", "&amp;", "&lt;", "&#65;", "&#x1F600;", "&bad;", "<!--c-->", "<?pi x?>", "<![CDATA[d]]>", "<d:e xmlns:d='urn:d'>", "</d:e>", "<?xml version='1.0'?>", "<!DOCTYPE a>", "<!DOCTYPE a [<!ENTITY e 'v'>]>", "&e;", "\n", "\t", "é", "<a x='1' x='2'>", "<a:b/>", "xmlns:a='u'", "'", "\"", "=", "<", ">", "&", "]]>", "<![CDATA[", "<!--", "-->", "﻿", "<a xml:space='preserve'>", "<a xml:lang='en'>", "\r\n", "\ud800" };

    static DataSet MakeDs(int v)
    {
        var ds = new DataSet("ds");
        var p = ds.Tables.Add("P"); p.Columns.Add("id", typeof(int)); p.Columns.Add("name", typeof(string)); p.Columns.Add("d", typeof(DateTime)); p.Columns.Add("m", typeof(decimal)); p.Columns.Add("b", typeof(byte[])); p.Columns.Add("g", typeof(Guid)); p.Columns.Add("ts", typeof(TimeSpan));
        p.PrimaryKey = new[] { p.Columns["id"] };
        var c = ds.Tables.Add("C"); c.Columns.Add("cid", typeof(int)); c.Columns.Add("pid", typeof(int)); c.Columns.Add("v", typeof(double));
        ds.Relations.Add("rel", p.Columns["id"], c.Columns["pid"]);
        for (int i = 0; i < 4; i++) { p.Rows.Add(i, i == 2 ? null : "n" + i + (v & 1) , new DateTime(2020, 1, 1 + i, 3, 4, 5, i), i * 1.25m, new byte[] { (byte)i, 1 }, new Guid(i, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11), TimeSpan.FromMinutes(i)); c.Rows.Add(i * 10, i % 3, i * 0.5); }
        return ds;
    }

    static void Main()
    {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        for (int i = 0; i < 700; i++)
        {
            string cs = Tok(CsTok, 8);
            Run("sqlcsb", cs, () => { var b = new SqlConnectionStringBuilder(cs); return new object[] { b.ConnectionString, b.DataSource, b.InitialCatalog, b.UserID, b.IntegratedSecurity, b.ConnectTimeout, b.Pooling, b.MaxPoolSize, b.MinPoolSize, b.ApplicationName, b.Encrypt, b.MultipleActiveResultSets, b.PacketSize, b.WorkstationID, b.Keys.Count, b.IsFixedSize, b.ApplicationIntent, b.TrustServerCertificate, b.AsynchronousProcessing, b.Enlist, b.LoadBalanceTimeout, b.CurrentLanguage, b.AttachDBFilename, b.FailoverPartner, b.NetworkLibrary, b.PersistSecurityInfo }; });
            Run("dbcsb", cs, () => { var b = new DbConnectionStringBuilder(); b.ConnectionString = cs; return new object[] { b.ConnectionString, b.Count, string.Join("|", b.Keys.Cast<string>().ToArray()), string.Join("|", b.Values.Cast<object>().Select(x => Fmt(x)).ToArray()), b.ContainsKey("server"), b.ToString() }; });
            Run("sqlconn", cs, () => { var c = new SqlConnection(cs); return new object[] { c.ConnectionString, c.DataSource, c.Database, c.ConnectionTimeout, c.State, c.WorkstationId, c.PacketSize }; });
            Run("sqlcsbset", cs, () => { var b = new SqlConnectionStringBuilder(); string[] p = cs.Split(';'); foreach (var kv in p) { var q = kv.Split(new[] { '=' }, 2); if (q.Length == 2) b[q[0]] = q[1]; } return new object[] { b.ConnectionString, b.Count }; });
            Run("odbccsb", cs, () => { var b = new System.Data.Odbc.OdbcConnectionStringBuilder(cs); return new object[] { b.ConnectionString, b.Driver, b.Dsn, b.Count }; });
            Run("oledbcsb", cs, () => { var b = new System.Data.OleDb.OleDbConnectionStringBuilder(cs); return new object[] { b.ConnectionString, b.Provider, b.DataSource, b.Count }; });
            string st = Tok(SqlStrTok, 2), st2 = Tok(SqlStrTok, 2);
            Run("sqlint", st + "|" + st2, () => { var a = SqlInt32.Parse(st); var b = SqlInt32.Parse(st2); return new object[] { a, a + b, a * b, a / b, a % b, a - b, a == b, a < b, a.ToSqlString(), a.ToSqlDouble(), a.ToSqlDecimal(), a.ToSqlMoney(), a.ToSqlBoolean(), a & b, a | b, ~a, -a, a.CompareTo(b), a.GetHashCode() }; });
            Run("sqlint16", st, () => { var a = SqlInt16.Parse(st); return new object[] { a, a.ToSqlByte(), a.ToSqlInt64(), a + a, a * a, SqlInt16.MaxValue + a }; });
            Run("sqlint64", st, () => { var a = SqlInt64.Parse(st); return new object[] { a, a.ToSqlInt32(), a * a, a / a, SqlInt64.Mod(a, a), a.ToSqlSingle() }; });
            Run("sqlbyte", st, () => { var a = SqlByte.Parse(st); return new object[] { a, a + a, a - SqlByte.MaxValue, a.ToSqlInt16() }; });
            Run("sqldec", st + "|" + st2, () => { var a = SqlDecimal.Parse(st); var b = SqlDecimal.Parse(st2); return new object[] { a, a.Precision, a.Scale, a + b, a * b, a - b, a / b, SqlDecimal.Round(a, R(10) - 2), SqlDecimal.Truncate(a, R(5)), SqlDecimal.Power(a, 2), SqlDecimal.Abs(a), a.ToSqlInt32(), a.ToSqlDouble(), a.ToSqlString(), a == b, a.Value, a.ToSqlMoney(), SqlDecimal.AdjustScale(a, R(10) - 3, R(2) == 0), SqlDecimal.ConvertToPrecScale(a, 1 + R(38), R(10)), a.CompareTo(b) }; });
            Run("sqldbl", st + "|" + st2, () => { var a = SqlDouble.Parse(st); var b = SqlDouble.Parse(st2); return new object[] { a, a + b, a * b, a / b, a - b, a < b, a.ToSqlString(), a.ToSqlInt32(), a.ToSqlDecimal(), a.ToSqlMoney(), a.ToSqlSingle() }; });
            Run("sqlsingle", st, () => { var a = SqlSingle.Parse(st); return new object[] { a, a + a, a.ToSqlDouble(), a.ToSqlInt64(), a.ToSqlString() }; });
            Run("sqlmoney", st + "|" + st2, () => { var a = SqlMoney.Parse(st); var b = SqlMoney.Parse(st2); return new object[] { a, a + b, a * b, a / b, a - b, a.ToSqlInt32(), a.ToSqlString(), a.ToDecimal(), a.ToInt64(), a.ToDouble(), SqlMoney.MaxValue + a }; });
            Run("sqlstr", st + "|" + st2, () => { var a = new SqlString(st, 1033, (SqlCompareOptions)Pick(new[] { 0, 1, 2, 8, 0x20000000, 16, 32 })); var b = new SqlString(st2); return new object[] { a, a.CompareTo(b), a == b, a + b, a.ToSqlInt32(), a.ToSqlDouble(), a.ToSqlBoolean(), a.ToSqlDateTime(), a.ToSqlGuid(), a.ToSqlDecimal(), a.LCID, a.CompareInfo.Name, a.GetNonUnicodeBytes(), a.GetUnicodeBytes(), a.CultureInfo.Name, a.SqlCompareOptions, a.IsNull, a.GetHashCode() }; });
            Run("sqlbin", st + "|" + st2, () => { var a = new SqlBinary(Encoding.UTF8.GetBytes(st)); var b = new SqlBinary(Encoding.UTF8.GetBytes(st2)); return new object[] { a, a + b, a.CompareTo(b), a == b, a.Length, a.ToSqlGuid(), a.GetHashCode(), a[R(3)] }; });
            Run("sqldt", st, () => { var a = SqlDateTime.Parse(st); return new object[] { a, a.DayTicks, a.TimeTicks, a.Value, a + TimeSpan.FromHours(R(100)), a.ToSqlString(), SqlDateTime.MaxValue.Value, SqlDateTime.MinValue.Value, a.CompareTo(SqlDateTime.MaxValue) }; });
            Run("sqldtctor", st, () => { var d = new DateTime(1 + R(9999), 1 + R(12), 1 + R(28), R(24), R(60), R(60), R(1000)); var a = new SqlDateTime(d); return new object[] { a, a.DayTicks, a.TimeTicks, a.Value.Ticks, a.ToSqlString(), new SqlDateTime(R(100000) - 20000, R(30000000)) }; });
            Run("sqlguid", st, () => { var a = SqlGuid.Parse(st); return new object[] { a, a.ToByteArray(), a.CompareTo(SqlGuid.Parse("00000000-0000-0000-0000-000000000001")), a.ToSqlBinary(), a.ToSqlString() }; });
            Run("sqlbool", st, () => { var a = SqlBoolean.Parse(st); return new object[] { a, a.ByteValue, !a, a & SqlBoolean.True, a | SqlBoolean.Null, a ^ SqlBoolean.False, a.ToSqlString(), a.ToSqlInt32(), a.IsTrue, a.IsFalse }; });
            Run("sqlchars", st, () => { var a = new SqlChars(st.ToCharArray()); var by = new SqlBytes(Encoding.UTF8.GetBytes(st)); var ms = by.Stream; return new object[] { a.Length, a.ToSqlString(), by.Length, by.ToSqlBinary(), by.MaxLength, ms.Length, a.IsNull, a.MaxLength, a.Storage }; });
            Run("sqlxml", st, () => { var x = new SqlXml(XmlReader.Create(new StringReader("<a>" + st.Replace("&", "") + "</a>"))); return new object[] { x.Value, x.IsNull }; });
            Run("dbtype", st, () => { var par = new SqlParameter("@p" + st, Pick(new object[] { 1, "s", 1.5, DateTime.MinValue, new byte[] { 1 }, Guid.Empty, 1L, 1m, true, (short)1, (byte)1, 1f, TimeSpan.Zero, DateTimeOffset.MinValue, 'c', null, DBNull.Value, new int[0], new DataTable() })); return new object[] { par.SqlDbType, par.DbType, par.ParameterName, par.Size, par.Direction, par.IsNullable, par.Precision, par.Scale, par.Value, par.SourceVersion }; });
            Run("dbtype2", st, () => { var par = new SqlParameter(); par.DbType = (DbType)R(30); return new object[] { par.SqlDbType, par.DbType }; });
            Run("dbtype3", st, () => { var par = new SqlParameter(); par.SqlDbType = (SqlDbType)R(35); return new object[] { par.SqlDbType, par.DbType, par.ToString() }; });
            Run("sqlcmd", st, () => { var c = new SqlCommand("select " + st); var p = c.Parameters; p.AddWithValue("@a", st); p.Add("@b", SqlDbType.Int).Value = 5; p.Add("c", SqlDbType.VarChar, 10); return new object[] { p.Count, p.IndexOf("@a"), p.Contains("@b"), p["c"].Size, p[1].DbType, c.CommandTimeout, c.CommandType, c.UpdatedRowSource, c.CommandText, p.IndexOf("b"), p.IndexOf("@B"), p["@A"].Value }; });
            Run("builder", st, () => { var b = new SqlCommandBuilder(); return new object[] { b.QuoteIdentifier(st), b.UnquoteIdentifier("[" + st + "]"), b.QuotePrefix, b.QuoteSuffix, b.CatalogSeparator, b.SchemaSeparator, b.ConflictOption, b.SetAllValues }; });
            Run("dbprovider", st, () => { var f = DbProviderFactories.GetFactory(Pick(new[] { "System.Data.SqlClient", "System.Data.OleDb", "System.Data.Odbc", "System.Data.OracleClient", "System.Data.SqlServerCe.4.0", "Foo" })); return new object[] { f.GetType().Name, f.CanCreateDataSourceEnumerator, f.CreateConnection().GetType().Name, f.CreateCommand().GetType().Name, f.CreateConnectionStringBuilder().GetType().Name }; });
            Run("dbproviderlist", st, () => DbProviderFactories.GetFactoryClasses().Rows.Cast<DataRow>().Select(r => r["InvariantName"].ToString()).OrderBy(x => x).ToArray());
        }
        for (int i = 0; i < 400; i++)
        {
            int v = R(1000);
            Run("dswritexml", v.ToString(), () => { var ds = MakeDs(v); var sw = new StringWriter(); ds.WriteXml(sw, (XmlWriteMode)R(3)); return sw.ToString(); });
            Run("dsschema", v.ToString(), () => { var ds = MakeDs(v); var sw = new StringWriter(); ds.WriteXmlSchema(sw); return sw.ToString(); });
            Run("dsround", v.ToString(), () => { var ds = MakeDs(v); var sw = new StringWriter(); ds.WriteXml(sw, XmlWriteMode.WriteSchema); var d2 = new DataSet(); d2.ReadXml(new StringReader(sw.ToString())); var sw2 = new StringWriter(); d2.WriteXml(sw2); return sw2.ToString() + d2.Tables.Count + d2.Relations.Count; });
            Run("dsdiffgram", v.ToString(), () => { var ds = MakeDs(v); ds.AcceptChanges(); ds.Tables["P"].Rows[1]["name"] = "chg"; ds.Tables["P"].Rows[2].Delete(); ds.Tables["P"].Rows.Add(77, "new", DBNull.Value, DBNull.Value, DBNull.Value, DBNull.Value, DBNull.Value); var sw = new StringWriter(); ds.WriteXml(sw, XmlWriteMode.DiffGram); return sw.ToString(); });
            Run("dsmerge", v.ToString(), () => { var ds = MakeDs(v); var d2 = MakeDs(v + 1); d2.Tables["P"].Rows[0]["name"] = "m"; d2.Tables["P"].Rows.Add(50, "x", DBNull.Value, DBNull.Value, DBNull.Value, DBNull.Value, DBNull.Value); ds.Merge(d2, R(2) == 0, (MissingSchemaAction)R(4)); return string.Join(",", ds.Tables["P"].Rows.Cast<DataRow>().Select(r => r["id"] + ":" + r["name"] + ":" + r.RowState).ToArray()); });
            Run("dsrel", v.ToString(), () => { var ds = MakeDs(v); var p = ds.Tables["P"]; var c = ds.Tables["C"]; return new object[] { p.Rows[0].GetChildRows("rel").Length, c.Rows[1].GetParentRow("rel")["id"], p.Select("Count(Child(rel).v) > 0").Length, p.Compute("Sum(Child(rel).v)", ""), c.Compute("Max(Parent(rel).id)", "") }; });
            Run("dsconstr", v.ToString(), () => { var ds = MakeDs(v); var c = ds.Tables["C"]; c.Rows.Add(1, 99, 1.0); return c.Rows.Count; });
            Run("dsconstr2", v.ToString(), () => { var ds = MakeDs(v); var p = ds.Tables["P"]; p.Rows.Add(1, "dup", DBNull.Value, DBNull.Value, DBNull.Value, DBNull.Value, DBNull.Value); return p.Rows.Count; });
            Run("dsconstr3", v.ToString(), () => { var ds = MakeDs(v); var p = ds.Tables["P"]; p.Rows[1].Delete(); return p.Rows.Count + ":" + ds.HasChanges() + ":" + ds.Tables["C"].Rows.Count; });
            Run("dsconstr4", v.ToString(), () => { var ds = MakeDs(v); var p = ds.Tables["P"]; p.Columns["name"].AllowDBNull = false; return 1; });
            Run("dsconstr5", v.ToString(), () => { var ds = MakeDs(v); var p = ds.Tables["P"]; p.Columns["id"].AutoIncrement = true; p.Columns["id"].AutoIncrementSeed = -1; var r = p.NewRow(); return r["id"] + ":" + p.Columns["id"].AutoIncrementStep; });
            Run("dsconstr6", v.ToString(), () => { var ds = MakeDs(v); var p = ds.Tables["P"]; p.Columns["name"].MaxLength = 1; return 1; });
            Run("dsconstr7", v.ToString(), () => { var ds = MakeDs(v); var p = ds.Tables["P"]; p.Rows[0]["id"] = "xx"; return 1; });
            Run("dsconstr8", v.ToString(), () => { var ds = MakeDs(v); var p = ds.Tables["P"]; p.Rows[0]["nonexistent"] = 1; return 1; });
            Run("dsconstr9", v.ToString(), () => { var ds = MakeDs(v); var p = ds.Tables["P"]; var r = p.Rows[0]; r.BeginEdit(); r["name"] = "q"; r.CancelEdit(); r.Delete(); return r["name"]; });
            Run("dsview", v.ToString(), () => { var ds = MakeDs(v); var dv = new DataView(ds.Tables["P"], "id > 0", "name DESC, id", (DataViewRowState)Pick(new[] { 22, 2, 4, 8, 16, 32, 64 })); dv.AllowNew = true; var nr = dv.AddNew(); nr["id"] = 100; nr.EndEdit(); return new object[] { dv.Count, dv.Find(100), dv.FindRows(2).Length, dv.ToTable(true, "name").Rows.Count, dv.RowFilter, dv.Sort, dv[0]["id"] }; });
            Run("dsfind", v.ToString(), () => { var ds = MakeDs(v); var p = ds.Tables["P"]; return new object[] { p.Rows.Find(2) != null, p.Rows.Find(99) == null, p.Rows.Contains(1), p.Rows.Find(new object[] { 1, 2 }) }; });
            Run("dtxmlread", v.ToString(), () => { var t = new DataTable(); t.ReadXml(new StringReader("<r><T><a>" + v + "</a><b>x</b></T><T><a>1</a></T></r>")); return new object[] { t.TableName, t.Rows.Count, t.Columns.Count, string.Join(",", t.Columns.Cast<DataColumn>().Select(c => c.ColumnName + ":" + c.DataType.Name).ToArray()) }; });
            Run("dtinfer", v.ToString(), () => { var ds = new DataSet(); ds.ReadXml(new StringReader("<r><T><a>" + v + "</a><b>x<c>1</c></b><d at='1'/></T><T><a>1.5</a><e>2020-01-01</e></T><U>t</U></r>"), XmlReadMode.InferSchema); var sw = new StringWriter(); ds.WriteXmlSchema(sw); return sw.ToString(); });
            Run("dtcsv", v.ToString(), () => { var t = MakeDs(v).Tables["P"]; var o = new StringBuilder(); using (var rd = t.CreateDataReader()) { for (int c = 0; c < rd.FieldCount; c++) o.Append(rd.GetName(c) + ":" + rd.GetFieldType(c).Name + ":" + rd.GetDataTypeName(c) + ","); while (rd.Read()) { for (int c = 0; c < rd.FieldCount; c++) o.Append(rd.IsDBNull(c) ? "N" : Convert.ToString(rd[c], CultureInfo.InvariantCulture) + ";"); } } return o.ToString(); });
            Run("dtcopy", v.ToString(), () => { var t = MakeDs(v).Tables["P"]; var c = t.Clone(); var cp = t.Copy(); var ex = t.Select("id > 1", "id DESC"); return new object[] { c.Rows.Count, cp.Rows.Count, ex.Length, t.Rows[0].ItemArray, t.Columns["m"].Expression, t.PrimaryKey.Length, t.Rows[0].RowError, t.GetChanges() == null, t.ExtendedProperties.Count, t.Rows[0].HasErrors }; });
            Run("dtsortstr", v.ToString(), () => { var t = new DataTable(); t.Columns.Add("s", typeof(string)); t.CaseSensitive = R(2) == 0; t.Locale = CultureInfo.GetCultureInfo(Pick(new[] { "en-US", "pl-PL", "tr-TR", "de-DE", "sv-SE" })); foreach (var x in new[] { "a", "A", "b", "B", "á", "z", "ą", "i", "I", "ı", "İ", "ch", "c", "h", "ss", "ß", "aa", "ä" }) t.Rows.Add(x); return string.Join(",", t.Select("", "s").Select(r => r["s"].ToString()).ToArray()) + "|" + t.Select("s = 'a'").Length + t.Select("s LIKE 'a%'").Length + t.Select("s > 'a'").Length; });
            Run("dtcompare", v.ToString(), () => { var t = MakeDs(v).Tables["P"]; var expr = Pick(new[] { "id + 1", "name + 'x'", "IIF(id > 1, 'a', 'b')", "Convert(id, 'System.String')", "Len(name)", "Substring(name, 1, 1)", "d", "m * 2", "IsNull(name, 'none')", "Trim(name)", "id / 2", "id % 2", "-id", "id * 1.5", "m / 3", "Convert(d, 'System.String')", "Convert(m, 'System.Int32')", "Convert(name, 'System.Int32')", "'a' + id", "id + 'a'", "ts", "Sum(id)", "Count(name)", "Avg(m)", "StDev(id)", "Var(id)", "Min(name)", "Max(d)", "Convert(id, 'System.Decimal') / 3", "m + id", "id + 2147483647", "1/0", "0.0/0" }); t.Columns.Add("x", typeof(object), expr); return string.Join(",", t.Rows.Cast<DataRow>().Select(r => Fmt(r["x"])).ToArray()) + "|" + t.Columns["x"].DataType.Name; });
        }
        for (int i = 0; i < 500; i++)
        {
            string x = Tok(XmlTok, 9);
            Run("xmlread", x, () => { var rs = new XmlReaderSettings { DtdProcessing = (DtdProcessing)R(3), IgnoreWhitespace = R(2) == 0, IgnoreComments = R(2) == 0, ConformanceLevel = (ConformanceLevel)R(3), CheckCharacters = R(2) == 0 }; var r = XmlReader.Create(new StringReader(x), rs); var sb = new StringBuilder(); while (r.Read()) { sb.Append(r.NodeType + ":" + r.Name + ":" + r.Value + ":" + r.Depth + ":" + r.IsEmptyElement + ":" + r.AttributeCount + ";"); } return sb.ToString(); });
            Run("xmltext", x, () => { var r = new XmlTextReader(new StringReader(x)); r.Namespaces = R(2) == 0; r.EntityHandling = (EntityHandling)(R(2) + 1); r.WhitespaceHandling = (WhitespaceHandling)R(3); var sb = new StringBuilder(); while (r.Read()) { sb.Append(r.NodeType + ":" + r.Name + ":" + r.Value + ":" + r.LineNumber + ":" + r.LinePosition + ";"); } return sb.ToString(); });
            Run("xmldom", x, () => { var d = new XmlDocument(); d.PreserveWhitespace = R(2) == 0; d.LoadXml(x); var sw = new StringWriter(); d.Save(sw); return sw.ToString() + "|" + d.OuterXml + "|" + (d.DocumentElement == null ? "" : d.DocumentElement.InnerText + d.DocumentElement.Attributes.Count); });
            Run("xmlxlinq", x, () => { var d = XDocument.Parse(x, (LoadOptions)R(5)); return d.ToString(SaveOptions.None) + "|" + d.Declaration + "|" + d.Root.Name + "|" + d.Root.Value + "|" + d.Descendants().Count(); });
            Run("xmlwriter", x, () => { var sw = new StringWriter(); var ws = new XmlWriterSettings { Indent = R(2) == 0, OmitXmlDeclaration = R(2) == 0, NewLineHandling = (NewLineHandling)R(3), CheckCharacters = R(2) == 0, ConformanceLevel = (ConformanceLevel)R(3), NamespaceHandling = (NamespaceHandling)R(2), IndentChars = Pick(new[] { "  ", "\t", "" }), NewLineOnAttributes = R(2) == 0 }; using (var w = XmlWriter.Create(sw, ws)) { w.WriteStartElement("a", "urn:" + R(2)); w.WriteAttributeString("x", x); w.WriteString(x); w.WriteComment(R(2) == 0 ? x : "c"); w.WriteCData(R(2) == 0 ? "d" : x); w.WriteProcessingInstruction("pi", x); w.WriteElementString("b", x); w.WriteEntityRef("e"); w.WriteCharEntity('é'); w.WriteRaw(R(2) == 0 ? "<r/>" : x); w.WriteWhitespace(R(2) == 0 ? " " : x); w.WriteEndElement(); } return sw.ToString(); });
            Run("xmltextwriter", x, () => { var sw = new StringWriter(); var w = new XmlTextWriter(sw); w.Formatting = (Formatting)R(2); w.QuoteChar = R(2) == 0 ? '"' : '\''; w.Indentation = R(5); w.IndentChar = R(2) == 0 ? ' ' : '\t'; w.WriteStartDocument(R(2) == 0); w.WriteStartElement("a"); w.WriteAttributeString("n", x); w.WriteString(x); w.WriteElementString("p", "urn:p", x); w.WriteBase64(Encoding.UTF8.GetBytes(x), 0, Math.Min(5, x.Length)); w.WriteBinHex(Encoding.UTF8.GetBytes(x), 0, Math.Min(5, x.Length)); w.WriteName(x); w.WriteNmToken(x); w.WriteQualifiedName(x, "urn:a"); w.WriteValue(R(100) / 3.0); w.WriteEndDocument(); w.Flush(); return sw.ToString() + w.WriteState; });
            Run("xmlconv", x, () => new object[] { XmlConvert.EncodeName(x), XmlConvert.EncodeLocalName(x), XmlConvert.EncodeNmToken(x), XmlConvert.DecodeName(x), XmlConvert.VerifyName(x), XmlConvert.VerifyNCName(x), XmlConvert.VerifyNMTOKEN(x), XmlConvert.VerifyPublicId(x), XmlConvert.VerifyWhitespace(x), XmlConvert.VerifyXmlChars(x), XmlConvert.VerifyTOKEN(x), XmlConvert.IsXmlChar(x.Length > 0 ? x[0] : 'a'), XmlConvert.IsStartNCNameChar(x.Length > 0 ? x[0] : 'a') });
            Run("xmlnav", x, () => { var d = new XmlDocument(); d.LoadXml("<r a='1'>" + x.Replace("<?xml", "").Replace("<!DOCTYPE", "") + "</r>"); var nav = d.CreateNavigator(); var sb = new StringBuilder(); nav.MoveToFirstChild(); sb.Append(nav.OuterXml + "|" + nav.InnerXml + "|" + nav.Value + "|" + nav.HasChildren + "|" + nav.HasAttributes); while (nav.MoveToFollowing(System.Xml.XPath.XPathNodeType.Element)) sb.Append(nav.Name + nav.NamespaceURI + ";"); return sb.ToString(); });
            Run("xmlfrag", x, () => { var d = new XmlDocument(); var f = d.CreateDocumentFragment(); f.InnerXml = x; return f.OuterXml + f.ChildNodes.Count; });
            Run("xmlnsmgr", x, () => { var nt = new NameTable(); var m = new XmlNamespaceManager(nt); m.AddNamespace(x, "urn:" + x); return new object[] { m.LookupNamespace(x), m.LookupPrefix("urn:" + x), m.HasNamespace(x), m.DefaultNamespace, string.Join(",", m.Cast<string>().OrderBy(p => p).ToArray()) }; });
            Run("xmlqname", x, () => { var q = new XmlQualifiedName(x, "urn:q"); return new object[] { q.ToString(), q.IsEmpty, q.GetHashCode() == new XmlQualifiedName(x, "urn:q").GetHashCode(), XmlQualifiedName.ToString(x, "u"), XmlQualifiedName.Empty.ToString() }; });
        }
        for (int i = 0; i < 500; i++)
        {
            string schema = "<xs:schema xmlns:xs='http://www.w3.org/2001/XMLSchema'><xs:element name='r'><xs:complexType><xs:sequence>" + Tok(SchTok, 3) + "</xs:sequence></xs:complexType></xs:element></xs:schema>";
            string doc = "<r>" + string.Concat(Enumerable.Range(0, R(4)).Select(_ => { string tag = ((char)('a' + R(26))).ToString(); return "<" + tag + ">" + Pick(ValTok) + "</" + tag + ">"; }).ToArray()) + "</r>";
            Run("xsdval", schema + "||" + doc, () => { var set = new XmlSchemaSet(); var msgs = new List<string>(); set.ValidationEventHandler += (o, e) => msgs.Add(e.Severity + ":" + e.Message); set.Add(null, XmlReader.Create(new StringReader(schema))); set.Compile(); var rs = new XmlReaderSettings { ValidationType = ValidationType.Schema, Schemas = set }; rs.ValidationEventHandler += (o, e) => msgs.Add(e.Severity + ":" + e.Message); var r = XmlReader.Create(new StringReader(doc), rs); while (r.Read()) { } return string.Join("|", msgs.ToArray()) + "#" + set.GlobalElements.Count; });
            Run("xsdtype", doc, () => { string typ = Pick(new[] { "int", "decimal", "double", "float", "boolean", "date", "dateTime", "time", "duration", "gYear", "gYearMonth", "hexBinary", "base64Binary", "anyURI", "NCName", "token", "language", "byte", "unsignedInt", "positiveInteger", "negativeInteger", "string", "QName", "ID", "NMTOKEN", "long", "short", "integer", "nonNegativeInteger", "normalizedString", "Name", "gDay", "gMonth", "gMonthDay" }); string val = Pick(ValTok); var st = XmlSchemaType.GetBuiltInSimpleType(new XmlQualifiedName(typ, "http://www.w3.org/2001/XMLSchema")); return new object[] { st.TypeCode, st.Datatype.ValueType.Name, st.Datatype.Variety, st.Datatype.TokenizedType, st.Datatype.ParseValue(val, new NameTable(), new XmlNamespaceManager(new NameTable())) }; });
            Run("xsdtype2", doc, () => { string typ = Pick(new[] { "int", "decimal", "double", "float", "boolean", "date", "dateTime", "time", "duration", "gYear", "hexBinary", "base64Binary", "anyURI", "token", "byte", "unsignedInt", "positiveInteger", "string", "long", "integer", "gDay" }); string val = Pick(ValTok); var st = XmlSchemaType.GetBuiltInSimpleType(new XmlQualifiedName(typ, "http://www.w3.org/2001/XMLSchema")); var o = st.Datatype.ParseValue(val, new NameTable(), new XmlNamespaceManager(new NameTable())); return new object[] { Fmt(o), o.GetType().Name, Convert.ToString(o, CultureInfo.InvariantCulture) }; });
            Run("xmlconv2", doc, () => { string val = Pick(ValTok); return new object[] { XmlConvert.ToInt32(val), XmlConvert.ToDouble(val), XmlConvert.ToDecimal(val), XmlConvert.ToBoolean(val), XmlConvert.ToDateTime(val, XmlDateTimeSerializationMode.RoundtripKind), XmlConvert.ToDateTimeOffset(val), XmlConvert.ToTimeSpan(val), XmlConvert.ToGuid(val), XmlConvert.ToSingle(val), XmlConvert.ToByte(val), XmlConvert.ToInt64(val), XmlConvert.ToChar(val), XmlConvert.ToUInt16(val) }; });
            Run("xmlconv3", doc, () => { string val = Pick(ValTok); return new object[] { XmlConvert.ToString(R(100000) - 50000), XmlConvert.ToString((R(2000000) - 1000000) / 7.0), XmlConvert.ToString((float)(R(2000) - 1000) / 7f), XmlConvert.ToString((decimal)(R(2000) - 1000) / 7m), XmlConvert.ToString(new DateTime(1 + R(9999), 1 + R(12), 1 + R(28), R(24), R(60), R(60), R(1000)), (XmlDateTimeSerializationMode)R(4)), XmlConvert.ToString(TimeSpan.FromTicks(R(1000000) * 12345L - 6000000000L)), XmlConvert.ToString(R(2) == 0), XmlConvert.ToString(new DateTimeOffset(2020, 1, 1, 1, 1, 1, TimeSpan.FromMinutes(R(100) * 15 - 700))), XmlConvert.ToString(Guid.NewGuid()).Length, XmlConvert.ToString((char)('a' + R(10))), XmlConvert.ToString(double.NaN), XmlConvert.ToString(double.NegativeInfinity), XmlConvert.ToString(1e-7), XmlConvert.ToString(123456789012345678.0) }; });
            string xf = "<r xmlns:a='urn:a'><a:i id='1'>x</a:i><i id='2'/><j>y</j></r>";
            Run("xlinq", doc, () => { var d = XDocument.Parse(xf); XNamespace a = "urn:a"; d.Root.Add(new XElement("n", new XAttribute("k", R(10)), "t" + R(5)), new XComment("c"), new XCData("d"), new XProcessingInstruction("pi", "v")); d.Root.Element(a + "i").SetAttributeValue("zz", 1); d.Root.Elements().Where(e => e.Name.LocalName == "i").Remove(); d.Root.AddFirst(new XElement(a + "f", new XAttribute(XNamespace.Xmlns + "q", "urn:q"), 1.5, true, new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc), TimeSpan.FromMinutes(3), new Guid(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11), (double?)null)); return d.ToString() + "|" + (int?)d.Root.Element("n").Attribute("k") + "|" + d.Root.Descendants().Count() + "|" + d.Root.DescendantNodes().Count() + "|" + d.Root.GetNamespaceOfPrefix("q") + "|" + d.Root.Element(a + "f").Value; });
            Run("xlinqcast", doc, () => { string val = Pick(ValTok); var e = new XElement("e", val); return new object[] { (int)e, (double)e, (bool)e, (DateTime)e, (decimal)e, (long)e, (TimeSpan)e, (Guid)e, (DateTimeOffset)e, (float)e, (uint)e }; });
            Run("xlinqxpath", doc, () => { var d = XDocument.Parse(xf); string xp = Pick(new[] { "/r/i", "//j", "count(//*)", "//@id", "/r/*[1]", "string(//j)", "//a:i", "//*[@id='2']", "name(/*)", "sum(//@id)", "//text()", "/r/node()", "//comment()", "boolean(//k)" }); var m = new XmlNamespaceManager(new NameTable()); m.AddNamespace("a", "urn:a"); var o = System.Xml.XPath.Extensions.XPathEvaluate(d, xp, m); var en = o as System.Collections.IEnumerable; return o is string || en == null ? o : (object)en.Cast<object>().Select(Fmt).ToArray(); });
        }
    }
}
