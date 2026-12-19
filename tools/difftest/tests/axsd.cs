using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;

// XML Schema: XmlSchemaSet compilation, validation messages and line info, XmlSchemaInference, schema object model, XmlSchemaDatatype parsing, XmlConvert.
class P {
    static void Case(string id, Func<object> body) {
        string r = null;
        Action run = () => { try { var o = body(); r = o == null ? "null" : Convert.ToString(o, CultureInfo.InvariantCulture); } catch (Exception e) { r = "THROW " + e.GetType().FullName + " | " + e.Message + (e.InnerException != null ? " || " + e.InnerException.GetType().Name + ": " + e.InnerException.Message : ""); } };
        var t = new Thread(() => run(), 4 << 20); t.IsBackground = true; t.Start();
        if (!t.Join(30000)) r = "HANG";
        Console.WriteLine(id + "\t" + r.Replace("\r", "\\r").Replace("\n", "\\n"));
    }

    const string Xs = "http://www.w3.org/2001/XMLSchema";

    static string Compile(string xsd, out XmlSchemaSet set) {
        var log = new StringBuilder();
        set = new XmlSchemaSet();
        set.ValidationEventHandler += (s, e) => log.Append(e.Severity + ":" + e.Message + "@" + e.Exception.LineNumber + "," + e.Exception.LinePosition + ";");
        set.Add(null, XmlReader.Create(new StringReader(xsd)));
        set.Compile();
        return log.ToString();
    }

    static string Validate(string xsd, string xml, bool flags = false) {
        var log = new StringBuilder();
        try {
            var settings = new XmlReaderSettings { ValidationType = ValidationType.Schema };
            if (flags) settings.ValidationFlags |= XmlSchemaValidationFlags.ReportValidationWarnings | XmlSchemaValidationFlags.ProcessInlineSchema;
            settings.Schemas.Add(null, XmlReader.Create(new StringReader(xsd)));
            settings.ValidationEventHandler += (s, e) => log.Append(e.Severity + ":" + e.Message + "@" + e.Exception.LineNumber + "," + e.Exception.LinePosition + ";");
            using (var r = XmlReader.Create(new StringReader(xml), settings)) {
                while (r.Read()) {
                    if (r.SchemaInfo != null && r.NodeType == XmlNodeType.Element) log.Append("[" + r.LocalName + ":" + r.SchemaInfo.Validity + ":" + (r.SchemaInfo.SchemaType == null ? "-" : r.SchemaInfo.SchemaType.Name) + ":" + r.SchemaInfo.IsNil + ":" + r.SchemaInfo.IsDefault + "]");
                }
            }
        } catch (Exception e) { log.Append("THROW " + e.GetType().Name + ":" + e.Message); }
        return log.ToString();
    }

    static string Sch(string body) {
        return "<xs:schema xmlns:xs='" + Xs + "' xmlns:t='urn:t' targetNamespace='urn:t' elementFormDefault='qualified'>" + body + "</xs:schema>";
    }
    static string Sch0(string body) {
        return "<xs:schema xmlns:xs='" + Xs + "'>" + body + "</xs:schema>";
    }

    static void Main() {
        string[] types = { "string", "normalizedString", "token", "language", "Name", "NCName", "NMTOKEN", "NMTOKENS", "ID", "IDREF", "IDREFS", "ENTITY", "boolean", "decimal", "integer", "nonPositiveInteger", "negativeInteger", "long", "int", "short", "byte", "nonNegativeInteger", "unsignedLong", "unsignedInt", "unsignedShort", "unsignedByte", "positiveInteger", "float", "double", "duration", "dateTime", "time", "date", "gYearMonth", "gYear", "gMonthDay", "gDay", "gMonth", "hexBinary", "base64Binary", "anyURI", "QName", "anySimpleType", "anyType" };
        string[] inputs = { "", " ", "0", "-0", "1", "+1", "-1", "01", "1.5", "1e3", "INF", "-INF", "NaN", "true", "TRUE", "1 2 3", "abc", "a b", "a:b", ":a", "a.b-c_d", "1a", "9223372036854775807", "9223372036854775808", "-129", "255", "256", "65536", "2020-01-02", "2020-01-02T03:04:05", "2020-01-02T03:04:05Z", "2020-01-02T03:04:05.123456789+02:00", "24:00:00", "03:04:05", "0000-01-01", "-0001-01-01", "10000-01-01", "--01", "--01-02", "---02", "2020-13", "P1Y2M3DT4H5M6S", "PT0S", "P-1D", "AQID", "AQI", "0A1b", "0A1", "http://a/b c", "urn:x", "xs:int", " padded ", "x\ty", "\u00e9", "a\nb" };
        foreach (var t in types) {
            var tt = t;
            foreach (var inp in inputs) {
                var ii = inp;
                Case("dt.parse." + tt + "." + ii.Replace("\t", "\\t").Replace("\n", "\\n"), () => {
                    var dt = XmlSchemaType.GetBuiltInSimpleType(new XmlQualifiedName(tt, Xs));
                    if (dt == null) { var ct = XmlSchemaType.GetBuiltInComplexType(new XmlQualifiedName(tt, Xs)); return "complex:" + (ct == null ? "null" : ct.Name); }
                    var nt = new NameTable(); var mgr = new XmlNamespaceManager(nt); mgr.AddNamespace("xs", Xs);
                    object v = dt.Datatype.ParseValue(ii, nt, mgr);
                    return v.GetType().Name + "=" + (v is Array ? string.Join(",", ((Array)v).Cast<object>().Select(o => Convert.ToString(o, CultureInfo.InvariantCulture)).ToArray()) : Convert.ToString(v, CultureInfo.InvariantCulture)) + "|" + dt.Datatype.ValueType.Name + "|" + dt.Datatype.TypeCode + "|" + dt.Datatype.Variety + "|" + dt.TypeCode + "|" + dt.DerivedBy + "|" + (dt.BaseXmlSchemaType == null ? "-" : dt.BaseXmlSchemaType.Name);
                });
            }
        }
        foreach (var t in types) {
            var tt = t;
            Case("dt.info." + tt, () => {
                var dt = XmlSchemaType.GetBuiltInSimpleType(new XmlQualifiedName(tt, Xs));
                if (dt == null) { var ct = XmlSchemaType.GetBuiltInComplexType(new XmlQualifiedName(tt, Xs)); return ct == null ? "null" : ct.Name + "|" + ct.ContentType + "|" + ct.IsMixed; }
                return dt.Name + "|" + dt.QualifiedName + "|" + dt.Datatype.ValueType + "|" + dt.Datatype.TokenizedType + "|" + dt.Datatype.TypeCode + "|" + dt.Datatype.Variety + "|" + dt.TypeCode + "|" + dt.Content + "|" + dt.IsMixed + "|" + dt.Final + "|" + dt.FinalResolved + "|" + dt.DerivedBy;
            });
        }
        Case("dt.builtin.unknown", () => XmlSchemaType.GetBuiltInSimpleType(new XmlQualifiedName("foo", Xs)));
        Case("dt.builtin.null", () => XmlSchemaType.GetBuiltInSimpleType((XmlQualifiedName)null));
        Case("dt.builtin.typecode", () => string.Join(",", Enum.GetValues(typeof(XmlTypeCode)).Cast<XmlTypeCode>().Select(c => { var s = XmlSchemaType.GetBuiltInSimpleType(c); return c + "=" + (s == null ? "-" : s.Name); }).ToArray()));
        Case("dt.builtin.typecode.complex", () => XmlSchemaType.GetBuiltInComplexType(XmlTypeCode.Item) + "|" + XmlSchemaType.GetBuiltInComplexType(XmlTypeCode.UntypedAtomic));
        Case("dt.isderived", () => XmlSchemaType.IsDerivedFrom(XmlSchemaType.GetBuiltInSimpleType(XmlTypeCode.Int), XmlSchemaType.GetBuiltInSimpleType(XmlTypeCode.Decimal), XmlSchemaDerivationMethod.None) + "," + XmlSchemaType.IsDerivedFrom(XmlSchemaType.GetBuiltInSimpleType(XmlTypeCode.Decimal), XmlSchemaType.GetBuiltInSimpleType(XmlTypeCode.Int), XmlSchemaDerivationMethod.None));

        // compile errors and warnings, one schema each
        var schemas = new Dictionary<string, string> {
            { "empty", Sch("") },
            { "elem.simple", Sch("<xs:element name='a' type='xs:string'/>") },
            { "elem.noname", Sch("<xs:element type='xs:string'/>") },
            { "elem.badtype", Sch("<xs:element name='a' type='xs:foo'/>") },
            { "elem.undeftype", Sch("<xs:element name='a' type='t:nope'/>") },
            { "elem.dup", Sch("<xs:element name='a' type='xs:string'/><xs:element name='a' type='xs:int'/>") },
            { "elem.ref.undef", Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element ref='t:b'/></xs:sequence></xs:complexType></xs:element>") },
            { "elem.default.fixed", Sch("<xs:element name='a' type='xs:string' default='x' fixed='y'/>") },
            { "elem.default.bad", Sch("<xs:element name='a' type='xs:int' default='x'/>") },
            { "elem.minmax", Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element name='b' minOccurs='3' maxOccurs='2'/></xs:sequence></xs:complexType></xs:element>") },
            { "elem.maxzero", Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element name='b' maxOccurs='0'/></xs:sequence></xs:complexType></xs:element>") },
            { "elem.badocc", Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element name='b' minOccurs='x'/></xs:sequence></xs:complexType></xs:element>") },
            { "elem.upa", Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element name='b' minOccurs='0'/><xs:element name='b'/></xs:sequence></xs:complexType></xs:element>") },
            { "elem.upa.choice", Sch("<xs:element name='a'><xs:complexType><xs:choice><xs:element name='b'/><xs:element name='b'/></xs:choice></xs:complexType></xs:element>") },
            { "elem.all.max", Sch("<xs:element name='a'><xs:complexType><xs:all><xs:element name='b' maxOccurs='2'/></xs:all></xs:complexType></xs:element>") },
            { "elem.abstract", Sch("<xs:element name='a' abstract='true' type='xs:string'/>") },
            { "elem.nillable", Sch("<xs:element name='a' nillable='true' type='xs:string'/>") },
            { "elem.subst", Sch("<xs:element name='h' type='xs:string'/><xs:element name='m' type='xs:string' substitutionGroup='t:h'/>") },
            { "elem.subst.type", Sch("<xs:element name='h' type='xs:int'/><xs:element name='m' type='xs:string' substitutionGroup='t:h'/>") },
            { "elem.subst.cycle", Sch("<xs:element name='h' substitutionGroup='t:m'/><xs:element name='m' substitutionGroup='t:h'/>") },
            { "elem.idtype.default", Sch("<xs:element name='a' type='xs:ID' default='x'/>") },
            { "attr.simple", Sch("<xs:attribute name='x' type='xs:int'/>") },
            { "attr.use.fixed", Sch("<xs:element name='a'><xs:complexType><xs:attribute name='x' type='xs:int' use='required' default='1'/></xs:complexType></xs:element>") },
            { "attr.dup", Sch("<xs:element name='a'><xs:complexType><xs:attribute name='x'/><xs:attribute name='x'/></xs:complexType></xs:element>") },
            { "attr.twoid", Sch("<xs:element name='a'><xs:complexType><xs:attribute name='x' type='xs:ID'/><xs:attribute name='y' type='xs:ID'/></xs:complexType></xs:element>") },
            { "attr.xmlns", Sch("<xs:element name='a'><xs:complexType><xs:attribute name='xmlns'/></xs:complexType></xs:element>") },
            { "attr.ref.undef", Sch("<xs:element name='a'><xs:complexType><xs:attribute ref='t:q'/></xs:complexType></xs:element>") },
            { "attr.form.bad", Sch("<xs:attribute name='x' form='foo'/>") },
            { "attr.group.undef", Sch("<xs:element name='a'><xs:complexType><xs:attributeGroup ref='t:g'/></xs:complexType></xs:element>") },
            { "ct.simple.ext", Sch("<xs:complexType name='c'><xs:simpleContent><xs:extension base='xs:int'><xs:attribute name='u'/></xs:extension></xs:simpleContent></xs:complexType>") },
            { "ct.complex.ext", Sch("<xs:complexType name='b'><xs:sequence><xs:element name='x'/></xs:sequence></xs:complexType><xs:complexType name='c'><xs:complexContent><xs:extension base='t:b'><xs:sequence><xs:element name='y'/></xs:sequence></xs:extension></xs:complexContent></xs:complexType>") },
            { "ct.restrict.bad", Sch("<xs:complexType name='b'><xs:sequence><xs:element name='x'/></xs:sequence></xs:complexType><xs:complexType name='c'><xs:complexContent><xs:restriction base='t:b'><xs:sequence><xs:element name='z'/></xs:sequence></xs:restriction></xs:complexContent></xs:complexType>") },
            { "ct.cycle", Sch("<xs:complexType name='a'><xs:complexContent><xs:extension base='t:b'/></xs:complexContent></xs:complexType><xs:complexType name='b'><xs:complexContent><xs:extension base='t:a'/></xs:complexContent></xs:complexType>") },
            { "ct.final", Sch("<xs:complexType name='b' final='extension'/><xs:complexType name='c'><xs:complexContent><xs:extension base='t:b'/></xs:complexContent></xs:complexType>") },
            { "ct.mixed", Sch("<xs:complexType name='b' mixed='true'><xs:sequence><xs:element name='x'/></xs:sequence></xs:complexType>") },
            { "ct.dup", Sch("<xs:complexType name='b'/><xs:complexType name='b'/>") },
            { "ct.any", Sch("<xs:complexType name='b'><xs:sequence><xs:any namespace='##other' processContents='lax'/></xs:sequence></xs:complexType>") },
            { "ct.any.bad", Sch("<xs:complexType name='b'><xs:sequence><xs:any namespace='##other urn:x'/></xs:sequence></xs:complexType>") },
            { "ct.any.upa", Sch("<xs:element name='x'/><xs:complexType name='b'><xs:sequence><xs:element ref='t:x' minOccurs='0'/><xs:any namespace='##any'/></xs:sequence></xs:complexType>") },
            { "st.restrict.enum", Sch("<xs:simpleType name='s'><xs:restriction base='xs:string'><xs:enumeration value='a'/><xs:enumeration value='b'/></xs:restriction></xs:simpleType>") },
            { "st.restrict.bad", Sch("<xs:simpleType name='s'><xs:restriction base='xs:int'><xs:minLength value='1'/></xs:restriction></xs:simpleType>") },
            { "st.restrict.facetorder", Sch("<xs:simpleType name='s'><xs:restriction base='xs:int'><xs:minInclusive value='5'/><xs:maxInclusive value='1'/></xs:restriction></xs:simpleType>") },
            { "st.restrict.fixed", Sch("<xs:simpleType name='s'><xs:restriction base='xs:int'><xs:maxInclusive value='5' fixed='true'/></xs:restriction></xs:simpleType><xs:simpleType name='u'><xs:restriction base='t:s'><xs:maxInclusive value='4'/></xs:restriction></xs:simpleType>") },
            { "st.restrict.pattern", Sch("<xs:simpleType name='s'><xs:restriction base='xs:string'><xs:pattern value='[a-'/></xs:restriction></xs:simpleType>") },
            { "st.restrict.pattern.ok", Sch("<xs:simpleType name='s'><xs:restriction base='xs:string'><xs:pattern value='\\d{3}-[A-Z]+'/></xs:restriction></xs:simpleType>") },
            { "st.restrict.digits", Sch("<xs:simpleType name='s'><xs:restriction base='xs:decimal'><xs:totalDigits value='3'/><xs:fractionDigits value='5'/></xs:restriction></xs:simpleType>") },
            { "st.restrict.whitespace", Sch("<xs:simpleType name='s'><xs:restriction base='xs:token'><xs:whiteSpace value='preserve'/></xs:restriction></xs:simpleType>") },
            { "st.list", Sch("<xs:simpleType name='s'><xs:list itemType='xs:int'/></xs:simpleType>") },
            { "st.list.list", Sch("<xs:simpleType name='l'><xs:list itemType='xs:int'/></xs:simpleType><xs:simpleType name='s'><xs:list itemType='t:l'/></xs:simpleType>") },
            { "st.union", Sch("<xs:simpleType name='s'><xs:union memberTypes='xs:int xs:boolean'/></xs:simpleType>") },
            { "st.union.empty", Sch("<xs:simpleType name='s'><xs:union/></xs:simpleType>") },
            { "st.cycle", Sch("<xs:simpleType name='a'><xs:restriction base='t:b'/></xs:simpleType><xs:simpleType name='b'><xs:restriction base='t:a'/></xs:simpleType>") },
            { "st.enum.dup", Sch("<xs:simpleType name='s'><xs:restriction base='xs:string'><xs:enumeration value='a'/><xs:enumeration value='a'/></xs:restriction></xs:simpleType>") },
            { "st.enum.badvalue", Sch("<xs:simpleType name='s'><xs:restriction base='xs:int'><xs:enumeration value='a'/></xs:restriction></xs:simpleType>") },
            { "group.ref", Sch("<xs:group name='g'><xs:sequence><xs:element name='x'/></xs:sequence></xs:group><xs:element name='a'><xs:complexType><xs:group ref='t:g'/></xs:complexType></xs:element>") },
            { "group.undef", Sch("<xs:element name='a'><xs:complexType><xs:group ref='t:g'/></xs:complexType></xs:element>") },
            { "key.simple", Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element name='b' maxOccurs='unbounded'/></xs:sequence></xs:complexType><xs:key name='k'><xs:selector xpath='t:b'/><xs:field xpath='@id'/></xs:key></xs:element>") },
            { "key.badxpath", Sch("<xs:element name='a'><xs:key name='k'><xs:selector xpath='//['/><xs:field xpath='@id'/></xs:key></xs:element>") },
            { "keyref.undef", Sch("<xs:element name='a'><xs:keyref name='r' refer='t:nokey'><xs:selector xpath='.'/><xs:field xpath='@id'/></xs:keyref></xs:element>") },
            { "keyref.count", Sch("<xs:element name='a'><xs:key name='k'><xs:selector xpath='.'/><xs:field xpath='@a'/></xs:key><xs:keyref name='r' refer='t:k'><xs:selector xpath='.'/><xs:field xpath='@a'/><xs:field xpath='@b'/></xs:keyref></xs:element>") },
            { "import.missing", Sch("<xs:import namespace='urn:other' schemaLocation='nonexistent.xsd'/>") },
            { "include.missing", Sch("<xs:include schemaLocation='nonexistent.xsd'/>") },
            { "include.noloc", Sch("<xs:include/>") },
            { "import.same", Sch("<xs:import namespace='urn:t'/>") },
            { "notation", Sch("<xs:notation name='n' public='p'/>") },
            { "notation.none", Sch("<xs:notation name='n'/>") },
            { "annot", Sch("<xs:annotation><xs:documentation>doc</xs:documentation><xs:appinfo>app</xs:appinfo></xs:annotation><xs:element name='a'/>") },
            { "wrongroot", "<foo/>" },
            { "wrongns", "<schema xmlns='urn:nope'/>" },
            { "badattr", Sch("<xs:element name='a' foo='bar'/>") },
            { "badchild", Sch("<xs:element name='a'><xs:foo/></xs:element>") },
            { "badorder", Sch("<xs:element name='a'><xs:key name='k'><xs:selector xpath='.'/><xs:field xpath='@a'/></xs:key><xs:complexType/></xs:element>") },
            { "badname", Sch("<xs:element name='1a'/>") },
            { "badtns", "<xs:schema xmlns:xs='" + Xs + "' targetNamespace=''><xs:element name='a'/></xs:schema>" },
            { "version", "<xs:schema xmlns:xs='" + Xs + "' version='1.0 x' id='i'><xs:element name='a'/></xs:schema>" },
            { "defaultform", "<xs:schema xmlns:xs='" + Xs + "' elementFormDefault='bogus'/>" },
            { "blockdefault", "<xs:schema xmlns:xs='" + Xs + "' blockDefault='#all' finalDefault='list'><xs:element name='a'/></xs:schema>" },
            { "blockdefault.bad", "<xs:schema xmlns:xs='" + Xs + "' blockDefault='foo'><xs:element name='a'/></xs:schema>" },
            { "redefine", Sch("<xs:redefine schemaLocation='nonexistent.xsd'/>") },
            { "anytype.elem", Sch0("<xs:element name='a'/>") },
            { "xmlattr", Sch0("<xs:element name='a'><xs:complexType><xs:attribute ref='xml:lang'/></xs:complexType></xs:element>") },
            { "idc.duplicate", Sch("<xs:element name='a'><xs:key name='k'><xs:selector xpath='.'/><xs:field xpath='@a'/></xs:key><xs:key name='k'><xs:selector xpath='.'/><xs:field xpath='@a'/></xs:key></xs:element>") },
        };
        foreach (var kv in schemas) {
            var k = kv.Key; var xsd = kv.Value;
            Case("compile." + k, () => {
                XmlSchemaSet set; var log = Compile(xsd, out set);
                return log + "|IsCompiled=" + set.IsCompiled + "|El=" + set.GlobalElements.Count + "|Ty=" + set.GlobalTypes.Count + "|At=" + set.GlobalAttributes.Count + "|Cnt=" + set.Count;
            });
        }
        foreach (var kv in schemas) {
            var k = kv.Key; var xsd = kv.Value;
            Case("compile.read." + k, () => {
                var log = new StringBuilder();
                var sch = XmlSchema.Read(new StringReader(xsd), (s, e) => log.Append(e.Severity + ":" + e.Message + "@" + e.Exception.LineNumber + "," + e.Exception.LinePosition + ";"));
                return log + "|" + (sch == null ? "null" : sch.Items.Count + "," + sch.TargetNamespace + "," + sch.ElementFormDefault + "," + sch.AttributeFormDefault + "," + sch.BlockDefault + "," + sch.FinalDefault + "," + sch.Version + "," + sch.Id + "," + sch.IsCompiled);
            });
        }
        foreach (var kv in schemas) {
            var k = kv.Key; var xsd = kv.Value;
            Case("compile.write." + k, () => {
                var sch = XmlSchema.Read(new StringReader(xsd), null);
                var sw = new StringWriter();
                sch.Write(sw);
                return sw.ToString();
            });
        }

        // validation of instance documents
        var cases = new List<string[]> {
            new[] { "simple.ok", Sch("<xs:element name='a' type='xs:int'/>"), "<a xmlns='urn:t'>5</a>" },
            new[] { "simple.bad", Sch("<xs:element name='a' type='xs:int'/>"), "<a xmlns='urn:t'>x</a>" },
            new[] { "simple.empty", Sch("<xs:element name='a' type='xs:int'/>"), "<a xmlns='urn:t'/>" },
            new[] { "simple.ws", Sch("<xs:element name='a' type='xs:int'/>"), "<a xmlns='urn:t'> 5 </a>" },
            new[] { "simple.child", Sch("<xs:element name='a' type='xs:int'/>"), "<a xmlns='urn:t'><b/></a>" },
            new[] { "simple.noelem", Sch("<xs:element name='a' type='xs:int'/>"), "<b xmlns='urn:t'/>" },
            new[] { "simple.nons", Sch("<xs:element name='a' type='xs:int'/>"), "<a/>" },
            new[] { "simple.default", Sch("<xs:element name='a' type='xs:string' default='dd'/>"), "<a xmlns='urn:t'/>" },
            new[] { "simple.fixed.bad", Sch("<xs:element name='a' type='xs:string' fixed='dd'/>"), "<a xmlns='urn:t'>x</a>" },
            new[] { "simple.fixed.ok", Sch("<xs:element name='a' type='xs:string' fixed='dd'/>"), "<a xmlns='urn:t'>dd</a>" },
            new[] { "nil.ok", Sch("<xs:element name='a' type='xs:int' nillable='true'/>"), "<a xmlns='urn:t' xmlns:i='http://www.w3.org/2001/XMLSchema-instance' i:nil='true'/>" },
            new[] { "nil.content", Sch("<xs:element name='a' type='xs:int' nillable='true'/>"), "<a xmlns='urn:t' xmlns:i='http://www.w3.org/2001/XMLSchema-instance' i:nil='true'>5</a>" },
            new[] { "nil.notnillable", Sch("<xs:element name='a' type='xs:int'/>"), "<a xmlns='urn:t' xmlns:i='http://www.w3.org/2001/XMLSchema-instance' i:nil='true'/>" },
            new[] { "xsitype.ok", Sch("<xs:element name='a' type='xs:anyType'/>"), "<a xmlns='urn:t' xmlns:i='http://www.w3.org/2001/XMLSchema-instance' i:type='xs:int' xmlns:xs='" + Xs + "'>5</a>" },
            new[] { "xsitype.bad", Sch("<xs:element name='a' type='xs:int'/>"), "<a xmlns='urn:t' xmlns:i='http://www.w3.org/2001/XMLSchema-instance' i:type='xs:string' xmlns:xs='" + Xs + "'>5</a>" },
            new[] { "xsitype.unknown", Sch("<xs:element name='a' type='xs:anyType'/>"), "<a xmlns='urn:t' xmlns:i='http://www.w3.org/2001/XMLSchema-instance' i:type='q'>5</a>" },
            new[] { "seq.ok", Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element name='b'/><xs:element name='c'/></xs:sequence></xs:complexType></xs:element>"), "<a xmlns='urn:t'><b/><c/></a>" },
            new[] { "seq.missing", Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element name='b'/><xs:element name='c'/></xs:sequence></xs:complexType></xs:element>"), "<a xmlns='urn:t'><b/></a>" },
            new[] { "seq.order", Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element name='b'/><xs:element name='c'/></xs:sequence></xs:complexType></xs:element>"), "<a xmlns='urn:t'><c/><b/></a>" },
            new[] { "seq.extra", Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element name='b'/></xs:sequence></xs:complexType></xs:element>"), "<a xmlns='urn:t'><b/><b/></a>" },
            new[] { "seq.unexpected", Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element name='b'/></xs:sequence></xs:complexType></xs:element>"), "<a xmlns='urn:t'><z/></a>" },
            new[] { "seq.text", Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element name='b'/></xs:sequence></xs:complexType></xs:element>"), "<a xmlns='urn:t'>text<b/></a>" },
            new[] { "seq.mixed", Sch("<xs:element name='a'><xs:complexType mixed='true'><xs:sequence><xs:element name='b'/></xs:sequence></xs:complexType></xs:element>"), "<a xmlns='urn:t'>text<b/>more</a>" },
            new[] { "choice.ok", Sch("<xs:element name='a'><xs:complexType><xs:choice maxOccurs='3'><xs:element name='b'/><xs:element name='c'/></xs:choice></xs:complexType></xs:element>"), "<a xmlns='urn:t'><b/><c/><b/></a>" },
            new[] { "choice.toomany", Sch("<xs:element name='a'><xs:complexType><xs:choice maxOccurs='2'><xs:element name='b'/><xs:element name='c'/></xs:choice></xs:complexType></xs:element>"), "<a xmlns='urn:t'><b/><c/><b/></a>" },
            new[] { "all.ok", Sch("<xs:element name='a'><xs:complexType><xs:all><xs:element name='b'/><xs:element name='c' minOccurs='0'/></xs:all></xs:complexType></xs:element>"), "<a xmlns='urn:t'><c/><b/></a>" },
            new[] { "all.missing", Sch("<xs:element name='a'><xs:complexType><xs:all><xs:element name='b'/><xs:element name='c'/></xs:all></xs:complexType></xs:element>"), "<a xmlns='urn:t'><c/></a>" },
            new[] { "any.ok", Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:any processContents='skip' maxOccurs='unbounded'/></xs:sequence></xs:complexType></xs:element>"), "<a xmlns='urn:t'><q/><r/></a>" },
            new[] { "any.strict", Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:any processContents='strict'/></xs:sequence></xs:complexType></xs:element>"), "<a xmlns='urn:t'><q/></a>" },
            new[] { "any.lax", Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:any processContents='lax'/></xs:sequence></xs:complexType></xs:element>"), "<a xmlns='urn:t'><q/></a>" },
            new[] { "attr.required.missing", Sch("<xs:element name='a'><xs:complexType><xs:attribute name='x' use='required'/></xs:complexType></xs:element>"), "<a xmlns='urn:t'/>" },
            new[] { "attr.undeclared", Sch("<xs:element name='a'><xs:complexType><xs:attribute name='x'/></xs:complexType></xs:element>"), "<a xmlns='urn:t' y='1'/>" },
            new[] { "attr.prohibited", Sch("<xs:element name='a'><xs:complexType><xs:attribute name='x' use='prohibited'/></xs:complexType></xs:element>"), "<a xmlns='urn:t' x='1'/>" },
            new[] { "attr.badvalue", Sch("<xs:element name='a'><xs:complexType><xs:attribute name='x' type='xs:int'/></xs:complexType></xs:element>"), "<a xmlns='urn:t' x='q'/>" },
            new[] { "attr.default", Sch("<xs:element name='a'><xs:complexType><xs:attribute name='x' type='xs:int' default='7'/></xs:complexType></xs:element>"), "<a xmlns='urn:t'/>" },
            new[] { "attr.fixed.bad", Sch("<xs:element name='a'><xs:complexType><xs:attribute name='x' type='xs:int' fixed='7'/></xs:complexType></xs:element>"), "<a xmlns='urn:t' x='8'/>" },
            new[] { "attr.xmlns.ok", Sch("<xs:element name='a'/>"), "<a xmlns='urn:t' xmlns:foo='urn:f'/>" },
            new[] { "attr.xsi.unknown", Sch("<xs:element name='a'/>"), "<a xmlns='urn:t' xmlns:i='http://www.w3.org/2001/XMLSchema-instance' i:foo='1'/>" },
            new[] { "attr.anyattr", Sch("<xs:element name='a'><xs:complexType><xs:anyAttribute processContents='skip'/></xs:complexType></xs:element>"), "<a xmlns='urn:t' z='1'/>" },
            new[] { "facet.minlength", Sch("<xs:element name='a'><xs:simpleType><xs:restriction base='xs:string'><xs:minLength value='3'/></xs:restriction></xs:simpleType></xs:element>"), "<a xmlns='urn:t'>ab</a>" },
            new[] { "facet.maxlength", Sch("<xs:element name='a'><xs:simpleType><xs:restriction base='xs:string'><xs:maxLength value='3'/></xs:restriction></xs:simpleType></xs:element>"), "<a xmlns='urn:t'>abcd</a>" },
            new[] { "facet.length", Sch("<xs:element name='a'><xs:simpleType><xs:restriction base='xs:string'><xs:length value='3'/></xs:restriction></xs:simpleType></xs:element>"), "<a xmlns='urn:t'>ab</a>" },
            new[] { "facet.pattern", Sch("<xs:element name='a'><xs:simpleType><xs:restriction base='xs:string'><xs:pattern value='[a-c]+'/></xs:restriction></xs:simpleType></xs:element>"), "<a xmlns='urn:t'>abd</a>" },
            new[] { "facet.enum", Sch("<xs:element name='a'><xs:simpleType><xs:restriction base='xs:string'><xs:enumeration value='x'/><xs:enumeration value='y'/></xs:restriction></xs:simpleType></xs:element>"), "<a xmlns='urn:t'>z</a>" },
            new[] { "facet.mininc", Sch("<xs:element name='a'><xs:simpleType><xs:restriction base='xs:int'><xs:minInclusive value='3'/></xs:restriction></xs:simpleType></xs:element>"), "<a xmlns='urn:t'>2</a>" },
            new[] { "facet.minexc", Sch("<xs:element name='a'><xs:simpleType><xs:restriction base='xs:int'><xs:minExclusive value='3'/></xs:restriction></xs:simpleType></xs:element>"), "<a xmlns='urn:t'>3</a>" },
            new[] { "facet.maxinc", Sch("<xs:element name='a'><xs:simpleType><xs:restriction base='xs:int'><xs:maxInclusive value='3'/></xs:restriction></xs:simpleType></xs:element>"), "<a xmlns='urn:t'>4</a>" },
            new[] { "facet.maxexc", Sch("<xs:element name='a'><xs:simpleType><xs:restriction base='xs:int'><xs:maxExclusive value='3'/></xs:restriction></xs:simpleType></xs:element>"), "<a xmlns='urn:t'>3</a>" },
            new[] { "facet.total", Sch("<xs:element name='a'><xs:simpleType><xs:restriction base='xs:decimal'><xs:totalDigits value='3'/></xs:restriction></xs:simpleType></xs:element>"), "<a xmlns='urn:t'>1234</a>" },
            new[] { "facet.frac", Sch("<xs:element name='a'><xs:simpleType><xs:restriction base='xs:decimal'><xs:fractionDigits value='1'/></xs:restriction></xs:simpleType></xs:element>"), "<a xmlns='urn:t'>1.25</a>" },
            new[] { "facet.ws.collapse", Sch("<xs:element name='a'><xs:simpleType><xs:restriction base='xs:string'><xs:whiteSpace value='collapse'/><xs:enumeration value='a b'/></xs:restriction></xs:simpleType></xs:element>"), "<a xmlns='urn:t'>  a   b </a>" },
            new[] { "list.ok", Sch("<xs:element name='a'><xs:simpleType><xs:list itemType='xs:int'/></xs:simpleType></xs:element>"), "<a xmlns='urn:t'>1 2 3</a>" },
            new[] { "list.bad", Sch("<xs:element name='a'><xs:simpleType><xs:list itemType='xs:int'/></xs:simpleType></xs:element>"), "<a xmlns='urn:t'>1 x 3</a>" },
            new[] { "list.len", Sch("<xs:element name='a'><xs:simpleType><xs:restriction><xs:simpleType><xs:list itemType='xs:int'/></xs:simpleType><xs:maxLength value='2'/></xs:restriction></xs:simpleType></xs:element>"), "<a xmlns='urn:t'>1 2 3</a>" },
            new[] { "union.ok", Sch("<xs:element name='a'><xs:simpleType><xs:union memberTypes='xs:int xs:boolean'/></xs:simpleType></xs:element>"), "<a xmlns='urn:t'>true</a>" },
            new[] { "union.bad", Sch("<xs:element name='a'><xs:simpleType><xs:union memberTypes='xs:int xs:boolean'/></xs:simpleType></xs:element>"), "<a xmlns='urn:t'>foo</a>" },
            new[] { "id.dup", Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element name='b' maxOccurs='2'><xs:complexType><xs:attribute name='id' type='xs:ID'/></xs:complexType></xs:element></xs:sequence></xs:complexType></xs:element>"), "<a xmlns='urn:t'><b id='x'/><b id='x'/></a>" },
            new[] { "idref.missing", Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element name='b'><xs:complexType><xs:attribute name='r' type='xs:IDREF'/></xs:complexType></xs:element></xs:sequence></xs:complexType></xs:element>"), "<a xmlns='urn:t'><b r='nope'/></a>" },
            new[] { "key.dup", Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element name='b' maxOccurs='unbounded'><xs:complexType><xs:attribute name='id'/></xs:complexType></xs:element></xs:sequence></xs:complexType><xs:key name='k'><xs:selector xpath='t:b'/><xs:field xpath='@id'/></xs:key></xs:element>"), "<a xmlns='urn:t'><b id='1'/><b id='1'/></a>" },
            new[] { "key.missing", Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element name='b' maxOccurs='unbounded'><xs:complexType><xs:attribute name='id'/></xs:complexType></xs:element></xs:sequence></xs:complexType><xs:key name='k'><xs:selector xpath='t:b'/><xs:field xpath='@id'/></xs:key></xs:element>"), "<a xmlns='urn:t'><b/></a>" },
            new[] { "unique.dup", Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element name='b' maxOccurs='unbounded'><xs:complexType><xs:attribute name='id'/></xs:complexType></xs:element></xs:sequence></xs:complexType><xs:unique name='k'><xs:selector xpath='t:b'/><xs:field xpath='@id'/></xs:unique></xs:element>"), "<a xmlns='urn:t'><b id='1'/><b id='1'/></a>" },
            new[] { "keyref.bad", Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element name='b' maxOccurs='unbounded'><xs:complexType><xs:attribute name='id'/></xs:complexType></xs:element><xs:element name='c' maxOccurs='unbounded'><xs:complexType><xs:attribute name='r'/></xs:complexType></xs:element></xs:sequence></xs:complexType><xs:key name='k'><xs:selector xpath='t:b'/><xs:field xpath='@id'/></xs:key><xs:keyref name='kr' refer='t:k'><xs:selector xpath='t:c'/><xs:field xpath='@r'/></xs:keyref></xs:element>"), "<a xmlns='urn:t'><b id='1'/><c r='2'/></a>" },
            new[] { "abstract.use", Sch("<xs:element name='a' abstract='true' type='xs:string'/>"), "<a xmlns='urn:t'>x</a>" },
            new[] { "subst.ok", Sch("<xs:element name='h' type='xs:string'/><xs:element name='m' type='xs:string' substitutionGroup='t:h'/><xs:element name='a'><xs:complexType><xs:sequence><xs:element ref='t:h'/></xs:sequence></xs:complexType></xs:element>"), "<a xmlns='urn:t'><m>x</m></a>" },
            new[] { "dtd.entity", Sch("<xs:element name='a' type='xs:string'/>"), "<!DOCTYPE a [<!ENTITY e 'hi'>]><a xmlns='urn:t'>&e;</a>" },
            new[] { "malformed", Sch("<xs:element name='a'/>"), "<a xmlns='urn:t'><b></a>" },
            new[] { "empty.doc", Sch("<xs:element name='a'/>"), "" },
            new[] { "inline.schema", Sch("<xs:element name='a'/>"), "<a xmlns='urn:t'><xs:schema xmlns:xs='" + Xs + "'/></a>" },
            new[] { "schemalocation.hint", Sch("<xs:element name='a'/>"), "<a xmlns='urn:t' xmlns:i='http://www.w3.org/2001/XMLSchema-instance' i:schemaLocation='urn:o o.xsd'/>" },
            new[] { "datetime.bad", Sch("<xs:element name='a' type='xs:dateTime'/>"), "<a xmlns='urn:t'>2020-02-30T00:00:00</a>" },
            new[] { "date.ok", Sch("<xs:element name='a' type='xs:date'/>"), "<a xmlns='urn:t'>2020-02-29</a>" },
            new[] { "byte.range", Sch("<xs:element name='a' type='xs:byte'/>"), "<a xmlns='urn:t'>200</a>" },
            new[] { "qname", Sch("<xs:element name='a' type='xs:QName'/>"), "<a xmlns='urn:t' xmlns:p='urn:p'>p:x</a>" },
            new[] { "qname.unbound", Sch("<xs:element name='a' type='xs:QName'/>"), "<a xmlns='urn:t'>p:x</a>" },
            new[] { "hex.odd", Sch("<xs:element name='a' type='xs:hexBinary'/>"), "<a xmlns='urn:t'>ABC</a>" },
            new[] { "b64.bad", Sch("<xs:element name='a' type='xs:base64Binary'/>"), "<a xmlns='urn:t'>@@@</a>" },
            new[] { "bool.bad", Sch("<xs:element name='a' type='xs:boolean'/>"), "<a xmlns='urn:t'>yes</a>" },
            new[] { "float.inf", Sch("<xs:element name='a' type='xs:float'/>"), "<a xmlns='urn:t'>-INF</a>" },
            new[] { "float.nan.bad", Sch("<xs:element name='a' type='xs:float'/>"), "<a xmlns='urn:t'>nan</a>" },
            new[] { "uri.bad", Sch("<xs:element name='a' type='xs:anyURI'/>"), "<a xmlns='urn:t'>http://[bad</a>" },
            new[] { "lang.bad", Sch("<xs:element name='a' type='xs:language'/>"), "<a xmlns='urn:t'>abcdefghijk</a>" },
            new[] { "nmtoken.bad", Sch("<xs:element name='a' type='xs:NMTOKEN'/>"), "<a xmlns='urn:t'>a b</a>" },
            new[] { "duration.bad", Sch("<xs:element name='a' type='xs:duration'/>"), "<a xmlns='urn:t'>P</a>" },
            new[] { "ext.type", Sch("<xs:complexType name='b'><xs:sequence><xs:element name='x'/></xs:sequence></xs:complexType><xs:complexType name='c'><xs:complexContent><xs:extension base='t:b'><xs:sequence><xs:element name='y'/></xs:sequence></xs:extension></xs:complexContent></xs:complexType><xs:element name='a' type='t:c'/>"), "<a xmlns='urn:t'><x/><y/></a>" },
            new[] { "ext.type.bad", Sch("<xs:complexType name='b'><xs:sequence><xs:element name='x'/></xs:sequence></xs:complexType><xs:complexType name='c'><xs:complexContent><xs:extension base='t:b'><xs:sequence><xs:element name='y'/></xs:sequence></xs:extension></xs:complexContent></xs:complexType><xs:element name='a' type='t:c'/>"), "<a xmlns='urn:t'><y/><x/></a>" },
            new[] { "simplecontent", Sch("<xs:element name='a'><xs:complexType><xs:simpleContent><xs:extension base='xs:int'><xs:attribute name='u'/></xs:extension></xs:simpleContent></xs:complexType></xs:element>"), "<a xmlns='urn:t' u='1'>x</a>" },
            new[] { "emptycontent", Sch("<xs:element name='a'><xs:complexType/></xs:element>"), "<a xmlns='urn:t'>x</a>" },
            new[] { "emptycontent.ws", Sch("<xs:element name='a'><xs:complexType/></xs:element>"), "<a xmlns='urn:t'>  </a>" },
        };
        foreach (var c in cases) {
            var cc = c;
            Case("validate." + cc[0], () => Validate(cc[1], cc[2]));
            Case("validate.warn." + cc[0], () => Validate(cc[1], cc[2], true));
        }

        // XmlSchemaSet API
        Case("set.empty.compile", () => { var s = new XmlSchemaSet(); s.Compile(); return s.IsCompiled + "," + s.Count; });
        Case("set.add.null", () => new XmlSchemaSet().Add((XmlSchema)null));
        Case("set.add.reader.null", () => new XmlSchemaSet().Add(null, (XmlReader)null));
        Case("set.add.url.null", () => new XmlSchemaSet().Add(null, (string)null));
        Case("set.add.url.missing", () => new XmlSchemaSet().Add(null, "nonexistent.xsd"));
        Case("set.add.twice", () => { var s = new XmlSchemaSet(); var sch = XmlSchema.Read(new StringReader(Sch("<xs:element name='a'/>")), null); s.Add(sch); s.Add(sch); return s.Count; });
        Case("set.add.sameNs", () => { var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a'/>")))); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='b'/>")))); s.Compile(); return s.Count + "," + s.GlobalElements.Count; });
        Case("set.add.sameNs.dup", () => { var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a'/>")))); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a'/>")))); s.Compile(); return s.Count + "," + s.GlobalElements.Count; });
        Case("set.remove", () => { var s = new XmlSchemaSet(); var sch = s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a'/>")))); s.Compile(); var r = s.Remove(sch); return r != null && s.Count == 0 && !s.IsCompiled; });
        Case("set.remove.notin", () => new XmlSchemaSet().Remove(new XmlSchema()));
        Case("set.contains", () => { var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a'/>")))); return s.Contains("urn:t") + "," + s.Contains("urn:x") + "," + s.Contains((XmlSchema)null); });
        Case("set.schemas.ns", () => { var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a'/>")))); return s.Schemas("urn:t").Count + "," + s.Schemas("urn:x").Count + "," + s.Schemas().Count; });
        Case("set.reprocess", () => { var s = new XmlSchemaSet(); var sch = s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a'/>")))); s.Compile(); sch.Items.Add(new XmlSchemaElement { Name = "z" }); s.Reprocess(sch); return s.IsCompiled; });
        Case("set.reprocess.null", () => new XmlSchemaSet().Reprocess(null));
        Case("set.copyto", () => { var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a'/>")))); var a = new XmlSchema[2]; s.CopyTo(a, 1); return a[0] == null && a[1] != null; });
        Case("set.copyto.bad", () => { var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a'/>")))); s.CopyTo(new XmlSchema[1], 1); return 0; });
        Case("set.copyto.null", () => { new XmlSchemaSet().CopyTo(null, 0); return 0; });
        Case("set.globals", () => { var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='b'/><xs:element name='a'/><xs:attribute name='q'/><xs:complexType name='c'/><xs:simpleType name='d'><xs:restriction base='xs:string'/></xs:simpleType>")))); s.Compile(); return string.Join(",", s.GlobalElements.Names.Cast<XmlQualifiedName>().Select(n => n.ToString()).ToArray()) + "|" + string.Join(",", s.GlobalTypes.Names.Cast<XmlQualifiedName>().Select(n => n.ToString()).ToArray()) + "|" + s.GlobalAttributes.Count; });
        Case("set.globals.precompile", () => { var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='b'/>")))); return s.GlobalElements.Count + "," + s.GlobalTypes.Count; });
        Case("set.compilationsettings", () => { var s = new XmlSchemaSet(); return s.CompilationSettings.EnableUpaCheck + "," + (s.NameTable != null); });
        Case("set.upa.off", () => { var s = new XmlSchemaSet(); s.CompilationSettings = new XmlSchemaCompilationSettings { EnableUpaCheck = false }; var log = new StringBuilder(); s.ValidationEventHandler += (a, e) => log.Append(e.Message); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element name='b' minOccurs='0'/><xs:element name='b'/></xs:sequence></xs:complexType></xs:element>")))); s.Compile(); return log.ToString(); });
        Case("set.compile.nohandler", () => { var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a' type='t:nope'/>")))); s.Compile(); return s.IsCompiled; });
        Case("set.compile.noreader", () => { var s = new XmlSchemaSet(); var sch = XmlSchema.Read(new StringReader(Sch("<xs:element name='a' type='t:nope'/>")), null); s.Add(sch); s.Compile(); return s.IsCompiled; });
        Case("set.compile.twice", () => { var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a'/>")))); s.Compile(); s.Compile(); return s.IsCompiled; });
        Case("set.add.set", () => { var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a'/>")))); var t = new XmlSchemaSet(); t.Add(s); return t.Count; });
        Case("set.add.set.null", () => { new XmlSchemaSet().Add((XmlSchemaSet)null); return 0; });
        Case("set.add.ns.mismatch", () => new XmlSchemaSet().Add("urn:other", XmlReader.Create(new StringReader(Sch("<xs:element name='a'/>")))));
        Case("set.add.ns.empty", () => new XmlSchemaSet().Add("", XmlReader.Create(new StringReader(Sch0("<xs:element name='a'/>")))).TargetNamespace);
        Case("set.add.dtd", () => new XmlSchemaSet().Add(null, XmlReader.Create(new StringReader("<!DOCTYPE s [<!ENTITY e 'x'>]>" + Sch("<xs:element name='a'/>")))));
        Case("set.add.import.resolve", () => { var s = new XmlSchemaSet(); s.XmlResolver = new XmlUrlResolver(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:import namespace='http://www.w3.org/XML/1998/namespace'/>")))); s.Compile(); return s.Count; });
        Case("set.xmlns.schema", () => { var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a'/>")))); return s.Schemas().Cast<XmlSchema>().First().Namespaces.ToArray().Length + "," + s.Schemas().Cast<XmlSchema>().First().Namespaces.ToArray().Select(n => n.ToString()).FirstOrDefault(); });
        Case("set.add.xmlns.prefix.lookup", () => { var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a'/>")))); s.Compile(); var el = (XmlSchemaElement)s.GlobalElements[new XmlQualifiedName("a", "urn:t")]; return el.Name + "," + el.QualifiedName + "," + el.ElementSchemaType + "," + el.ElementSchemaType.Name + "," + el.LineNumber + "," + el.LinePosition + "," + el.SourceUri + "," + el.Parent.GetType().Name; });
        Case("set.psvi", () => { var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a' type='xs:int' default='3'/><xs:complexType name='c'><xs:sequence><xs:element name='z'/></xs:sequence><xs:attribute name='q'/></xs:complexType>")))); s.Compile(); var el = (XmlSchemaElement)s.GlobalElements[new XmlQualifiedName("a", "urn:t")]; var ct = (XmlSchemaComplexType)s.GlobalTypes[new XmlQualifiedName("c", "urn:t")]; return el.ElementSchemaType.QualifiedName + "," + el.DefaultValue + "," + el.IsAbstract + "," + el.BlockResolved + "," + el.FinalResolved + "," + ct.ContentType + "," + ct.ContentTypeParticle.GetType().Name + "," + ct.AttributeUses.Count + "," + ct.Attributes.Count + "," + ct.IsAbstract + "," + ct.BlockResolved + "," + ct.ContentModel + "," + (ct.AnyAttribute == null) + "," + ct.Particle.GetType().Name; });
        Case("set.psvi.attr", () => { var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:attribute name='q' type='xs:int' default='1'/>")))); s.Compile(); var a = (XmlSchemaAttribute)s.GlobalAttributes[new XmlQualifiedName("q", "urn:t")]; return a.AttributeSchemaType.Name + "," + a.DefaultValue + "," + a.Use + "," + a.Form + "," + a.SchemaTypeName + "," + a.QualifiedName; });
        Case("set.psvi.list", () => { var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:simpleType name='s'><xs:list itemType='xs:int'/></xs:simpleType>")))); s.Compile(); var t = (XmlSchemaSimpleType)s.GlobalTypes[new XmlQualifiedName("s", "urn:t")]; return t.Datatype.Variety + "," + t.Datatype.ValueType + "," + t.Content.GetType().Name + "," + t.DerivedBy + "," + t.BaseXmlSchemaType.Name + "," + t.TypeCode; });
        Case("set.psvi.union", () => { var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:simpleType name='s'><xs:union memberTypes='xs:int xs:boolean'/></xs:simpleType>")))); s.Compile(); var t = (XmlSchemaSimpleType)s.GlobalTypes[new XmlQualifiedName("s", "urn:t")]; var u = (XmlSchemaSimpleTypeUnion)t.Content; return t.Datatype.Variety + "," + t.Datatype.ValueType + "," + u.BaseMemberTypes.Length + "," + t.DerivedBy + "," + t.BaseXmlSchemaType.Name + "," + t.TypeCode; });
        Case("set.psvi.restrict", () => { var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:simpleType name='s'><xs:restriction base='xs:int'><xs:minInclusive value='1'/><xs:maxInclusive value='9'/></xs:restriction></xs:simpleType>")))); s.Compile(); var t = (XmlSchemaSimpleType)s.GlobalTypes[new XmlQualifiedName("s", "urn:t")]; var r = (XmlSchemaSimpleTypeRestriction)t.Content; return t.Datatype.Variety + "," + t.Datatype.ValueType + "," + r.Facets.Count + "," + r.BaseTypeName + "," + t.DerivedBy + "," + t.BaseXmlSchemaType.Name + "," + t.TypeCode + "," + t.Datatype.TypeCode; });
        Case("set.psvi.particle", () => { var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a'><xs:complexType><xs:sequence minOccurs='2' maxOccurs='unbounded'><xs:element name='b' minOccurs='0'/><xs:choice><xs:element name='c'/><xs:any/></xs:choice></xs:sequence></xs:complexType></xs:element>")))); s.Compile(); var el = (XmlSchemaElement)s.GlobalElements[new XmlQualifiedName("a", "urn:t")]; var ct = (XmlSchemaComplexType)el.ElementSchemaType; var seq = (XmlSchemaSequence)ct.ContentTypeParticle; return seq.MinOccurs + "," + seq.MaxOccurs + "," + seq.MaxOccursString + "," + seq.Items.Count + "," + string.Join(",", seq.Items.Cast<XmlSchemaObject>().Select(o => o.GetType().Name).ToArray()) + "," + ((XmlSchemaElement)seq.Items[0]).MinOccurs; });
        Case("set.schema.compile.obj", () => { var sch = new XmlSchema(); sch.Items.Add(new XmlSchemaElement { Name = "a", SchemaTypeName = new XmlQualifiedName("string", Xs) }); var log = new StringBuilder(); sch.Compile((s, e) => log.Append(e.Message)); return log + "," + sch.IsCompiled + "," + sch.Elements.Count; });
        Case("set.schema.compile.obj.bad", () => { var sch = new XmlSchema(); sch.Items.Add(new XmlSchemaElement { Name = "a", SchemaTypeName = new XmlQualifiedName("nope", Xs) }); var log = new StringBuilder(); sch.Compile((s, e) => log.Append(e.Message)); return log + "," + sch.IsCompiled; });
        Case("set.schema.write.obj", () => { var sch = new XmlSchema(); sch.TargetNamespace = "urn:o"; sch.Items.Add(new XmlSchemaElement { Name = "a", SchemaTypeName = new XmlQualifiedName("string", Xs) }); var ct = new XmlSchemaComplexType { Name = "c" }; var seq = new XmlSchemaSequence(); seq.Items.Add(new XmlSchemaElement { Name = "x", SchemaTypeName = new XmlQualifiedName("int", Xs), MinOccurs = 0 }); ct.Particle = seq; ct.Attributes.Add(new XmlSchemaAttribute { Name = "q", Use = XmlSchemaUse.Required, DefaultValue = "1" }); sch.Items.Add(ct); var sw = new StringWriter(); sch.Write(sw); return sw.ToString(); });
        Case("set.schema.write.obj.ns", () => { var sch = new XmlSchema(); sch.Items.Add(new XmlSchemaElement { Name = "a", SchemaTypeName = new XmlQualifiedName("string", Xs) }); var ns = new XmlSerializerNamespaces(); ns.Add("xsd", Xs); var sw = new StringWriter(); sch.Write(sw, new XmlNamespaceManager(new NameTable())); return sw.ToString(); });
        Case("set.schema.write.nulltype", () => { var sch = new XmlSchema(); sch.Items.Add(new XmlSchemaElement()); var sw = new StringWriter(); sch.Write(sw); return sw.ToString(); });
        Case("set.schema.write.compiled", () => { var sch = XmlSchema.Read(new StringReader(Sch("<xs:element name='a' type='xs:int'/>")), null); sch.Compile(null); var sw = new StringWriter(); sch.Write(sw); return sw.ToString(); });
        Case("set.schema.read.null", () => XmlSchema.Read((TextReader)null, null));
        Case("set.schema.read.nohandler.bad", () => XmlSchema.Read(new StringReader("<xs:schema xmlns:xs='" + Xs + "'><xs:element/></xs:schema>"), null).Items.Count);
        Case("set.schema.read.malformed", () => XmlSchema.Read(new StringReader("<xs:schema xmlns:xs='" + Xs + "'><xs:element"), null).Items.Count);
        Case("set.schema.read.unhandledattrs", () => { var s = XmlSchema.Read(new StringReader("<xs:schema xmlns:xs='" + Xs + "' xmlns:q='urn:q' q:a='1'><xs:element name='a' q:b='2'/></xs:schema>"), null); return s.UnhandledAttributes.Length + "," + ((XmlSchemaElement)s.Items[0]).UnhandledAttributes.Length + "," + s.UnhandledAttributes[0].Name + "," + s.UnhandledAttributes[0].Value; });
        Case("set.schema.namespaces", () => { var s = XmlSchema.Read(new StringReader("<xs:schema xmlns:xs='" + Xs + "' xmlns:q='urn:q' xmlns='urn:d'/>"), null); return string.Join(",", s.Namespaces.ToArray().Select(n => n.Name + "=" + n.Namespace).ToArray()); });
        Case("set.schema.static", () => XmlSchema.Namespace + "," + XmlSchema.InstanceNamespace);
        Case("set.schema.items.types", () => { var s = XmlSchema.Read(new StringReader(Sch("<xs:element name='a'/><xs:attribute name='b'/><xs:complexType name='c'/><xs:simpleType name='d'><xs:restriction base='xs:string'/></xs:simpleType><xs:group name='g'><xs:sequence/></xs:group><xs:attributeGroup name='ag'/><xs:notation name='n' public='p'/><xs:import namespace='urn:i'/><xs:include schemaLocation='x.xsd'/><xs:annotation/>")), null); return string.Join(",", s.Items.Cast<XmlSchemaObject>().Select(o => o.GetType().Name).ToArray()) + "|" + s.Includes.Count; });
        Case("set.schema.attributes.dict", () => { var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a'/><xs:attribute name='b'/><xs:complexType name='c'/><xs:notation name='n' public='p'/><xs:group name='g'><xs:sequence/></xs:group><xs:attributeGroup name='ag'/>")))); s.Compile(); var sc = s.Schemas().Cast<XmlSchema>().First(); return sc.Elements.Count + "," + sc.Attributes.Count + "," + sc.SchemaTypes.Count + "," + sc.Notations.Count + "," + sc.Groups.Count + "," + sc.AttributeGroups.Count; });
        Case("set.objtable", () => { var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a'/>")))); s.Compile(); var t = s.GlobalElements; return t.Contains(new XmlQualifiedName("a", "urn:t")) + "," + t.Contains(new XmlQualifiedName("a")) + "," + (t[new XmlQualifiedName("zz")] == null) + "," + t.Values.Count + "," + t.Names.Count; });
        Case("set.objtable.enum", () => { var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='b'/><xs:element name='a'/>")))); s.Compile(); var l = new List<string>(); var en = s.GlobalElements.GetEnumerator(); while (en.MoveNext()) l.Add(en.Key + "=" + ((XmlSchemaElement)en.Value).Name); return string.Join(",", l.ToArray()); });
        Case("set.schemaobject.api", () => { var e = new XmlSchemaElement { Name = "q" }; e.Id = "i"; e.Annotation = new XmlSchemaAnnotation(); return e.Id + "," + e.LineNumber + "," + e.LinePosition + "," + (e.SourceUri == null) + "," + (e.Parent == null) + "," + e.Namespaces.Count; });
        Case("set.schemaobject.collection", () => { var c = new XmlSchemaObjectCollection(); c.Add(new XmlSchemaElement { Name = "a" }); c.Insert(0, new XmlSchemaElement { Name = "b" }); return c.Count + "," + ((XmlSchemaElement)c[0]).Name + "," + c.IndexOf(c[1]) + "," + c.Contains(c[0]); });
        Case("set.schemaobject.collection.null", () => new XmlSchemaObjectCollection().Add(null));
        Case("set.schemaobject.collection.badtype", () => { var c = new XmlSchemaObjectCollection(); ((System.Collections.IList)c).Add("x"); return c.Count; });
        Case("set.element.defaults", () => { var e = new XmlSchemaElement(); return e.MinOccurs + "," + e.MaxOccurs + "," + e.MaxOccursString + "," + e.IsAbstract + "," + e.IsNillable + "," + e.Form + "," + e.Block + "," + e.Final + "," + (e.Name == null) + "," + e.RefName.IsEmpty + "," + e.SubstitutionGroup.IsEmpty; });
        Case("set.element.maxoccurs.bad", () => { var e = new XmlSchemaElement(); e.MaxOccursString = "foo"; return e.MaxOccurs; });
        Case("set.element.minoccurs.neg", () => { var e = new XmlSchemaElement(); e.MinOccurs = -1; return e.MinOccurs; });
        Case("set.element.maxoccurs.unbounded", () => { var e = new XmlSchemaElement(); e.MaxOccursString = "unbounded"; return e.MaxOccurs + "," + e.MaxOccursString; });
        Case("set.element.maxoccurs.max", () => { var e = new XmlSchemaElement(); e.MaxOccurs = decimal.MaxValue; return e.MaxOccurs + "," + e.MaxOccursString; });
        Case("set.attribute.defaults", () => { var a = new XmlSchemaAttribute(); return a.Use + "," + a.Form + "," + (a.DefaultValue == null) + "," + (a.FixedValue == null); });
        Case("set.enumfacet", () => { var f = new XmlSchemaEnumerationFacet { Value = "x" }; return f.Value + "," + f.IsFixed; });
        Case("set.docs.annotation", () => { var s = XmlSchema.Read(new StringReader(Sch("<xs:element name='a'><xs:annotation><xs:documentation xml:lang='en'>hello</xs:documentation><xs:appinfo source='s'>app</xs:appinfo></xs:annotation></xs:element>")), null); var e = (XmlSchemaElement)s.Items[0]; var d = (XmlSchemaDocumentation)e.Annotation.Items[0]; var a = (XmlSchemaAppInfo)e.Annotation.Items[1]; return d.Language + "," + d.Markup.Length + "," + d.Markup[0].Value + "," + a.Source + "," + a.Markup.Length; });

        // XmlSchemaValidator push API
        Case("validator.push", () => {
            var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element name='b' type='xs:int'/></xs:sequence><xs:attribute name='x' type='xs:int'/></xs:complexType></xs:element>")))); s.Compile();
            var log = new StringBuilder();
            var v = new XmlSchemaValidator(new NameTable(), s, new XmlNamespaceManager(new NameTable()), XmlSchemaValidationFlags.None);
            v.ValidationEventHandler += (o, e) => log.Append(e.Severity + ":" + e.Message + ";");
            v.Initialize();
            var info = new XmlSchemaInfo();
            v.ValidateElement("a", "urn:t", info); log.Append("[" + info.Validity + "]");
            v.ValidateAttribute("x", "", "5", info); log.Append("[" + info.Validity + "]");
            v.ValidateEndOfAttributes(info);
            v.ValidateElement("b", "urn:t", info);
            v.ValidateEndOfAttributes(info);
            v.ValidateText("zz");
            v.ValidateEndElement(info); log.Append("[" + info.Validity + "]");
            v.ValidateEndElement(info); log.Append("[" + info.Validity + "]");
            v.EndValidation();
            return log.ToString();
        });
        Case("validator.badorder", () => { var s = new XmlSchemaSet(); s.Compile(); var v = new XmlSchemaValidator(new NameTable(), s, new XmlNamespaceManager(new NameTable()), XmlSchemaValidationFlags.None); v.ValidateEndElement(null); return 0; });
        Case("validator.noinit", () => { var s = new XmlSchemaSet(); s.Compile(); var v = new XmlSchemaValidator(new NameTable(), s, new XmlNamespaceManager(new NameTable()), XmlSchemaValidationFlags.None); v.ValidateElement("a", "", null); return 0; });
        Case("validator.expected", () => {
            var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element name='b'/><xs:element name='c'/></xs:sequence><xs:attribute name='x'/></xs:complexType></xs:element>")))); s.Compile();
            var v = new XmlSchemaValidator(new NameTable(), s, new XmlNamespaceManager(new NameTable()), XmlSchemaValidationFlags.None); v.Initialize();
            var sb = new StringBuilder();
            sb.Append(string.Join(",", v.GetExpectedParticles().Select(p => p.GetType().Name + ":" + ((XmlSchemaElement)p).Name).ToArray()));
            v.ValidateElement("a", "urn:t", null);
            sb.Append("|" + string.Join(",", v.GetExpectedAttributes().Select(p => p.Name).ToArray()));
            v.ValidateEndOfAttributes(null);
            sb.Append("|" + string.Join(",", v.GetExpectedParticles().Select(p => ((XmlSchemaElement)p).Name).ToArray()));
            v.ValidateElement("b", "urn:t", null); v.ValidateEndOfAttributes(null); v.ValidateEndElement(null);
            sb.Append("|" + string.Join(",", v.GetExpectedParticles().Select(p => ((XmlSchemaElement)p).Name).ToArray()));
            return sb.ToString();
        });
        Case("validator.ctor.null", () => new XmlSchemaValidator(null, new XmlSchemaSet(), new XmlNamespaceManager(new NameTable()), XmlSchemaValidationFlags.None));
        Case("validator.ctor.null.set", () => new XmlSchemaValidator(new NameTable(), null, new XmlNamespaceManager(new NameTable()), XmlSchemaValidationFlags.None));
        Case("validator.ctor.null.nsmgr", () => new XmlSchemaValidator(new NameTable(), new XmlSchemaSet(), null, XmlSchemaValidationFlags.None));
        Case("validator.uncompiled", () => { var v = new XmlSchemaValidator(new NameTable(), new XmlSchemaSet(), new XmlNamespaceManager(new NameTable()), XmlSchemaValidationFlags.None); v.Initialize(); v.ValidateElement("a", "", null); return 0; });
        Case("validator.initialize.elem", () => {
            var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a' type='xs:int'/>")))); s.Compile();
            var v = new XmlSchemaValidator(new NameTable(), s, new XmlNamespaceManager(new NameTable()), XmlSchemaValidationFlags.None);
            v.Initialize((XmlSchemaElement)s.GlobalElements[new XmlQualifiedName("a", "urn:t")]);
            var log = new StringBuilder(); v.ValidationEventHandler += (o, e) => log.Append(e.Message);
            var info = new XmlSchemaInfo();
            v.ValidateElement("a", "urn:t", info); v.ValidateEndOfAttributes(info);
            object val; v.ValidateText("x"); val = v.ValidateEndElement(info);
            return log + "," + info.Validity + "," + val;
        });
        Case("validator.endelement.typedvalue", () => {
            var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a' type='xs:int'/>")))); s.Compile();
            var v = new XmlSchemaValidator(new NameTable(), s, new XmlNamespaceManager(new NameTable()), XmlSchemaValidationFlags.None); v.Initialize();
            v.ValidateElement("a", "urn:t", null); v.ValidateEndOfAttributes(null); v.ValidateText(" 12 ");
            var val = v.ValidateEndElement(null, 5);
            return val + "," + val.GetType().Name;
        });
        Case("validator.skip", () => {
            var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element name='b'/></xs:sequence></xs:complexType></xs:element>")))); s.Compile();
            var log = new StringBuilder();
            var v = new XmlSchemaValidator(new NameTable(), s, new XmlNamespaceManager(new NameTable()), XmlSchemaValidationFlags.None); v.Initialize(); v.ValidationEventHandler += (o, e) => log.Append(e.Message);
            v.ValidateElement("a", "urn:t", null); v.ValidateEndOfAttributes(null); v.ValidateElement("z", "urn:t", null); v.SkipToEndElement(null); v.ValidateEndElement(null);
            return log.ToString();
        });
        Case("validator.whitespace", () => {
            var s = new XmlSchemaSet(); s.Add(null, XmlReader.Create(new StringReader(Sch("<xs:element name='a'><xs:complexType><xs:sequence><xs:element name='b'/></xs:sequence></xs:complexType></xs:element>")))); s.Compile();
            var log = new StringBuilder();
            var v = new XmlSchemaValidator(new NameTable(), s, new XmlNamespaceManager(new NameTable()), XmlSchemaValidationFlags.None); v.Initialize(); v.ValidationEventHandler += (o, e) => log.Append(e.Message);
            v.ValidateElement("a", "urn:t", null); v.ValidateEndOfAttributes(null); v.ValidateWhitespace("  "); v.ValidateText("x"); v.ValidateWhitespace("x");
            return log.ToString();
        });

        // schema inference
        var infDocs = new Dictionary<string, string> {
            { "simple", "<a><b>1</b><c>x</c></a>" },
            { "attrs", "<a x='1' y='true' z='2020-01-01'/>" },
            { "repeat", "<a><b>1</b><b>2</b><b>3.5</b></a>" },
            { "mixed", "<a>text<b/>more</a>" },
            { "ns", "<a xmlns='urn:x' xmlns:p='urn:p'><p:b p:q='1'/></a>" },
            { "empty", "<a/>" },
            { "types", "<a><i>5</i><l>9999999999</l><d>1.5</d><b>false</b><t>2020-01-01T00:00:00</t><s>hello</s><u>http://x</u><g>P1D</g><h>12:30:00</h></a>" },
            { "optional", "<a><b/><c/></a>" },
            { "nested", "<a><b><c><d>1</d></c></b></a>" },
            { "recursive", "<a><a><a/></a></a>" },
            { "choice", "<a><b/><c/><b/></a>" },
            { "bool01", "<a><b>1</b><b>0</b></a>" },
            { "int.bool", "<a><b>true</b><b>5</b></a>" },
            { "nil", "<a xmlns:i='http://www.w3.org/2001/XMLSchema-instance' i:nil='true'/>" },
            { "ws", "<a>  </a>" },
            { "neg", "<a>-5</a>" },
            { "byte", "<a>200</a>" },
            { "sbyte", "<a>-100</a>" },
            { "short", "<a>-30000</a>" },
            { "ushort", "<a>60000</a>" },
            { "uint", "<a>3000000000</a>" },
            { "ulong", "<a>18446744073709551615</a>" },
            { "float", "<a>1E5</a>" },
            { "double", "<a>1.7976931348623157E+308</a>" },
            { "date", "<a>2020-01-01</a>" },
            { "datez", "<a>2020-01-01Z</a>" },
            { "timez", "<a>12:00:00+01:00</a>" },
            { "base64", "<a>AQID</a>" },
            { "hex", "<a>0A1B</a>" },
            { "qname", "<a xmlns:p='urn:p'>p:x</a>" },
            { "gyear", "<a>2020</a>" },
            { "attr.ns", "<a xmlns:p='urn:p' p:x='1' y='2'/>" },
            { "xsi", "<a xmlns:i='http://www.w3.org/2001/XMLSchema-instance' i:type='foo'/>" },
        };
        foreach (var kv in infDocs) {
            var k = kv.Key; var doc = kv.Value;
            Case("infer." + k, () => {
                var inf = new XmlSchemaInference();
                var set = inf.InferSchema(XmlReader.Create(new StringReader(doc)));
                var sb = new StringBuilder();
                foreach (XmlSchema s in set.Schemas()) { var sw = new StringWriter(); s.Write(sw); sb.Append(sw.ToString()).Append("||"); }
                return sb.ToString();
            });
            Case("infer.relaxed." + k, () => {
                var inf = new XmlSchemaInference { Occurrence = XmlSchemaInference.InferenceOption.Relaxed, TypeInference = XmlSchemaInference.InferenceOption.Relaxed };
                var set = inf.InferSchema(XmlReader.Create(new StringReader(doc)));
                var sb = new StringBuilder();
                foreach (XmlSchema s in set.Schemas()) { var sw = new StringWriter(); s.Write(sw); sb.Append(sw.ToString()).Append("||"); }
                return sb.ToString();
            });
        }
        Case("infer.refine", () => {
            var inf = new XmlSchemaInference();
            var set = inf.InferSchema(XmlReader.Create(new StringReader("<a><b>1</b></a>")));
            set = inf.InferSchema(XmlReader.Create(new StringReader("<a><b>x</b><c/></a>")), set);
            var sw = new StringWriter(); foreach (XmlSchema s in set.Schemas()) s.Write(sw); return sw.ToString();
        });
        Case("infer.malformed", () => new XmlSchemaInference().InferSchema(XmlReader.Create(new StringReader("<a><b></a>"))).Count);
        Case("infer.null", () => new XmlSchemaInference().InferSchema(null));
        Case("infer.empty", () => new XmlSchemaInference().InferSchema(XmlReader.Create(new StringReader(""))).Count);
        Case("infer.defaults", () => { var i = new XmlSchemaInference(); return i.Occurrence + "," + i.TypeInference; });
        Case("infer.ns.set", () => { var inf = new XmlSchemaInference(); var set = inf.InferSchema(XmlReader.Create(new StringReader("<a xmlns='urn:x'/>")), new XmlSchemaSet()); return set.Count; });
        Case("infer.refine.badns", () => { var inf = new XmlSchemaInference(); var set = inf.InferSchema(XmlReader.Create(new StringReader("<a xmlns='urn:x'><b/></a>"))); set = inf.InferSchema(XmlReader.Create(new StringReader("<a xmlns='urn:x'><b><c/></b></a>")), set); var sw = new StringWriter(); foreach (XmlSchema s in set.Schemas()) s.Write(sw); return sw.ToString(); });
        Case("infer.refine.conflict", () => { var inf = new XmlSchemaInference(); var set = inf.InferSchema(XmlReader.Create(new StringReader("<a><b x='1'/></a>"))); set = inf.InferSchema(XmlReader.Create(new StringReader("<a><b x='s'/></a>")), set); var sw = new StringWriter(); foreach (XmlSchema s in set.Schemas()) s.Write(sw); return sw.ToString(); });

        // XmlConvert and XmlReader typed access related to xsd datatypes
        string[] convInputs = { "", "0", "-0", "1", "1.0", "+1", "1e3", "INF", "-INF", "NaN", "Infinity", "inf", " 1 ", "true", "True", "TRUE", "1", "0", "yes", "2020-01-02T03:04:05", "2020-01-02T03:04:05.1234567Z", "2020-01-02T03:04:05+02:00", "2020-01-02", "P1D", "PT1H", "P1Y", "-P1D", "P1DT0.5S", "PT1M1.5S", "1.5S", "9223372036854775807", "9223372036854775808", "-9223372036854775808", "4294967296", "255", "256", "-129", "00ff", "d3fb3e7e-5c4f-4d4a-8d9e-000000000000", "{d3fb3e7e-5c4f-4d4a-8d9e-000000000000}", "a", "\u00e9" };
        foreach (var inp in convInputs) {
            var ii = inp;
            Func<string, Func<string, object>, string> go = (n, f) => { try { var v = f(ii); return n + "=" + v; } catch (Exception e) { return n + "!" + e.GetType().Name + ":" + e.Message; } };
            Case("xmlconvert." + ii, () => string.Join(" ; ", new[] {
                go("bool", s => XmlConvert.ToBoolean(s)), go("byte", s => XmlConvert.ToByte(s)), go("sbyte", s => XmlConvert.ToSByte(s)), go("int16", s => XmlConvert.ToInt16(s)), go("uint16", s => XmlConvert.ToUInt16(s)),
                go("int32", s => XmlConvert.ToInt32(s)), go("uint32", s => XmlConvert.ToUInt32(s)), go("int64", s => XmlConvert.ToInt64(s)), go("uint64", s => XmlConvert.ToUInt64(s)),
                go("single", s => XmlConvert.ToSingle(s)), go("double", s => XmlConvert.ToDouble(s)), go("decimal", s => XmlConvert.ToDecimal(s)), go("char", s => XmlConvert.ToChar(s)),
                go("timespan", s => XmlConvert.ToTimeSpan(s)), go("guid", s => XmlConvert.ToGuid(s)),
                go("dt.rt", s => XmlConvert.ToDateTime(s, XmlDateTimeSerializationMode.RoundtripKind).ToString("o", CultureInfo.InvariantCulture)),
                go("dt.utc", s => XmlConvert.ToDateTime(s, XmlDateTimeSerializationMode.Utc).ToString("o", CultureInfo.InvariantCulture)),
                go("dt.unspec", s => XmlConvert.ToDateTime(s, XmlDateTimeSerializationMode.Unspecified).ToString("o", CultureInfo.InvariantCulture)),
                go("dto", s => XmlConvert.ToDateTimeOffset(s).ToString("o", CultureInfo.InvariantCulture)),
                go("dtfmt", s => XmlConvert.ToDateTime(s, "yyyy-MM-dd").ToString("o", CultureInfo.InvariantCulture)),
            }));
        }
        Case("xmlconvert.tostring", () => string.Join(";", new[] { XmlConvert.ToString(1.0), XmlConvert.ToString(1e20), XmlConvert.ToString(1e-7), XmlConvert.ToString(double.NaN), XmlConvert.ToString(double.PositiveInfinity), XmlConvert.ToString(double.NegativeInfinity), XmlConvert.ToString(1.1f), XmlConvert.ToString(float.MaxValue), XmlConvert.ToString(0.1 + 0.2), XmlConvert.ToString(decimal.MaxValue), XmlConvert.ToString(-0.0), XmlConvert.ToString(true), XmlConvert.ToString((byte)255), XmlConvert.ToString(TimeSpan.FromSeconds(90.5)), XmlConvert.ToString(TimeSpan.Zero), XmlConvert.ToString(TimeSpan.FromDays(-3)), XmlConvert.ToString(TimeSpan.MaxValue), XmlConvert.ToString(Guid.Empty), XmlConvert.ToString('x'), XmlConvert.ToString(new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc), XmlDateTimeSerializationMode.RoundtripKind), XmlConvert.ToString(new DateTime(2020, 1, 2, 3, 4, 5, 6, DateTimeKind.Local), XmlDateTimeSerializationMode.Unspecified), XmlConvert.ToString(new DateTime(2020, 1, 2, 3, 4, 5, 6, DateTimeKind.Unspecified), XmlDateTimeSerializationMode.Utc), XmlConvert.ToString(new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.FromHours(-5))), XmlConvert.ToString(DateTime.MaxValue, XmlDateTimeSerializationMode.Unspecified), XmlConvert.ToString(DateTime.MinValue, XmlDateTimeSerializationMode.Utc) }));
        Case("parse.null.paramname", () => string.Join(";", new Func<object>[] { () => byte.Parse(null), () => sbyte.Parse(null), () => short.Parse(null), () => ushort.Parse(null), () => int.Parse(null), () => uint.Parse(null), () => long.Parse(null), () => ulong.Parse(null), () => int.Parse(null, CultureInfo.InvariantCulture), () => long.Parse(null, NumberStyles.Integer), () => decimal.Parse(null), () => double.Parse(null), () => float.Parse(null) }.Select(f => { try { return "ok"; } catch (Exception) { return "x"; } }).ToArray()) + "|" + string.Join(";", new Func<object>[] { () => byte.Parse(null), () => sbyte.Parse(null), () => short.Parse(null), () => ushort.Parse(null), () => int.Parse(null), () => uint.Parse(null), () => long.Parse(null), () => ulong.Parse(null), () => int.Parse(null, CultureInfo.InvariantCulture), () => long.Parse(null, NumberStyles.Integer), () => decimal.Parse(null), () => double.Parse(null), () => float.Parse(null) }.Select(f => { try { f(); return "ok"; } catch (ArgumentNullException e) { return e.ParamName; } }).ToArray()));
        Case("xmlconvert.tostring.badmode", () => XmlConvert.ToString(DateTime.Now, (XmlDateTimeSerializationMode)9));
        Case("xmlconvert.tostring.dt.fmt", () => XmlConvert.ToString(new DateTime(2020, 1, 2), "yyyy/MM/dd"));
        string[] names = { "", "a", "a b", "1a", "a:b", ":a", "a:", "a.b", "-a", "\u00e9", "a\u0000b", "_x0020_", "x_x0041_", "a_x00_", "_x005F_x0041_", "_xFFFF_", "_x10000_", "\ud800", "a\ud800\udc00" };
        foreach (var nm in names) {
            var n = nm;
            Case("xmlconvert.names." + n.Replace("\u0000", "\\0"), () => {
                Func<string, Func<string, object>, string> go = (t, f) => { try { return t + "=" + f(n); } catch (Exception e) { return t + "!" + e.GetType().Name + ":" + e.Message; } };
                return string.Join(" ; ", new[] { go("enc", s => XmlConvert.EncodeName(s)), go("encl", s => XmlConvert.EncodeLocalName(s)), go("encn", s => XmlConvert.EncodeNmToken(s)), go("dec", s => XmlConvert.DecodeName(s)), go("verifyName", s => XmlConvert.VerifyName(s)), go("verifyNCName", s => XmlConvert.VerifyNCName(s)), go("verifyNMTOKEN", s => XmlConvert.VerifyNMTOKEN(s)), go("verifyToken", s => XmlConvert.VerifyTOKEN(s)), go("verifyPublicId", s => XmlConvert.VerifyPublicId(s)), go("verifyWhitespace", s => XmlConvert.VerifyWhitespace(s)), go("verifyXmlChars", s => XmlConvert.VerifyXmlChars(s)), go("verifyNCName", s => XmlConvert.VerifyNCName(s)) });
            });
        }
        Case("xmlconvert.null", () => string.Join(";", new Func<object>[] { () => XmlConvert.EncodeName(null), () => XmlConvert.DecodeName(null), () => XmlConvert.VerifyName(null), () => XmlConvert.ToInt32(null), () => XmlConvert.ToBoolean(null), () => XmlConvert.ToDouble(null), () => XmlConvert.ToTimeSpan(null), () => XmlConvert.ToDateTime(null, XmlDateTimeSerializationMode.Utc), () => XmlConvert.ToGuid(null), () => XmlConvert.ToChar(null), () => XmlConvert.VerifyXmlChars(null) }.Select(f => { try { return "ok:" + f(); } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } }).ToArray()));
        Case("xmlconvert.isxmlchar", () => string.Join(",", new[] { 0, 9, 10, 13, 32, 0xD7FF, 0xD800, 0xFFFD, 0xFFFE }.Select(c => XmlConvert.IsXmlChar((char)c) + ":" + XmlConvert.IsPublicIdChar((char)c) + ":" + XmlConvert.IsWhitespaceChar((char)c) + ":" + XmlConvert.IsStartNCNameChar((char)c) + ":" + XmlConvert.IsNCNameChar((char)c)).ToArray()));
        Case("xmlconvert.surrogate", () => XmlConvert.IsXmlSurrogatePair('\udc00', '\ud800') + "," + XmlConvert.IsXmlSurrogatePair('\ud800', '\udc00') + "," + XmlConvert.VerifyXmlChars("a\ud800") );
        Case("xmlconvert.verifyxmlchars", () => XmlConvert.VerifyXmlChars("a\u0001b"));
        Case("xmlconvert.verifyxmlchars.ok", () => XmlConvert.VerifyXmlChars("a\tb\r\n"));
        Case("xmlconvert.verifyname.bad", () => XmlConvert.VerifyName("a b"));
        Case("xmlconvert.verifyncname.bad", () => XmlConvert.VerifyNCName("a:b"));
        Case("xmlconvert.verifynmtoken.bad", () => XmlConvert.VerifyNMTOKEN(""));
        Case("xmlconvert.verifytoken.bad", () => XmlConvert.VerifyTOKEN(" a"));
        Case("xmlconvert.verifypublicid.bad", () => XmlConvert.VerifyPublicId("a\u00e9"));
        Case("xmlconvert.verifywhitespace.bad", () => XmlConvert.VerifyWhitespace("a"));
        Case("xmlconvert.verifyxmlchars.null", () => XmlConvert.VerifyXmlChars(null));
        Case("xmlconvert.verifylinestart", () => XmlConvert.VerifyNMTOKEN("-a.b_c"));
    }
}
