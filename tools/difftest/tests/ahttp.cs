using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// System.Net.Http: header value parsing/formatting, HttpHeaders collections, content classes, message handlers (no network, in-process handlers only).
class P {
    static void Case(string id, Func<object> body) {
        string r = null;
        Action run = () => { try { var o = body(); r = o == null ? "null" : Convert.ToString(o, CultureInfo.InvariantCulture); } catch (Exception e) { var a = e as AggregateException; if (a != null && a.InnerExceptions.Count == 1) e = a.InnerException; r = "THROW " + e.GetType().FullName + " | " + e.Message + (e.InnerException != null ? " || " + e.InnerException.GetType().Name + ": " + e.InnerException.Message : ""); } };
        var t = new Thread(() => run(), 4 << 20); t.IsBackground = true; t.Start();
        if (!t.Join(30000)) r = "HANG";
        Console.WriteLine(id + "\t" + r.Replace("\r", "\\r").Replace("\n", "\\n"));
    }

    static void Case(string id, Action body) { Case(id, () => { body(); return "ok"; }); }

    static string Try<T>(string s, Func<string, T> parse, Func<T, string> show) {
        var sb = new StringBuilder();
        try { var v = parse(s); sb.Append("P:" + show(v)); } catch (Exception e) { sb.Append("P!" + e.GetType().Name + ":" + e.Message); }
        return sb.ToString();
    }

    class Echo : HttpMessageHandler {
        public Func<HttpRequestMessage, HttpResponseMessage> Fn;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) {
            if (ct.IsCancellationRequested) { var t = new TaskCompletionSource<HttpResponseMessage>(); t.SetCanceled(); return t.Task; }
            return Task.FromResult(Fn(r));
        }
    }
    class Tag : DelegatingHandler {
        string n; public Tag(string n, HttpMessageHandler inner) : base(inner) { this.n = n; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) { r.Headers.Add("X-Tag", n); return base.SendAsync(r, ct); }
    }
    class Proc : MessageProcessingHandler {
        public Proc(HttpMessageHandler inner) : base(inner) { }
        protected override HttpRequestMessage ProcessRequest(HttpRequestMessage r, CancellationToken ct) { r.Headers.Add("X-Req", "1"); return r; }
        protected override HttpResponseMessage ProcessResponse(HttpResponseMessage r, CancellationToken ct) { r.Headers.Add("X-Resp", "1"); return r; }
    }

    static string Hdrs(HttpHeaders h) { return string.Join("|", h.Select(kv => kv.Key + "=" + string.Join(",", kv.Value.ToArray())).ToArray()); }

    static void Main() {
        // value parsers: Parse/TryParse over many inputs
        string[] mt = { "text/html", "text/html; charset=utf-8", "TEXT/HTML;CHARSET=UTF-8", "text/html;q=0.5", "text/html; charset=\"utf-8\"", "text/*", "*/*", "a/b/c", "text", "text/", "/html", "text/html;", "text/html; a", "text/html; a=", "text/html; a=b; c=d", "text/html;a=b;a=c", "text / html", " text/html ", "text/ht ml", "", " ", "application/json; charset=utf-8; boundary=x", "multipart/form-data; boundary=\"a b\"", "text/html; q=1.000", "text/html; q=1.5", "text/html; q=abc", "t/h; x=\"unterminated", "t/h;x=\"a\\\"b\"", "text/plain,text/html", "text/html; charset=utf-8, text/plain" };
        foreach (var s0 in mt) {
            var s = s0;
            Case("mt.parse." + s, () => Try(s, MediaTypeHeaderValue.Parse, v => v.MediaType + "|" + v.CharSet + "|" + string.Join(";", v.Parameters.Select(p => p.Name + "=" + p.Value).ToArray()) + "|" + v.ToString()));
            Case("mt.tryparse." + s, () => { MediaTypeHeaderValue v; var ok = MediaTypeHeaderValue.TryParse(s, out v); return ok + "|" + (v == null ? "null" : v.ToString()); });
            Case("mtq.parse." + s, () => Try(s, MediaTypeWithQualityHeaderValue.Parse, v => v.MediaType + "|" + v.Quality + "|" + v.ToString()));
            Case("mt.hdr.add." + s, () => { var h = new HttpRequestMessage().Headers; try { h.Accept.ParseAdd(s); return "ok:" + h.Accept.Count + ":" + h.Accept.ToString(); } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
            Case("mt.content.add." + s, () => { var c = new StringContent("x"); try { c.Headers.Add("Content-Type", s); return "ok:" + c.Headers.ContentType + ":" + c.Headers.ContentType?.CharSet; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
            Case("mt.content.tryadd." + s, () => { var c = new StringContent("x"); return c.Headers.TryAddWithoutValidation("Content-Type", s) + ":" + c.Headers.Contains("Content-Type") + ":" + string.Join("|", c.Headers.GetValues("Content-Type").ToArray()); });
        }
        Case("mt.ctor.bad", () => new MediaTypeHeaderValue("text"));
        Case("mt.ctor.null", () => new MediaTypeHeaderValue(null));
        Case("mt.ctor.empty", () => new MediaTypeHeaderValue(""));
        Case("mt.ctor.ws", () => new MediaTypeHeaderValue(" a/b").ToString());
        Case("mt.charset.set", () => { var m = new MediaTypeHeaderValue("a/b"); m.CharSet = "utf-8"; var s = m.ToString(); m.CharSet = null; return s + "|" + m + "|" + m.Parameters.Count; });
        Case("mt.charset.bad", () => { var m = new MediaTypeHeaderValue("a/b"); m.CharSet = "a b"; return m.ToString(); });
        Case("mt.quality.set", () => { var m = new MediaTypeWithQualityHeaderValue("a/b"); m.Quality = 0.5; return m + "|" + m.Quality; });
        Case("mt.quality.range", () => { var m = new MediaTypeWithQualityHeaderValue("a/b"); m.Quality = 1.5; return m.Quality; });
        Case("mt.quality.neg", () => { var m = new MediaTypeWithQualityHeaderValue("a/b", -1); return m.Quality; });
        Case("mt.quality.digits", () => { var m = new MediaTypeWithQualityHeaderValue("a/b", 0.123456); return m.ToString(); });
        Case("mt.equals", () => new MediaTypeHeaderValue("a/b") { CharSet = "x" }.Equals(new MediaTypeHeaderValue("A/B") { CharSet = "X" }) + "," + new MediaTypeHeaderValue("a/b").GetHashCode().Equals(new MediaTypeHeaderValue("A/B").GetHashCode()));
        Case("mt.clone", () => ((ICloneable)new MediaTypeHeaderValue("a/b") { CharSet = "x" }).Clone().ToString());
        Case("mt.parameters.add.dup", () => { var m = new MediaTypeHeaderValue("a/b"); m.Parameters.Add(new NameValueHeaderValue("x", "1")); m.Parameters.Add(new NameValueHeaderValue("X", "2")); return m.ToString() + "|" + m.Parameters.Count; });

        string[] nv = { "a", "a=b", "a=\"b\"", "a=\"b c\"", "a = b", "a=", "=b", "a=b=c", "a;b", "a=b,c=d", "\"a\"=b", "a=\"b", "", " ", "a b", "a=b c", "a=\u00e9", "a=\"\u00e9\"", "a=\"\"", "a=\"b\\\"c\"", "a=1.5", "a=-1", "a=x;y", "a=b ; c=d" };
        foreach (var s0 in nv) {
            var s = s0;
            Case("nv.parse." + s, () => Try(s, NameValueHeaderValue.Parse, v => v.Name + "|" + v.Value + "|" + v.ToString()));
            Case("nvp.parse." + s, () => Try(s, NameValueWithParametersHeaderValue.Parse, v => v.Name + "|" + v.Value + "|" + v.Parameters.Count + "|" + v.ToString()));
            Case("nv.ctor." + s, () => { var v = new NameValueHeaderValue(s, "v"); return v.ToString(); });
            Case("nv.value." + s, () => { var v = new NameValueHeaderValue("n"); v.Value = s; return v.ToString() + "|" + v.Value; });
        }
        Case("nv.ctor.null", () => new NameValueHeaderValue(null));
        Case("nv.ctor.empty", () => new NameValueHeaderValue(""));
        Case("nv.equals", () => new NameValueHeaderValue("a", "b").Equals(new NameValueHeaderValue("A", "B")) + "," + new NameValueHeaderValue("a", "\"b\"").Equals(new NameValueHeaderValue("a", "b")) + "," + new NameValueHeaderValue("a").Equals(new NameValueHeaderValue("a", "")) );
        Case("nv.parse.list", () => { var l = new List<NameValueHeaderValue>(); var h = new HttpRequestMessage().Headers; h.Add("Expect", "100-continue"); return Hdrs(h) + "|" + h.ExpectContinue; });

        string[] auth = { "Basic abc", "Basic", "Bearer a.b.c", "Digest a=\"b\", c=d", "basic  abc", "Basic a=b", "Negotiate", "Basic abc, Bearer d", " Basic abc ", "", "Basic\tabc", "Basic a b", "Scheme p1=v1,p2=v2", "Scheme p1=\"v 1\"" };
        foreach (var s0 in auth) {
            var s = s0;
            Case("auth.parse." + s, () => Try(s, AuthenticationHeaderValue.Parse, v => v.Scheme + "|" + v.Parameter + "|" + v.ToString()));
            Case("auth.hdr." + s, () => { var h = new HttpRequestMessage().Headers; try { h.Authorization = AuthenticationHeaderValue.Parse(s); } catch (Exception) { } try { h.Add("Authorization", s); return "ok:" + h.Authorization; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
            Case("auth.hdr.tryadd." + s, () => { var h = new HttpRequestMessage().Headers; return h.TryAddWithoutValidation("Authorization", s) + ":" + Hdrs(h); });
            Case("auth.resp." + s, () => { var h = new HttpResponseMessage().Headers; try { h.Add("WWW-Authenticate", s); return "ok:" + h.WwwAuthenticate.Count + ":" + h.WwwAuthenticate.ToString(); } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
        }
        Case("auth.ctor.bad", () => new AuthenticationHeaderValue("a b", "p"));
        Case("auth.ctor.null", () => new AuthenticationHeaderValue(null));
        Case("auth.ctor.nullparam", () => new AuthenticationHeaderValue("s", null).ToString());

        string[] cc = { "no-cache", "no-cache=\"a,b\"", "max-age=5", "max-age=-1", "max-age=x", "max-age=5, no-store", "private, max-age=60, must-revalidate", "public", "s-maxage=3", "max-stale", "max-stale=10", "min-fresh=2", "no-transform", "only-if-cached", "proxy-revalidate", "foo", "foo=bar", "NO-CACHE", "max-age=99999999999", "max-age=\"5\"", "", ",", "no-cache,,no-store", "private=\"x\"", "extension=\"a b\"" };
        foreach (var s0 in cc) {
            var s = s0;
            Case("cc.parse." + s, () => Try(s, CacheControlHeaderValue.Parse, v => v.ToString() + "|" + v.NoCache + "," + v.NoStore + "," + v.MaxAge + "," + v.SharedMaxAge + "," + v.MaxStale + "," + v.MaxStaleLimit + "," + v.MinFresh + "," + v.NoTransform + "," + v.OnlyIfCached + "," + v.Private + "," + v.Public + "," + v.MustRevalidate + "," + v.ProxyRevalidate + "|" + string.Join(",", v.NoCacheHeaders.ToArray()) + "|" + string.Join(",", v.PrivateHeaders.ToArray()) + "|" + v.Extensions.Count));
            Case("cc.hdr." + s, () => { var h = new HttpRequestMessage().Headers; try { h.Add("Cache-Control", s); return "ok:" + h.CacheControl; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
        }
        Case("cc.build", () => new CacheControlHeaderValue { NoCache = true, MaxAge = TimeSpan.FromSeconds(90.5), Private = true, MustRevalidate = true, SharedMaxAge = TimeSpan.Zero, MaxStale = true, MaxStaleLimit = TimeSpan.FromHours(1), NoStore = true }.ToString());
        Case("cc.build.ext", () => { var c = new CacheControlHeaderValue(); c.Extensions.Add(new NameValueHeaderValue("x", "y z")); c.NoCacheHeaders.Add("h1"); c.NoCacheHeaders.Add("h2"); c.PrivateHeaders.Add("p"); return c.ToString(); });
        Case("cc.nocacheheaders.bad", () => { var c = new CacheControlHeaderValue(); c.NoCacheHeaders.Add("a b"); return c.ToString(); });
        Case("cc.nocacheheaders.empty", () => { var c = new CacheControlHeaderValue(); c.NoCacheHeaders.Add(""); return c.ToString(); });
        Case("cc.nocacheheaders.null", () => { var c = new CacheControlHeaderValue(); c.NoCacheHeaders.Add(null); return c.ToString(); });
        Case("cc.equals", () => new CacheControlHeaderValue { NoCache = true, MaxAge = TimeSpan.FromSeconds(1) }.Equals(new CacheControlHeaderValue { MaxAge = TimeSpan.FromSeconds(1), NoCache = true }).ToString());
        Case("cc.maxage.neg", () => new CacheControlHeaderValue { MaxAge = TimeSpan.FromSeconds(-1) }.ToString());
        Case("cc.empty", () => new CacheControlHeaderValue().ToString() + "|");

        string[] etag = { "\"a\"", "W/\"a\"", "w/\"a\"", "a", "\"a", "a\"", "\"\"", "*", "\"a b\"", "\"a\\\"b\"", "W/a", "", " \"a\" ", "\"a\",\"b\"", "W/ \"a\"", "\"\u00e9\"" };
        foreach (var s0 in etag) {
            var s = s0;
            Case("etag.parse." + s, () => Try(s, EntityTagHeaderValue.Parse, v => v.Tag + "|" + v.IsWeak + "|" + v.ToString()));
            Case("etag.hdr." + s, () => { var h = new HttpResponseMessage().Headers; try { h.Add("ETag", s); return "ok:" + h.ETag; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
            Case("etag.ifmatch." + s, () => { var h = new HttpRequestMessage().Headers; try { h.Add("If-Match", s); return "ok:" + h.IfMatch.Count + ":" + h.IfMatch; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
            Case("etag.rangecond." + s, () => Try(s, RangeConditionHeaderValue.Parse, v => v.ToString() + "|" + v.Date + "|" + v.EntityTag));
        }
        Case("etag.ctor", () => new EntityTagHeaderValue("a").ToString());
        Case("etag.ctor.quoted", () => new EntityTagHeaderValue("\"a\"", true).ToString());
        Case("etag.ctor.null", () => new EntityTagHeaderValue(null));
        Case("etag.any", () => EntityTagHeaderValue.Any.ToString() + "|" + EntityTagHeaderValue.Any.Tag + "|" + EntityTagHeaderValue.Any.IsWeak);
        Case("etag.equals", () => new EntityTagHeaderValue("\"a\"").Equals(new EntityTagHeaderValue("\"A\"")) + "," + new EntityTagHeaderValue("\"a\"", true).Equals(new EntityTagHeaderValue("\"a\"")));

        string[] rng = { "bytes=0-99", "bytes=0-", "bytes=-5", "bytes=0-1,5-6", "bytes=1-0", "BYTES=1-2", "items=1-2", "bytes=", "bytes", "0-99", "bytes=a-b", "bytes=0-99999999999999999999", "bytes = 0 - 5", "bytes=0-5;x", "bytes=-", "bytes=5-5", "bytes=9223372036854775807-", "" };
        foreach (var s0 in rng) {
            var s = s0;
            Case("range.parse." + s, () => Try(s, RangeHeaderValue.Parse, v => v.Unit + "|" + string.Join(",", v.Ranges.Select(r => r.From + "-" + r.To).ToArray()) + "|" + v.ToString()));
            Case("range.hdr." + s, () => { var h = new HttpRequestMessage().Headers; try { h.Add("Range", s); return "ok:" + h.Range; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
        }
        Case("range.item", () => new RangeItemHeaderValue(1, 5).ToString() + "|" + new RangeItemHeaderValue(null, 5) + "|" + new RangeItemHeaderValue(5, null));
        Case("range.item.bad", () => new RangeItemHeaderValue(null, null));
        Case("range.item.neg", () => new RangeItemHeaderValue(-1, 5));
        Case("range.item.order", () => new RangeItemHeaderValue(5, 1));
        Case("range.unit.null", () => new RangeHeaderValue(1, 2) { Unit = null });
        Case("range.unit.bad", () => new RangeHeaderValue(1, 2) { Unit = "a b" });
        Case("range.empty.ranges", () => new RangeHeaderValue().ToString() + "|");
        string[] cr = { "bytes 0-99/100", "bytes 0-99/*", "bytes */100", "bytes */*", "bytes 0-99", "bytes0-99/100", "items 0-1/2", "bytes 99-0/100", "bytes 0-100/100", "bytes a-b/c", "bytes 0-1/", "", "bytes 0 - 1 / 2", "bytes 0-99/18446744073709551616", "bytes 5-/10" };
        foreach (var s0 in cr) {
            var s = s0;
            Case("cr.parse." + s, () => Try(s, ContentRangeHeaderValue.Parse, v => v.Unit + "|" + v.From + "|" + v.To + "|" + v.Length + "|" + v.HasRange + "|" + v.HasLength + "|" + v.ToString()));
            Case("cr.content." + s, () => { var c = new ByteArrayContent(new byte[0]); try { c.Headers.Add("Content-Range", s); return "ok:" + c.Headers.ContentRange; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
        }
        Case("cr.ctor", () => new ContentRangeHeaderValue(1, 5, 10) + "|" + new ContentRangeHeaderValue(10) + "|" + new ContentRangeHeaderValue(1, 5));
        Case("cr.ctor.bad", () => new ContentRangeHeaderValue(5, 1, 10));
        Case("cr.ctor.bad2", () => new ContentRangeHeaderValue(1, 10, 5));
        Case("cr.ctor.neg", () => new ContentRangeHeaderValue(-1));
        Case("cr.unit.null", () => new ContentRangeHeaderValue(1) { Unit = null });

        string[] cd = { "attachment", "attachment; filename=a.txt", "attachment; filename=\"a b.txt\"", "form-data; name=\"f\"; filename=\"x.png\"", "attachment; filename*=UTF-8''%e2%82%ac.txt", "attachment; filename=\"=?utf-8?B?4oKsLnR4dA==?=\"", "inline", "attachment; size=5", "attachment; size=x", "attachment; creation-date=\"Tue, 15 Nov 1994 12:45:26 GMT\"", "attachment; modification-date=\"bad\"", "attachment;", "attachment; filename=a b", "", "; filename=x", "attachment; filename=\u00e9.txt", "attachment; filename=\"\u00e9.txt\"", "attachment; read-date=\"Tue, 15 Nov 1994 12:45:26 GMT\"", "form-data; name=f", "form-data; name=\"a\\\"b\"", "attachment; filename=\"a\\\\b.txt\"" };
        foreach (var s0 in cd) {
            var s = s0;
            Case("cd.parse." + s, () => Try(s, ContentDispositionHeaderValue.Parse, v => v.DispositionType + "|" + v.Name + "|" + v.FileName + "|" + v.FileNameStar + "|" + v.Size + "|" + v.CreationDate + "|" + v.ModificationDate + "|" + v.ReadDate + "|" + v.Parameters.Count + "|" + v.ToString()));
            Case("cd.content." + s, () => { var c = new ByteArrayContent(new byte[0]); try { c.Headers.Add("Content-Disposition", s); return "ok:" + c.Headers.ContentDisposition; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
        }
        Case("cd.build", () => { var d = new ContentDispositionHeaderValue("attachment") { FileName = "a b.txt", Name = "n", Size = 10, CreationDate = new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.Zero), ModificationDate = new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.FromHours(2)), ReadDate = DateTimeOffset.MinValue }; return d.ToString(); });
        Case("cd.filename.unicode", () => new ContentDispositionHeaderValue("attachment") { FileName = "\u20ac.txt" }.ToString());
        Case("cd.filename.star", () => new ContentDispositionHeaderValue("attachment") { FileNameStar = "\u20ac b.txt" }.ToString());
        Case("cd.filename.quote", () => new ContentDispositionHeaderValue("attachment") { FileName = "a\"b" }.ToString());
        Case("cd.filename.null", () => { var d = new ContentDispositionHeaderValue("attachment") { FileName = "a" }; d.FileName = null; return d.ToString() + "|" + d.Parameters.Count; });
        Case("cd.size.neg", () => new ContentDispositionHeaderValue("attachment") { Size = -1 });
        Case("cd.ctor.bad", () => new ContentDispositionHeaderValue("a b"));
        Case("cd.ctor.null", () => new ContentDispositionHeaderValue(null));
        Case("cd.size.null", () => { var d = new ContentDispositionHeaderValue("attachment") { Size = 5 }; d.Size = null; return d.ToString(); });

        string[] prod = { "Mozilla/5.0", "Mozilla/5.0 (X11; Linux) Gecko/20100101 Firefox/1.0", "a", "a/", "/b", "a/b c/d", "(comment)", "a/b (c) d/e", "a/b (nested (comment)) c", "a/b (unterminated", "a/b ) c", "a b", "", "a/b,c/d", "a/b\tc/d", "a/1.0 (\\)x)", "\u00e9/1", "a/b;c" };
        foreach (var s0 in prod) {
            var s = s0;
            Case("pi.parse." + s, () => Try(s, ProductInfoHeaderValue.Parse, v => (v.Product == null ? "-" : v.Product.Name + "/" + v.Product.Version) + "|" + v.Comment + "|" + v.ToString()));
            Case("ua.hdr." + s, () => { var h = new HttpRequestMessage().Headers; try { h.Add("User-Agent", s); return "ok:" + h.UserAgent.Count + ":" + h.UserAgent; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
            Case("ua.parseadd." + s, () => { var h = new HttpRequestMessage().Headers; try { h.UserAgent.ParseAdd(s); return "ok:" + h.UserAgent.Count + ":" + string.Join("|", h.UserAgent.Select(x => x.ToString()).ToArray()); } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
            Case("ua.tryparseadd." + s, () => { var h = new HttpRequestMessage().Headers; var ok = h.UserAgent.TryParseAdd(s); return ok + ":" + h.UserAgent.Count; });
            Case("server.hdr." + s, () => { var h = new HttpResponseMessage().Headers; try { h.Add("Server", s); return "ok:" + h.Server; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
        }
        Case("prod.ctor", () => new ProductHeaderValue("a", "1.0") + "|" + new ProductHeaderValue("a") + "|" + new ProductInfoHeaderValue("a", "b") + "|" + new ProductInfoHeaderValue("(c)"));
        Case("prod.ctor.bad", () => new ProductHeaderValue("a b"));
        Case("prod.ctor.badversion", () => new ProductHeaderValue("a", "b c"));
        Case("prod.ctor.null", () => new ProductHeaderValue(null));
        Case("pi.ctor.badcomment", () => new ProductInfoHeaderValue("a(b"));
        Case("pi.ctor.comment.nested", () => new ProductInfoHeaderValue("(a (b) c)").ToString());
        Case("pi.ctor.comment.null", () => new ProductInfoHeaderValue((string)null));

        string[] sq = { "gzip", "gzip;q=0.5", "gzip, deflate", "*", "gzip;q=1.5", "gzip;q=", "gzip;q=0.1234", "gzip;x=1", "", "gzip,", ",gzip", "gz ip", "gzip;q=abc", "GZIP;Q=0.5", "identity;q=0", "gzip; q=1.0", "gzip;q=-1" };
        foreach (var s0 in sq) {
            var s = s0;
            Case("sq.parse." + s, () => Try(s, StringWithQualityHeaderValue.Parse, v => v.Value + "|" + v.Quality + "|" + v.ToString()));
            Case("ae.hdr." + s, () => { var h = new HttpRequestMessage().Headers; try { h.Add("Accept-Encoding", s); return "ok:" + h.AcceptEncoding.Count + ":" + h.AcceptEncoding; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
            Case("al.hdr." + s, () => { var h = new HttpRequestMessage().Headers; try { h.Add("Accept-Language", s); return "ok:" + h.AcceptLanguage.Count + ":" + h.AcceptLanguage; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
            Case("te.hdr." + s, () => { var h = new HttpRequestMessage().Headers; try { h.Add("TE", s); return "ok:" + h.TE.Count + ":" + h.TE; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
            Case("tc.parse." + s, () => Try(s, TransferCodingHeaderValue.Parse, v => v.Value + "|" + v.Parameters.Count + "|" + v.ToString()));
            Case("tcq.parse." + s, () => Try(s, TransferCodingWithQualityHeaderValue.Parse, v => v.Value + "|" + v.Quality + "|" + v.ToString()));
            Case("te2.hdr." + s, () => { var h = new HttpResponseMessage().Headers; try { h.Add("Transfer-Encoding", s); return "ok:" + h.TransferEncoding.Count + ":" + h.TransferEncoding + ":" + h.TransferEncodingChunked; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
        }
        Case("sq.ctor", () => new StringWithQualityHeaderValue("a", 0.5) + "|" + new StringWithQualityHeaderValue("a"));
        Case("sq.ctor.bad", () => new StringWithQualityHeaderValue("a b"));
        Case("sq.ctor.range", () => new StringWithQualityHeaderValue("a", 2));
        Case("sq.ctor.null", () => new StringWithQualityHeaderValue(null));
        Case("tc.ctor.bad", () => new TransferCodingHeaderValue("a b"));
        Case("tc.chunked", () => TransferCodingHeaderValue.Parse("chunked").Value + "|" + new HttpRequestMessage().Headers.TransferEncodingChunked);
        Case("tc.chunked.set", () => { var h = new HttpRequestMessage().Headers; h.TransferEncodingChunked = true; var s = Hdrs(h) + "|" + h.TransferEncoding.Count; h.TransferEncodingChunked = false; return s + "|" + Hdrs(h) + "|" + h.TransferEncodingChunked; });
        Case("tc.chunked.dup", () => { var h = new HttpRequestMessage().Headers; h.TransferEncoding.Add(new TransferCodingHeaderValue("chunked")); h.TransferEncoding.Add(new TransferCodingHeaderValue("chunked")); return h.TransferEncoding.Count; });

        string[] via = { "1.1 host", "1.1 host:80", "HTTP/1.1 host", "1.1 host (comment)", "1.0 a, 1.1 b", "1.1", "host", "", "1.1 host (", "HTTP/2.0 pseud", "1.1 a b", "1.1 [::1]", "1.1 host:abc" };
        foreach (var s0 in via) {
            var s = s0;
            Case("via.parse." + s, () => Try(s, ViaHeaderValue.Parse, v => v.ProtocolName + "|" + v.ProtocolVersion + "|" + v.ReceivedBy + "|" + v.Comment + "|" + v.ToString()));
            Case("via.hdr." + s, () => { var h = new HttpRequestMessage().Headers; try { h.Add("Via", s); return "ok:" + h.Via.Count + ":" + h.Via; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
        }
        string[] warn = { "199 host \"text\"", "199 host \"text\" \"Tue, 15 Nov 1994 12:45:26 GMT\"", "1 host \"a\"", "1000 host \"a\"", "199 host", "199 \"a\"", "abc host \"a\"", "199 host:80 \"a\"", "", "099 host \"a\"", "199 host \"a\" bad" };
        foreach (var s0 in warn) {
            var s = s0;
            Case("warn.parse." + s, () => Try(s, WarningHeaderValue.Parse, v => v.Code + "|" + v.Agent + "|" + v.Text + "|" + v.Date + "|" + v.ToString()));
            Case("warn.hdr." + s, () => { var h = new HttpResponseMessage().Headers; try { h.Add("Warning", s); return "ok:" + h.Warning.Count + ":" + h.Warning; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
        }
        Case("warn.ctor", () => new WarningHeaderValue(199, "h", "\"t\"") + "|" + new WarningHeaderValue(199, "h", "\"t\"", new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.Zero)));
        Case("warn.ctor.code", () => new WarningHeaderValue(1000, "h", "\"t\""));
        Case("warn.ctor.agent", () => new WarningHeaderValue(1, "h h", "\"t\""));
        Case("warn.ctor.text", () => new WarningHeaderValue(1, "h", "t"));

        string[] retry = { "120", "Tue, 15 Nov 1994 12:45:26 GMT", "-1", "abc", "", "1.5", "99999999999", "Tue, 15 Nov 1994 12:45:26 +0000", "15 Nov 1994 12:45:26 GMT", "Tuesday, 15-Nov-94 12:45:26 GMT", "Tue Nov 15 12:45:26 1994" };
        foreach (var s0 in retry) {
            var s = s0;
            Case("retry.parse." + s, () => Try(s, RetryConditionHeaderValue.Parse, v => v.Delta + "|" + v.Date + "|" + v.ToString()));
            Case("retry.hdr." + s, () => { var h = new HttpResponseMessage().Headers; try { h.Add("Retry-After", s); return "ok:" + h.RetryAfter; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
            Case("date.hdr." + s, () => { var h = new HttpRequestMessage().Headers; try { h.Add("Date", s); return "ok:" + h.Date + "|" + Hdrs(h); } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
            Case("ifmod.hdr." + s, () => { var h = new HttpRequestMessage().Headers; try { h.Add("If-Modified-Since", s); return "ok:" + h.IfModifiedSince + "|" + Hdrs(h); } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
            Case("lastmod.hdr." + s, () => { var c = new ByteArrayContent(new byte[0]); try { c.Headers.Add("Last-Modified", s); return "ok:" + c.Headers.LastModified + "|" + Hdrs(c.Headers); } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
            Case("age.hdr." + s, () => { var h = new HttpResponseMessage().Headers; try { h.Add("Age", s); return "ok:" + h.Age; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
            Case("maxfw.hdr." + s, () => { var h = new HttpRequestMessage().Headers; try { h.Add("Max-Forwards", s); return "ok:" + h.MaxForwards; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
            Case("clen.hdr." + s, () => { var c = new ByteArrayContent(new byte[0]); try { c.Headers.Add("Content-Length", s); return "ok:" + c.Headers.ContentLength + "|" + Hdrs(c.Headers); } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
        }
        Case("retry.ctor", () => new RetryConditionHeaderValue(TimeSpan.FromSeconds(5)) + "|" + new RetryConditionHeaderValue(new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.FromHours(2))));
        Case("retry.ctor.neg", () => new RetryConditionHeaderValue(TimeSpan.FromSeconds(-5)));
        Case("retry.ctor.frac", () => new RetryConditionHeaderValue(TimeSpan.FromSeconds(5.7)).ToString());

        // HttpHeaders collection semantics
        Case("hdrs.add.dup", () => { var h = new HttpRequestMessage().Headers; h.Add("X-A", "1"); h.Add("x-a", "2"); h.Add("X-A", new[] { "3", "4" }); return Hdrs(h); });
        Case("hdrs.add.null.name", () => new HttpRequestMessage().Headers.Add(null, "1"));
        Case("hdrs.add.empty.name", () => new HttpRequestMessage().Headers.Add("", "1"));
        Case("hdrs.add.bad.name", () => new HttpRequestMessage().Headers.Add("a b", "1"));
        Case("hdrs.add.bad.name2", () => new HttpRequestMessage().Headers.Add("a:b", "1"));
        Case("hdrs.add.null.value", () => { var h = new HttpRequestMessage().Headers; h.Add("X-A", (string)null); return Hdrs(h) + "|" + h.GetValues("X-A").Count(); });
        Case("hdrs.add.empty.value", () => { var h = new HttpRequestMessage().Headers; h.Add("X-A", ""); return Hdrs(h) + "|" + h.GetValues("X-A").Count(); });
        Case("hdrs.add.newline", () => { var h = new HttpRequestMessage().Headers; h.Add("X-A", "a\r\nb: c"); return Hdrs(h); });
        Case("hdrs.add.newline.ok", () => { var h = new HttpRequestMessage().Headers; h.Add("X-A", "a\r\n b"); return Hdrs(h); });
        Case("hdrs.add.lf", () => { var h = new HttpRequestMessage().Headers; h.Add("X-A", "a\nb"); return Hdrs(h); });
        Case("hdrs.add.tab", () => { var h = new HttpRequestMessage().Headers; h.Add("X-A", "a\tb"); return Hdrs(h); });
        Case("hdrs.add.nonascii", () => { var h = new HttpRequestMessage().Headers; h.Add("X-A", "\u00e9"); return Hdrs(h); });
        Case("hdrs.add.ctl", () => { var h = new HttpRequestMessage().Headers; h.Add("X-A", "a\u0001b"); return Hdrs(h); });
        Case("hdrs.tryadd.newline", () => { var h = new HttpRequestMessage().Headers; return h.TryAddWithoutValidation("X-A", "a\r\nb") + Hdrs(h); });
        Case("hdrs.tryadd.bad.name", () => new HttpRequestMessage().Headers.TryAddWithoutValidation("a b", "x"));
        Case("hdrs.tryadd.null.name", () => new HttpRequestMessage().Headers.TryAddWithoutValidation(null, "x"));
        Case("hdrs.tryadd.null.value", () => { var h = new HttpRequestMessage().Headers; return h.TryAddWithoutValidation("X-A", (string)null) + "|" + Hdrs(h); });
        Case("hdrs.tryadd.multi", () => { var h = new HttpRequestMessage().Headers; return h.TryAddWithoutValidation("X-A", new[] { "1", null, "3" }) + "|" + Hdrs(h); });
        Case("hdrs.remove", () => { var h = new HttpRequestMessage().Headers; h.Add("X-A", "1"); return h.Remove("x-a") + "," + h.Remove("x-a") + "," + h.Count(); });
        Case("hdrs.remove.null", () => new HttpRequestMessage().Headers.Remove(null));
        Case("hdrs.contains", () => { var h = new HttpRequestMessage().Headers; h.Add("X-A", "1"); return h.Contains("x-A") + "," + h.Contains("nope"); });
        Case("hdrs.contains.null", () => new HttpRequestMessage().Headers.Contains(null));
        Case("hdrs.getvalues.missing", () => new HttpRequestMessage().Headers.GetValues("nope"));
        Case("hdrs.getvalues.null", () => new HttpRequestMessage().Headers.GetValues(null));
        Case("hdrs.trygetvalues", () => { var h = new HttpRequestMessage().Headers; IEnumerable<string> v; var a = h.TryGetValues("nope", out v); h.Add("X-A", "1"); var b = h.TryGetValues("X-A", out v); return a + "," + b + "," + string.Join("|", v.ToArray()); });
        Case("hdrs.clear", () => { var h = new HttpRequestMessage().Headers; h.Add("X-A", "1"); h.Clear(); return h.Count(); });
        Case("hdrs.enum.order", () => { var h = new HttpRequestMessage().Headers; h.Add("X-B", "1"); h.Add("Accept", "a/b"); h.Add("X-A", "2"); h.Add("Host", "h"); h.Add("User-Agent", "u"); return Hdrs(h); });
        Case("hdrs.tostring", () => { var h = new HttpRequestMessage().Headers; h.Add("X-B", "1"); h.Add("Accept", "a/b"); h.Add("X-A", new[] { "2", "3" }); return h.ToString(); });
        Case("hdrs.tostring.empty", () => new HttpRequestMessage().Headers.ToString() + "|");
        Case("hdrs.content.tostring", () => { var c = new StringContent("x"); c.Headers.Add("X-A", "1"); return c.Headers.ToString(); });
        Case("hdrs.invalid.valid", () => { var h = new HttpRequestMessage().Headers; h.TryAddWithoutValidation("Accept", "bad bad"); return Hdrs(h) + "|" + h.Accept.Count + "|" + Hdrs(h); });
        Case("hdrs.invalid.access", () => { var h = new HttpRequestMessage().Headers; h.TryAddWithoutValidation("Date", "bad"); try { return h.Date; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
        Case("hdrs.invalid.getvalues", () => { var h = new HttpRequestMessage().Headers; h.TryAddWithoutValidation("Date", "bad"); return string.Join("|", h.GetValues("Date").ToArray()); });
        Case("hdrs.invalid.enum", () => { var h = new HttpRequestMessage().Headers; h.TryAddWithoutValidation("Date", "bad"); h.Add("Date", "Tue, 15 Nov 1994 12:45:26 GMT"); return Hdrs(h); });
        Case("hdrs.singlevalue.dup", () => { var h = new HttpRequestMessage().Headers; h.Add("Date", "Tue, 15 Nov 1994 12:45:26 GMT"); h.Add("Date", "Tue, 15 Nov 1994 12:45:27 GMT"); return Hdrs(h); });
        Case("hdrs.singlevalue.host", () => { var h = new HttpRequestMessage().Headers; h.Add("Host", "a"); h.Add("Host", "b"); return Hdrs(h); });
        Case("hdrs.singlevalue.from", () => { var h = new HttpRequestMessage().Headers; h.From = "a@b.c"; h.Add("From", "x@y.z"); return Hdrs(h); });
        Case("hdrs.from.bad", () => { var h = new HttpRequestMessage().Headers; h.Add("From", "no at"); return h.From; });
        Case("hdrs.from.set.bad", () => { var h = new HttpRequestMessage().Headers; h.From = "no at"; return h.From; });
        Case("hdrs.host.set", () => { var h = new HttpRequestMessage().Headers; h.Host = "a.b:80"; return h.Host + "|" + Hdrs(h); });
        Case("hdrs.host.bad", () => { var h = new HttpRequestMessage().Headers; h.Host = "a b"; return h.Host; });
        Case("hdrs.host.hdr.bad", () => { var h = new HttpRequestMessage().Headers; h.Add("Host", "a b"); return h.Host; });
        Case("hdrs.host.empty", () => { var h = new HttpRequestMessage().Headers; h.Host = ""; return Hdrs(h) + "|" + h.Host; });
        Case("hdrs.host.null", () => { var h = new HttpRequestMessage().Headers; h.Host = "a"; h.Host = null; return Hdrs(h) + "|" + h.Host; });
        Case("hdrs.referrer", () => { var h = new HttpRequestMessage().Headers; h.Referrer = new Uri("http://a/b?c"); return h.Referrer + "|" + Hdrs(h); });
        Case("hdrs.referrer.rel", () => { var h = new HttpRequestMessage().Headers; h.Add("Referer", "/rel/x"); return h.Referrer + "|" + h.Referrer.IsAbsoluteUri + "|" + Hdrs(h); });
        Case("hdrs.referrer.bad", () => { var h = new HttpRequestMessage().Headers; h.Add("Referer", "http://[bad"); return h.Referrer; });
        Case("hdrs.location", () => { var h = new HttpResponseMessage().Headers; h.Location = new Uri("/x y", UriKind.Relative); return h.Location + "|" + Hdrs(h); });
        Case("hdrs.location.add", () => { var h = new HttpResponseMessage().Headers; h.Add("Location", "http://a/b c"); return h.Location + "|" + Hdrs(h); });
        Case("hdrs.connection", () => { var h = new HttpRequestMessage().Headers; h.Add("Connection", "keep-alive, Upgrade"); return h.Connection.Count + "|" + h.ConnectionClose + "|" + h.Connection; });
        Case("hdrs.connection.close", () => { var h = new HttpRequestMessage().Headers; h.ConnectionClose = true; var s = Hdrs(h); h.ConnectionClose = false; return s + "|" + Hdrs(h) + "|" + h.ConnectionClose; });
        Case("hdrs.connection.close.hdr", () => { var h = new HttpRequestMessage().Headers; h.Add("Connection", "CLOSE"); return h.ConnectionClose + "|" + Hdrs(h); });
        Case("hdrs.connection.close.nullable", () => { var h = new HttpRequestMessage().Headers; var a = h.ConnectionClose; h.Add("Connection", "keep-alive"); var b = h.ConnectionClose; return a + "|" + b; });
        Case("hdrs.expect", () => { var h = new HttpRequestMessage().Headers; h.ExpectContinue = true; var s = Hdrs(h); h.ExpectContinue = false; return s + "|" + Hdrs(h) + "|" + h.ExpectContinue + "|" + h.Expect.Count; });
        Case("hdrs.expect.hdr", () => { var h = new HttpRequestMessage().Headers; h.Add("Expect", "100-Continue, x=y"); return h.ExpectContinue + "|" + h.Expect.Count + "|" + h.Expect; });
        Case("hdrs.upgrade", () => { var h = new HttpRequestMessage().Headers; h.Add("Upgrade", "websocket, HTTP/2.0"); return h.Upgrade.Count + "|" + h.Upgrade; });
        Case("hdrs.pragma", () => { var h = new HttpRequestMessage().Headers; h.Add("Pragma", "no-cache, x=y"); return h.Pragma.Count + "|" + h.Pragma; });
        Case("hdrs.trailer", () => { var h = new HttpRequestMessage().Headers; h.Add("Trailer", "a, b"); return h.Trailer.Count + "|" + h.Trailer; });
        Case("hdrs.trailer.bad", () => { var h = new HttpRequestMessage().Headers; h.Add("Trailer", "a b"); return h.Trailer.Count; });
        Case("hdrs.accept.charset", () => { var h = new HttpRequestMessage().Headers; h.Add("Accept-Charset", "utf-8;q=0.5, iso-8859-1"); return h.AcceptCharset.Count + "|" + h.AcceptCharset; });
        Case("hdrs.ifnonematch", () => { var h = new HttpRequestMessage().Headers; h.Add("If-None-Match", "\"a\", W/\"b\", *"); return h.IfNoneMatch.Count + "|" + h.IfNoneMatch; });
        Case("hdrs.ifrange", () => { var h = new HttpRequestMessage().Headers; h.Add("If-Range", "\"a\""); var a = h.IfRange + ""; h.Remove("If-Range"); h.Add("If-Range", "Tue, 15 Nov 1994 12:45:26 GMT"); return a + "|" + h.IfRange + "|" + h.IfRange.Date; });
        Case("hdrs.ifunmod", () => { var h = new HttpRequestMessage().Headers; h.IfUnmodifiedSince = new DateTimeOffset(2020, 1, 2, 3, 4, 5, 678, TimeSpan.FromHours(2)); return Hdrs(h); });
        Case("hdrs.date.set", () => { var h = new HttpRequestMessage().Headers; h.Date = new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.FromHours(-7)); return Hdrs(h) + "|" + h.Date; });
        Case("hdrs.date.set.local", () => { var h = new HttpRequestMessage().Headers; h.Date = DateTimeOffset.MinValue; return Hdrs(h); });
        Case("hdrs.date.set.null", () => { var h = new HttpRequestMessage().Headers; h.Date = DateTimeOffset.Now; h.Date = null; return Hdrs(h) + "|" + h.Date; });
        Case("hdrs.proxyauth", () => { var h = new HttpRequestMessage().Headers; h.Add("Proxy-Authorization", "Basic x"); return h.ProxyAuthorization + ""; });
        Case("hdrs.resp.proxyauth", () => { var h = new HttpResponseMessage().Headers; h.Add("Proxy-Authenticate", "Basic realm=\"x\", Digest a=b"); return h.ProxyAuthenticate.Count + "|" + h.ProxyAuthenticate; });
        Case("hdrs.resp.accept-ranges", () => { var h = new HttpResponseMessage().Headers; h.Add("Accept-Ranges", "bytes, none"); return h.AcceptRanges.Count + "|" + h.AcceptRanges; });
        Case("hdrs.resp.vary", () => { var h = new HttpResponseMessage().Headers; h.Add("Vary", "Accept, *"); return h.Vary.Count + "|" + h.Vary; });
        Case("hdrs.resp.etag.set", () => { var h = new HttpResponseMessage().Headers; h.ETag = new EntityTagHeaderValue("\"x\"", true); return Hdrs(h); });
        Case("hdrs.content.known", () => { var c = new StringContent("x"); var h = c.Headers; h.Add("Allow", "GET, POST"); h.Add("Content-Encoding", "gzip, br"); h.Add("Content-Language", "en, pl-PL"); h.Add("Content-Location", "http://a/b"); h.Add("Content-MD5", "AQID"); h.Add("Expires", "Tue, 15 Nov 1994 12:45:26 GMT"); return h.Allow.Count + "|" + h.ContentEncoding.Count + "|" + h.ContentLanguage.Count + "|" + h.ContentLocation + "|" + Convert.ToBase64String(h.ContentMD5) + "|" + h.Expires + "|" + Hdrs(h); });
        Case("hdrs.content.md5.bad", () => { var c = new StringContent("x"); c.Headers.Add("Content-MD5", "@@"); return c.Headers.ContentMD5; });
        Case("hdrs.content.expires.bad", () => { var c = new StringContent("x"); c.Headers.Add("Expires", "0"); return c.Headers.Expires + "|" + Hdrs(c.Headers); });
        Case("hdrs.content.expires.set", () => { var c = new StringContent("x"); c.Headers.Expires = DateTimeOffset.MinValue; return Hdrs(c.Headers); });
        Case("hdrs.content.language.bad", () => { var c = new StringContent("x"); c.Headers.Add("Content-Language", "a b"); return c.Headers.ContentLanguage.Count; });
        Case("hdrs.content.encoding.bad", () => { var c = new StringContent("x"); c.Headers.Add("Content-Encoding", "a b"); return c.Headers.ContentEncoding.Count; });
        Case("hdrs.content.type.in.request", () => new HttpRequestMessage().Headers.Add("Content-Type", "a/b"));
        Case("hdrs.content.type.in.request.try", () => new HttpRequestMessage().Headers.TryAddWithoutValidation("Content-Type", "a/b"));
        Case("hdrs.request.in.content", () => new StringContent("x").Headers.Add("Accept", "a/b"));
        Case("hdrs.response.in.request", () => new HttpRequestMessage().Headers.Add("Age", "5"));
        Case("hdrs.request.in.response", () => new HttpResponseMessage().Headers.Add("Accept", "a/b"));
        Case("hdrs.collection.add.null", () => new HttpRequestMessage().Headers.Accept.Add(null));
        Case("hdrs.collection.contains", () => { var h = new HttpRequestMessage().Headers; h.Accept.Add(new MediaTypeWithQualityHeaderValue("a/b")); return h.Accept.Contains(new MediaTypeWithQualityHeaderValue("A/B")) + "|" + h.Accept.IsReadOnly + "|" + h.Accept.Remove(new MediaTypeWithQualityHeaderValue("a/b")) + "|" + h.Accept.Count + "|" + h.Contains("Accept"); });
        Case("hdrs.collection.empty.removes", () => { var h = new HttpRequestMessage().Headers; h.Accept.Add(new MediaTypeWithQualityHeaderValue("a/b")); h.Accept.Clear(); return h.Contains("Accept") + "|" + h.Count(); });
        Case("hdrs.collection.copyto", () => { var h = new HttpRequestMessage().Headers; h.Accept.ParseAdd("a/b, c/d"); var a = new MediaTypeWithQualityHeaderValue[3]; h.Accept.CopyTo(a, 1); return (a[0] == null) + "|" + a[1] + "|" + a[2]; });
        Case("hdrs.collection.parseadd.multi", () => { var h = new HttpRequestMessage().Headers; h.Accept.ParseAdd("a/b, c/d"); h.Accept.ParseAdd("e/f"); return h.Accept.Count + "|" + Hdrs(h); });
        Case("hdrs.collection.parseadd.null", () => { var h = new HttpRequestMessage().Headers; h.Accept.ParseAdd(null); return h.Accept.Count + "|" + Hdrs(h); });
        Case("hdrs.collection.parseadd.empty", () => { var h = new HttpRequestMessage().Headers; h.Accept.ParseAdd(""); return h.Accept.Count + "|" + Hdrs(h); });
        Case("hdrs.collection.tryparseadd.bad", () => { var h = new HttpRequestMessage().Headers; return h.Accept.TryParseAdd("a b") + "|" + h.Accept.Count; });
        Case("hdrs.collection.special.tostring", () => { var h = new HttpRequestMessage().Headers; h.Accept.Add(new MediaTypeWithQualityHeaderValue("a/b", 0.5)); h.Accept.Add(new MediaTypeWithQualityHeaderValue("c/d")); return h.Accept.ToString() + "|" + h.ToString(); });
        Case("hdrs.collection.invalid.count", () => { var h = new HttpRequestMessage().Headers; h.TryAddWithoutValidation("Accept", "bad bad"); h.Accept.Add(new MediaTypeWithQualityHeaderValue("a/b")); return h.Accept.Count + "|" + Hdrs(h) + "|" + h.Accept.ToString(); });
        Case("hdrs.ctor.copy", () => { var h = new HttpRequestMessage().Headers; h.Add("X-A", "1"); var c = new StringContent("x"); foreach (var kv in h) c.Headers.Add(kv.Key, kv.Value); return Hdrs(c.Headers); });
        Case("hdrs.key.case", () => { var h = new HttpRequestMessage().Headers; h.Add("x-aBc", "1"); return Hdrs(h); });
        Case("hdrs.well.known.case", () => { var h = new HttpRequestMessage().Headers; h.Add("accept-ENCODING", "gzip"); h.Add("USER-agent", "x"); return Hdrs(h); });
        Case("hdrs.value.with.comma", () => { var h = new HttpRequestMessage().Headers; h.Add("X-A", "a,b"); h.Add("User-Agent", "x/1, y/2"); return Hdrs(h) + "|" + h.UserAgent.Count; });
        Case("hdrs.value.quoted.comma", () => { var h = new HttpRequestMessage().Headers; h.Add("Accept", "a/b; x=\"1,2\", c/d"); return h.Accept.Count + "|" + h.Accept; });
        Case("hdrs.value.longer", () => { var h = new HttpRequestMessage().Headers; h.Add("X-Long", new string('a', 100000)); return h.GetValues("X-Long").First().Length; });
        Case("hdrs.enumerate.modify", () => { var h = new HttpRequestMessage().Headers; h.Add("X-A", "1"); foreach (var kv in h) h.Add("X-B", "2"); return Hdrs(h); });
        Case("hdrs.accept.q.tostring", () => { var h = new HttpRequestMessage().Headers; h.Accept.ParseAdd("text/html;q=0.800"); return h.Accept.ToString() + "|" + h.Accept.First().Quality; });
        Case("hdrs.values.live", () => { var h = new HttpRequestMessage().Headers; h.Add("X-A", "1"); var v = h.GetValues("X-A"); h.Add("X-A", "2"); return string.Join("|", v.ToArray()); });
        Case("hdrs.parsed.vs.string", () => { var h = new HttpRequestMessage().Headers; h.Add("Accept", "TEXT/HTML;Q=0.5"); return string.Join("|", h.GetValues("Accept").ToArray()) + "|" + h.Accept.First().MediaType; });
        Case("hdrs.parsed.canon", () => { var h = new HttpRequestMessage().Headers; h.Add("Cache-Control", "NO-CACHE ,  max-age = 5"); return string.Join("|", h.GetValues("Cache-Control").ToArray()) + "|" + h.CacheControl; });
        Case("hdrs.parsed.canon.string", () => { var h = new HttpRequestMessage().Headers; h.Add("X-A", "  a  b  "); return "[" + string.Join("|", h.GetValues("X-A").ToArray()) + "]"; });
        Case("hdrs.ua.parseadd.order", () => { var h = new HttpRequestMessage().Headers; h.UserAgent.Add(new ProductInfoHeaderValue("a", "1")); h.UserAgent.ParseAdd("b/2 (c)"); h.Add("User-Agent", "d/3"); return h.UserAgent.ToString() + "|" + Hdrs(h); });

        // content classes
        Case("content.string.default", () => { var c = new StringContent("hé"); return c.Headers.ContentType + "|" + c.Headers.ContentLength + "|" + string.Join(",", c.ReadAsByteArrayAsync().Result.Select(b => b.ToString()).ToArray()); });
        Case("content.string.enc", () => { var c = new StringContent("h\u00e9", Encoding.UTF8); return c.Headers.ContentType + "|" + c.ReadAsByteArrayAsync().Result.Length; });
        Case("content.string.enc.latin1", () => { var c = new StringContent("h\u00e9", Encoding.GetEncoding(28591), "text/xml"); return c.Headers.ContentType + "|" + c.ReadAsByteArrayAsync().Result.Length; });
        Case("content.string.mt", () => { var c = new StringContent("x", Encoding.UTF8, "application/json"); return c.Headers.ContentType + "|" + c.Headers.ContentType.CharSet; });
        Case("content.string.mt.bad", () => new StringContent("x", Encoding.UTF8, "a b"));
        Case("content.string.null", () => new StringContent(null));
        Case("content.string.empty", () => { var c = new StringContent(""); return c.Headers.ContentLength + "|" + c.ReadAsStringAsync().Result.Length; });
        Case("content.string.bom", () => { var c = new StringContent("x", new UTF8Encoding(true)); return string.Join(",", c.ReadAsByteArrayAsync().Result.Select(b => b.ToString()).ToArray()); });
        Case("content.string.utf16", () => { var c = new StringContent("x", Encoding.Unicode); return c.Headers.ContentType + "|" + string.Join(",", c.ReadAsByteArrayAsync().Result.Select(b => b.ToString()).ToArray()); });
        Case("content.readstring.bom", () => { var c = new ByteArrayContent(new byte[] { 0xEF, 0xBB, 0xBF, 0x41 }); return c.ReadAsStringAsync().Result.Length; });
        Case("content.readstring.charset", () => { var c = new ByteArrayContent(new byte[] { 0xE9 }); c.Headers.ContentType = MediaTypeHeaderValue.Parse("text/plain; charset=iso-8859-1"); return c.ReadAsStringAsync().Result; });
        Case("content.readstring.charset.quoted", () => { var c = new ByteArrayContent(new byte[] { 0xE9 }); c.Headers.ContentType = MediaTypeHeaderValue.Parse("text/plain; charset=\"iso-8859-1\""); return c.ReadAsStringAsync().Result; });
        Case("content.readstring.charset.bad", () => { var c = new ByteArrayContent(new byte[] { 0x41 }); c.Headers.ContentType = MediaTypeHeaderValue.Parse("text/plain; charset=nope"); return c.ReadAsStringAsync().Result; });
        Case("content.readstring.nocharset", () => { var c = new ByteArrayContent(new byte[] { 0xC3, 0xA9 }); return c.ReadAsStringAsync().Result.Length; });
        Case("content.readstring.utf16bom", () => { var c = new ByteArrayContent(new byte[] { 0xFF, 0xFE, 0x41, 0x00 }); return c.ReadAsStringAsync().Result; });
        Case("content.readstring.invalid", () => { var c = new ByteArrayContent(new byte[] { 0xC3 }); c.Headers.ContentType = MediaTypeHeaderValue.Parse("text/plain; charset=utf-8"); return (int)c.ReadAsStringAsync().Result[0]; });
        Case("content.bytearray.null", () => new ByteArrayContent(null));
        Case("content.bytearray.range", () => new ByteArrayContent(new byte[3], 2, 5));
        Case("content.bytearray.range.neg", () => new ByteArrayContent(new byte[3], -1, 1));
        Case("content.bytearray.range.ok", () => { var c = new ByteArrayContent(new byte[] { 1, 2, 3, 4 }, 1, 2); return c.Headers.ContentLength + "|" + string.Join(",", c.ReadAsByteArrayAsync().Result.Select(b => b.ToString()).ToArray()); });
        Case("content.bytearray.nolength.header", () => new ByteArrayContent(new byte[3]).Headers.ContentLength);
        Case("content.stream.null", () => new StreamContent(null));
        Case("content.stream.bufsize", () => new StreamContent(new MemoryStream(), 0));
        Case("content.stream.unreadable", () => new StreamContent(new MemoryStream(new byte[1], false) { }).Headers.ContentLength);
        Case("content.stream.length", () => { var c = new StreamContent(new MemoryStream(new byte[10])); long l; return c.Headers.ContentLength + "|" + c.ReadAsByteArrayAsync().Result.Length; });
        Case("content.stream.twice", () => { var c = new StreamContent(new MemoryStream(new byte[10])); c.ReadAsByteArrayAsync().Wait(); return c.ReadAsByteArrayAsync().Result.Length; });
        Case("content.stream.twice.unbuffered", () => { var c = new StreamContent(new MemoryStream(new byte[10])); var s = c.ReadAsStreamAsync().Result; var b = new byte[10]; s.Read(b, 0, 10); return c.ReadAsStreamAsync().Result.Position; });
        Case("content.stream.pos", () => { var m = new MemoryStream(new byte[10]); m.Position = 4; var c = new StreamContent(m); return c.ReadAsByteArrayAsync().Result.Length + "|" + m.Position; });
        Case("content.stream.disposed", () => { var c = new StringContent("x"); c.Dispose(); try { c.ReadAsStringAsync().Wait(); return "ok"; } catch (Exception e) { return e.InnerException.GetType().Name + ":" + e.InnerException.Message; } });
        Case("content.dispose.headers", () => { var c = new StringContent("x"); c.Dispose(); return c.Headers.ContentType + ""; });
        Case("content.copyto.null", () => new StringContent("x").CopyToAsync(null).Status);
        Case("content.copyto", () => { var c = new StringContent("abc"); var m = new MemoryStream(); c.CopyToAsync(m).Wait(); return m.Length; });
        Case("content.copyto.readonly", () => { var c = new StringContent("abc"); var m = new MemoryStream(new byte[10], false); try { c.CopyToAsync(m).Wait(); return "ok"; } catch (Exception e) { return e.InnerException.GetType().Name + ":" + e.InnerException.Message; } });
        Case("content.loadintobuffer", () => { var c = new StringContent("abc"); c.LoadIntoBufferAsync().Wait(); return c.Headers.ContentLength; });
        Case("content.loadintobuffer.max", () => { var c = new StringContent("abcdef"); try { c.LoadIntoBufferAsync(3).Wait(); return "ok"; } catch (Exception e) { return e.InnerException.GetType().Name + ":" + e.InnerException.Message; } });
        Case("content.loadintobuffer.neg", () => new StringContent("abc").LoadIntoBufferAsync(-1));
        Case("content.loadintobuffer.zero", () => { try { new StringContent("abc").LoadIntoBufferAsync(0).Wait(); return "ok"; } catch (Exception e) { return e.InnerException.GetType().Name + ":" + e.InnerException.Message; } });
        Case("content.formurl", () => { var c = new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("a", "b c"), new KeyValuePair<string, string>("d&e", "f=g"), new KeyValuePair<string, string>("h", null), new KeyValuePair<string, string>("\u00e9", "\u20ac"), new KeyValuePair<string, string>("p", "~-_.!*'()") }); return c.Headers.ContentType + "|" + c.ReadAsStringAsync().Result; });
        Case("content.formurl.null", () => new FormUrlEncodedContent(null));
        Case("content.formurl.empty", () => { var c = new FormUrlEncodedContent(new KeyValuePair<string, string>[0]); return c.Headers.ContentLength + "|" + c.ReadAsStringAsync().Result.Length; });
        Case("content.formurl.nullkey", () => new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>(null, "x") }).ReadAsStringAsync().Result);
        Case("content.formurl.space", () => new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("a b", "c+d%") }).ReadAsStringAsync().Result);
        Case("content.multipart.ctor", () => { var m = new MultipartContent(); return m.Headers.ContentType.ToString().Length > 20 && m.Headers.ContentType.MediaType == "multipart/mixed" ? "ok:" + m.Headers.ContentType.Parameters.Count + ":" + m.Headers.ContentType.Parameters.First().Name : "bad"; });
        Case("content.multipart.sub", () => new MultipartContent("form-data", "BOUND").Headers.ContentType.ToString());
        Case("content.multipart.sub.null", () => new MultipartContent(null));
        Case("content.multipart.sub.empty", () => new MultipartContent(""));
        Case("content.multipart.boundary.null", () => new MultipartContent("mixed", null));
        Case("content.multipart.boundary.empty", () => new MultipartContent("mixed", ""));
        Case("content.multipart.boundary.long", () => new MultipartContent("mixed", new string('a', 71)));
        Case("content.multipart.boundary.maxok", () => new MultipartContent("mixed", new string('a', 70)).Headers.ContentType.ToString().Length);
        Case("content.multipart.boundary.endspace", () => new MultipartContent("mixed", "ab "));
        Case("content.multipart.boundary.chars", () => new MultipartContent("mixed", "a\"b").Headers.ContentType.ToString());
        Case("content.multipart.boundary.quoted", () => new MultipartContent("mixed", "a b").Headers.ContentType.ToString());
        Case("content.multipart.add.null", () => new MultipartContent().Add(null));
        Case("content.multipart.body", () => { var m = new MultipartContent("mixed", "B"); m.Add(new StringContent("one")); var s = new StringContent("two", Encoding.UTF8, "text/x"); s.Headers.Add("X-H", "v"); m.Add(s); return m.ReadAsStringAsync().Result + "|" + m.Headers.ContentLength; });
        Case("content.multipart.empty", () => new MultipartContent("mixed", "B").ReadAsStringAsync().Result + "|" + new MultipartContent("mixed", "B").Headers.ContentLength);
        Case("content.multipart.enum", () => { var m = new MultipartContent("mixed", "B"); m.Add(new StringContent("a")); m.Add(new StringContent("b")); return m.Count() + "|" + m.Cast<HttpContent>().Count(); });
        Case("content.multipart.formdata", () => { var m = new MultipartFormDataContent("B"); m.Add(new StringContent("v")); m.Add(new StringContent("w"), "name"); m.Add(new StringContent("x"), "n2", "f.txt"); m.Add(new ByteArrayContent(new byte[] { 65 }), "n3", "\u00e9.bin"); return m.ReadAsStringAsync().Result + "|" + m.Headers.ContentType; });
        Case("content.multipart.formdata.nullname", () => new MultipartFormDataContent("B").Add(new StringContent("v"), null));
        Case("content.multipart.formdata.emptyname", () => new MultipartFormDataContent("B").Add(new StringContent("v"), ""));
        Case("content.multipart.formdata.nullfile", () => new MultipartFormDataContent("B").Add(new StringContent("v"), "n", null));
        Case("content.multipart.formdata.emptyfile", () => new MultipartFormDataContent("B").Add(new StringContent("v"), "n", ""));
        Case("content.multipart.formdata.ctor.sub", () => new MultipartFormDataContent().Headers.ContentType.MediaType);
        Case("content.multipart.formdata.quote", () => { var m = new MultipartFormDataContent("B"); m.Add(new StringContent("v"), "a b\"c"); return m.ReadAsStringAsync().Result; });
        Case("content.multipart.nested", () => { var m = new MultipartContent("mixed", "O"); var i = new MultipartContent("alt", "I"); i.Add(new StringContent("z")); m.Add(i); return m.ReadAsStringAsync().Result; });
        Case("content.multipart.dispose", () => { var s = new StringContent("a"); var m = new MultipartContent(); m.Add(s); m.Dispose(); try { s.ReadAsStringAsync().Wait(); return "ok"; } catch (Exception e) { return e.InnerException.GetType().Name; } });
        Case("content.headers.ct.set", () => { var c = new ByteArrayContent(new byte[0]); c.Headers.ContentType = new MediaTypeHeaderValue("a/b"); var a = Hdrs(c.Headers); c.Headers.ContentType = null; return a + "|" + Hdrs(c.Headers); });
        Case("content.headers.cl.set", () => { var c = new ByteArrayContent(new byte[0]); c.Headers.ContentLength = 5; var a = Hdrs(c.Headers); c.Headers.ContentLength = null; return a + "|" + Hdrs(c.Headers); });
        Case("content.headers.cl.neg", () => new ByteArrayContent(new byte[0]).Headers.ContentLength = -1);
        Case("content.headers.cl.computed", () => { var c = new StringContent("abc"); c.Headers.ContentLength = 99; return c.Headers.ContentLength + "|" + Hdrs(c.Headers); });
        Case("content.headers.order", () => { var c = new StringContent("abc"); c.Headers.Add("X-Z", "1"); c.Headers.ContentEncoding.Add("gzip"); return Hdrs(c.Headers); });
        Case("content.readasstring.empty", () => new ByteArrayContent(new byte[0]).ReadAsStringAsync().Result.Length);
        Case("content.readasstream.type", () => new StringContent("x").ReadAsStreamAsync().Result.GetType().Name);
        Case("content.readasstream.bytearray.type", () => new ByteArrayContent(new byte[2]).ReadAsStreamAsync().Result.GetType().Name + "|" + new ByteArrayContent(new byte[2]).ReadAsStreamAsync().Result.CanWrite);
        Case("content.readasstream.stream.type", () => new StreamContent(new MemoryStream()).ReadAsStreamAsync().Result.GetType().Name);
        Case("content.custom.serialize", () => { var c = new Cust(); return c.ReadAsStringAsync().Result + "|" + c.Headers.ContentLength + "|" + c.TryLen; });
        Case("content.custom.throw", () => { var c = new Cust { Boom = true }; try { c.ReadAsStringAsync().Wait(); return "ok"; } catch (Exception e) { return e.InnerException.GetType().Name + ":" + e.InnerException.Message; } });
        Case("content.custom.throw.loadbuf", () => { var c = new Cust { Boom = true }; try { c.LoadIntoBufferAsync().Wait(); return "ok"; } catch (Exception e) { return e.InnerException.GetType().Name + ":" + e.InnerException.Message; } });
        Case("content.custom.length.unknown", () => { var c = new Cust { Unknown = true }; return c.Headers.ContentLength + "|" + c.TryLen; });
        Case("content.custom.length.header.buffering", () => { var c = new Cust { Unknown = true }; c.LoadIntoBufferAsync().Wait(); return c.Headers.ContentLength + "|" + c.TryLen; });

        // messages and handlers
        Case("req.defaults", () => { var r = new HttpRequestMessage(); return r.Method + "|" + r.RequestUri + "|" + r.Version + "|" + r.Content + "|" + r.Headers.Count() + "|" + r.Properties.Count; });
        Case("req.ctor", () => { var r = new HttpRequestMessage(HttpMethod.Post, "http://a/b"); return r.Method + "|" + r.RequestUri + "|" + r.ToString().Replace("\r\n", "~"); });
        Case("req.ctor.rel", () => { var r = new HttpRequestMessage(HttpMethod.Get, "/rel"); return r.RequestUri + "|" + r.RequestUri.IsAbsoluteUri; });
        Case("req.ctor.null.uri", () => new HttpRequestMessage(HttpMethod.Get, (string)null).RequestUri);
        Case("req.ctor.empty.uri", () => new HttpRequestMessage(HttpMethod.Get, "").RequestUri.OriginalString.Length);
        Case("req.ctor.bad.uri", () => new HttpRequestMessage(HttpMethod.Get, "http://[bad"));
        Case("req.method.null", () => new HttpRequestMessage { Method = null });
        Case("req.version.null", () => new HttpRequestMessage { Version = null });
        Case("req.tostring.content", () => { var r = new HttpRequestMessage(HttpMethod.Put, "http://a/") { Content = new StringContent("x") }; r.Headers.Add("X-A", "1"); return r.ToString().Replace("\r\n", "~"); });
        Case("req.dispose", () => { var r = new HttpRequestMessage(); r.Dispose(); try { r.Method = HttpMethod.Get; return "ok"; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
        Case("req.dispose.content", () => { var c = new StringContent("x"); var r = new HttpRequestMessage { Content = c }; r.Dispose(); try { c.ReadAsStringAsync().Wait(); return "ok"; } catch (Exception e) { return e.InnerException.GetType().Name; } });
        Case("resp.defaults", () => { var r = new HttpResponseMessage(); return r.StatusCode + "|" + r.ReasonPhrase + "|" + r.Version + "|" + (r.Content != null) + "|" + r.IsSuccessStatusCode + "|" + (r.RequestMessage == null); });
        Case("resp.tostring", () => new HttpResponseMessage(HttpStatusCode.NotFound).ToString().Replace("\r\n", "~"));
        Case("resp.tostring.content", () => { var r = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("hello") }; r.Headers.Add("X-A", "1"); return r.ToString().Replace("\r\n", "~"); });
        Case("resp.ensure", () => new HttpResponseMessage(HttpStatusCode.NotFound).EnsureSuccessStatusCode());
        Case("resp.ensure.reason", () => new HttpResponseMessage(HttpStatusCode.NotFound) { ReasonPhrase = "Nope" }.EnsureSuccessStatusCode());
        Case("resp.ensure.ok", () => new HttpResponseMessage(HttpStatusCode.OK).EnsureSuccessStatusCode().StatusCode);
        Case("resp.ensure.299", () => new HttpResponseMessage((HttpStatusCode)299).IsSuccessStatusCode);
        Case("resp.ensure.custom", () => new HttpResponseMessage((HttpStatusCode)599).EnsureSuccessStatusCode());
        Case("resp.status.range", () => new HttpResponseMessage((HttpStatusCode)1000).StatusCode);
        Case("resp.status.neg", () => new HttpResponseMessage((HttpStatusCode)(-1)));
        Case("resp.reason.newline", () => new HttpResponseMessage { ReasonPhrase = "a\r\nb" }.ReasonPhrase);
        Case("resp.reason.null", () => new HttpResponseMessage { ReasonPhrase = null }.ReasonPhrase);
        Case("resp.reason.nonascii", () => new HttpResponseMessage { ReasonPhrase = "\u00e9" }.ReasonPhrase);
        Case("resp.content.null", () => new HttpResponseMessage { Content = null }.Content.Headers.ContentLength);
        Case("resp.version.null", () => new HttpResponseMessage { Version = null });
        Case("resp.dispose.set", () => { var r = new HttpResponseMessage(); r.Dispose(); try { r.StatusCode = HttpStatusCode.OK; return "ok"; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
        Case("method.static", () => string.Join(",", new[] { HttpMethod.Get, HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete, HttpMethod.Head, HttpMethod.Options, HttpMethod.Trace }.Select(m => m.Method).ToArray()));
        Case("method.equals", () => new HttpMethod("get").Equals(HttpMethod.Get) + "," + new HttpMethod("GET").Equals(HttpMethod.Get) + "," + (new HttpMethod("get") == HttpMethod.Get) + "," + new HttpMethod("get").GetHashCode().Equals(HttpMethod.Get.GetHashCode()) + "," + new HttpMethod("get").ToString());
        Case("method.ctor.null", () => new HttpMethod(null));
        Case("method.ctor.empty", () => new HttpMethod(""));
        Case("method.ctor.bad", () => new HttpMethod("a b"));
        Case("method.ctor.token", () => new HttpMethod("M-SEARCH").Method);
        Case("method.equals.null", () => HttpMethod.Get.Equals((HttpMethod)null) + "," + (HttpMethod.Get == null) + "," + ((HttpMethod)null == (HttpMethod)null));
        Case("send.basic", () => { var c = new HttpClient(new Echo { Fn = r => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(r.Method + " " + r.RequestUri + " " + Hdrs(r.Headers)) } }); return c.GetStringAsync("http://h/p?q=1").Result; });
        Case("send.defaults.headers", () => { var c = new HttpClient(new Echo { Fn = r => new HttpResponseMessage { Content = new StringContent(Hdrs(r.Headers)) } }); c.DefaultRequestHeaders.Add("X-D", "1"); c.DefaultRequestHeaders.UserAgent.ParseAdd("t/1"); return c.GetStringAsync("http://h/").Result; });
        Case("send.defaults.headers.override", () => { var c = new HttpClient(new Echo { Fn = r => new HttpResponseMessage { Content = new StringContent(Hdrs(r.Headers)) } }); c.DefaultRequestHeaders.Add("X-D", "1"); var m = new HttpRequestMessage(HttpMethod.Get, "http://h/"); m.Headers.Add("X-D", "2"); return c.SendAsync(m).Result.Content.ReadAsStringAsync().Result; });
        Case("send.baseaddress", () => { var c = new HttpClient(new Echo { Fn = r => new HttpResponseMessage { Content = new StringContent(r.RequestUri.ToString()) } }) { BaseAddress = new Uri("http://h/a/b/") }; return c.GetStringAsync("c").Result + "|" + c.GetStringAsync("/c").Result + "|" + c.GetStringAsync("../c").Result + "|" + c.GetStringAsync("http://o/x").Result; });
        Case("send.baseaddress.norslash", () => { var c = new HttpClient(new Echo { Fn = r => new HttpResponseMessage { Content = new StringContent(r.RequestUri.ToString()) } }) { BaseAddress = new Uri("http://h/a/b") }; return c.GetStringAsync("c").Result; });
        Case("send.baseaddress.rel", () => new HttpClient { BaseAddress = new Uri("/rel", UriKind.Relative) });
        Case("send.nouri", () => new HttpClient(new Echo { Fn = r => new HttpResponseMessage() }).GetStringAsync((string)null).Result);
        Case("send.reluri.nobase", () => new HttpClient(new Echo { Fn = r => new HttpResponseMessage() }).GetStringAsync("rel").Result);
        Case("send.badscheme", () => new HttpClient(new Echo { Fn = r => new HttpResponseMessage() }).GetStringAsync("ftp://h/").Result);
        Case("send.nullmsg", () => new HttpClient(new Echo { Fn = r => new HttpResponseMessage() }).SendAsync(null).Result);
        Case("send.twice", () => { var c = new HttpClient(new Echo { Fn = r => new HttpResponseMessage() }); var m = new HttpRequestMessage(HttpMethod.Get, "http://h/"); c.SendAsync(m).Wait(); return c.SendAsync(m).Result.StatusCode; });
        Case("send.getwithcontent", () => { var c = new HttpClient(new Echo { Fn = r => new HttpResponseMessage() }); return c.SendAsync(new HttpRequestMessage(HttpMethod.Get, "http://h/") { Content = new StringContent("x") }).Result.StatusCode; });
        Case("send.returns.null", () => new HttpClient(new Echo { Fn = r => null }).GetAsync("http://h/").Result);
        Case("send.setrequestmessage", () => { var c = new HttpClient(new Echo { Fn = r => new HttpResponseMessage() }); var rm = new HttpRequestMessage(HttpMethod.Get, "http://h/x"); var resp = c.SendAsync(rm).Result; return (resp.RequestMessage == rm) + "|" + resp.RequestMessage; });
        Case("send.setrequestmessage.own", () => { var c = new HttpClient(new Echo { Fn = r => new HttpResponseMessage { RequestMessage = new HttpRequestMessage(HttpMethod.Put, "http://z/") } }); return c.SendAsync(new HttpRequestMessage(HttpMethod.Get, "http://h/x")).Result.RequestMessage.Method.ToString(); });
        Case("send.completion.readresponse", () => { var c = new HttpClient(new Echo { Fn = r => new HttpResponseMessage { Content = new StringContent("x") } }); var resp = c.GetAsync("http://h/", HttpCompletionOption.ResponseHeadersRead).Result; return resp.Content.ReadAsStringAsync().Result; });
        Case("send.cancel", () => { var c = new HttpClient(new Echo { Fn = r => new HttpResponseMessage() }); var cts = new CancellationTokenSource(); cts.Cancel(); return c.GetAsync("http://h/", cts.Token).Result.StatusCode; });
        Case("send.timeout", () => { var c = new HttpClient(new SlowHandler()) { Timeout = TimeSpan.FromMilliseconds(100) }; try { c.GetAsync("http://h/").Wait(); return "ok"; } catch (AggregateException e) { return e.InnerException.GetType().Name + ":" + e.InnerException.Message; } });
        Case("send.timeout.set.bad", () => new HttpClient { Timeout = TimeSpan.Zero });
        Case("send.timeout.set.neg", () => new HttpClient { Timeout = TimeSpan.FromSeconds(-5) });
        Case("send.timeout.infinite", () => new HttpClient { Timeout = Timeout.InfiniteTimeSpan }.Timeout);
        Case("send.timeout.max", () => new HttpClient { Timeout = TimeSpan.FromMilliseconds(int.MaxValue + 1L) }.Timeout);
        Case("send.timeout.default", () => new HttpClient().Timeout);
        Case("send.maxresponse.default", () => new HttpClient().MaxResponseContentBufferSize);
        Case("send.maxresponse.bad", () => new HttpClient { MaxResponseContentBufferSize = 0 });
        Case("send.maxresponse.exceed", () => { var c = new HttpClient(new Echo { Fn = r => new HttpResponseMessage { Content = new StringContent(new string('a', 100)) } }) { MaxResponseContentBufferSize = 10 }; try { return c.GetStringAsync("http://h/").Result.Length; } catch (AggregateException e) { return e.InnerException.GetType().Name + ":" + e.InnerException.Message; } });
        Case("send.getstring.status", () => { var c = new HttpClient(new Echo { Fn = r => new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("body") } }); try { return c.GetStringAsync("http://h/").Result; } catch (AggregateException e) { return e.InnerException.GetType().Name + ":" + e.InnerException.Message; } });
        Case("send.getbytes", () => new HttpClient(new Echo { Fn = r => new HttpResponseMessage { Content = new ByteArrayContent(new byte[] { 1, 2 }) } }).GetByteArrayAsync("http://h/").Result.Length);
        Case("send.getstream", () => new HttpClient(new Echo { Fn = r => new HttpResponseMessage { Content = new ByteArrayContent(new byte[] { 1, 2 }) } }).GetStreamAsync("http://h/").Result.Length);
        Case("send.post", () => { var c = new HttpClient(new Echo { Fn = r => new HttpResponseMessage { Content = new StringContent(r.Method + "|" + r.Content.ReadAsStringAsync().Result + "|" + r.Content.Headers.ContentType) } }); return c.PostAsync("http://h/", new StringContent("body")).Result.Content.ReadAsStringAsync().Result; });
        Case("send.post.nullcontent", () => { var c = new HttpClient(new Echo { Fn = r => new HttpResponseMessage { Content = new StringContent((r.Content == null) + "") } }); return c.PostAsync("http://h/", null).Result.Content.ReadAsStringAsync().Result; });
        Case("send.put.delete", () => { var c = new HttpClient(new Echo { Fn = r => new HttpResponseMessage { Content = new StringContent(r.Method.Method) } }); return c.PutAsync("http://h/", new StringContent("")).Result.Content.ReadAsStringAsync().Result + c.DeleteAsync("http://h/").Result.Content.ReadAsStringAsync().Result; });
        Case("send.disposed", () => { var c = new HttpClient(new Echo { Fn = r => new HttpResponseMessage() }); c.Dispose(); try { c.GetAsync("http://h/").Wait(); return "ok"; } catch (Exception e) { return (e.InnerException ?? e).GetType().Name + ":" + (e.InnerException ?? e).Message; } });
        Case("send.disposed.props", () => { var c = new HttpClient(new Echo { Fn = r => new HttpResponseMessage() }); c.Dispose(); try { c.Timeout = TimeSpan.FromSeconds(1); return "ok"; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
        Case("send.props.after.send", () => { var c = new HttpClient(new Echo { Fn = r => new HttpResponseMessage() }); c.GetAsync("http://h/").Wait(); try { c.Timeout = TimeSpan.FromSeconds(1); return "ok"; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
        Case("send.baseaddress.after.send", () => { var c = new HttpClient(new Echo { Fn = r => new HttpResponseMessage() }); c.GetAsync("http://h/").Wait(); try { c.BaseAddress = new Uri("http://x/"); return "ok"; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
        Case("send.cancelpending", () => { var c = new HttpClient(new SlowHandler()); c.GetAsync("http://h/").ContinueWith(t => 0); c.CancelPendingRequests(); return "ok"; });
        Case("send.cancelpending.result", () => { var c = new HttpClient(new SlowHandler()); var t = c.GetAsync("http://h/"); Thread.Sleep(50); c.CancelPendingRequests(); try { t.Wait(); return "ok"; } catch (AggregateException e) { return e.InnerException.GetType().Name + ":" + e.InnerException.Message + ":" + t.Status; } });
        Case("send.ctor.null", () => new HttpClient(null));
        Case("send.ctor.disposehandler", () => { var h = new TrackHandler(); var c = new HttpClient(h, false); c.Dispose(); var d1 = h.Disposed; var h2 = new TrackHandler(); new HttpClient(h2).Dispose(); return d1 + "|" + h2.Disposed; });
        Case("send.invoker", () => { var inv = new HttpMessageInvoker(new Echo { Fn = r => new HttpResponseMessage { Content = new StringContent(r.RequestUri.ToString()) } }); return inv.SendAsync(new HttpRequestMessage(HttpMethod.Get, "http://h/z"), CancellationToken.None).Result.Content.ReadAsStringAsync().Result; });
        Case("send.invoker.null", () => new HttpMessageInvoker(new Echo { Fn = r => null }).SendAsync(null, CancellationToken.None).Result);
        Case("send.invoker.disposed", () => { var inv = new HttpMessageInvoker(new Echo { Fn = r => new HttpResponseMessage() }); inv.Dispose(); try { inv.SendAsync(new HttpRequestMessage(HttpMethod.Get, "http://h/"), CancellationToken.None).Wait(); return "ok"; } catch (Exception e) { return (e.InnerException ?? e).GetType().Name; } });
        Case("send.invoker.ctor.null", () => new HttpMessageInvoker(null));
        Case("send.delegating", () => { var c = new HttpClient(new Tag("A", new Tag("B", new Echo { Fn = r => new HttpResponseMessage { Content = new StringContent(Hdrs(r.Headers)) } }))); return c.GetStringAsync("http://h/").Result; });
        Case("send.delegating.noinner", () => { var d = new Tag("A", null); return 0; });
        Case("send.delegating.setinner", () => { var d = new Tag("A", new Echo { Fn = r => new HttpResponseMessage() }); d.InnerHandler = new Echo { Fn = r => new HttpResponseMessage() }; return "ok"; });
        Case("send.delegating.setinner.after", () => { var d = new Tag("A", new Echo { Fn = r => new HttpResponseMessage() }); new HttpClient(d).GetAsync("http://h/").Wait(); try { d.InnerHandler = new Echo { Fn = r => new HttpResponseMessage() }; return "ok"; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
        Case("send.delegating.setinner.null", () => { var d = new Tag("A", new Echo { Fn = r => new HttpResponseMessage() }); d.InnerHandler = null; return "ok"; });
        Case("send.delegating.disposeinner", () => { var h = new TrackHandler(); var d = new Tag("A", h); d.Dispose(); return h.Disposed; });
        Case("send.delegating.noinner.send", () => { var d = new Tag("A", null); try { new HttpClient(d).GetAsync("http://h/").Wait(); return "ok"; } catch (Exception e) { return (e.InnerException ?? e).GetType().Name + ":" + (e.InnerException ?? e).Message; } });
        Case("send.processing", () => { var c = new HttpClient(new Proc(new Echo { Fn = r => new HttpResponseMessage { Content = new StringContent(Hdrs(r.Headers)) } })); var resp = c.GetAsync("http://h/").Result; return resp.Content.ReadAsStringAsync().Result + "|" + Hdrs(resp.Headers); });
        Case("send.processing.null", () => new Proc(null));
        Case("send.handler.nonstandard.status", () => new HttpClient(new Echo { Fn = r => new HttpResponseMessage((HttpStatusCode)418) }).GetAsync("http://h/").Result.StatusCode);
        Case("client.defaultheaders.type", () => new HttpClient().DefaultRequestHeaders.GetType().Name);
        Case("client.defaultheaders.invalid", () => new HttpClient().DefaultRequestHeaders.Add("Content-Type", "a/b"));
        Case("client.ctor.handler.type", () => new HttpClientHandler().GetType().BaseType.Name);
        Case("handler.defaults", () => { var h = new HttpClientHandler(); return h.AllowAutoRedirect + "|" + h.AutomaticDecompression + "|" + h.CookieContainer.Count + "|" + h.UseCookies + "|" + h.UseProxy + "|" + h.UseDefaultCredentials + "|" + h.PreAuthenticate + "|" + h.MaxAutomaticRedirections + "|" + h.MaxRequestContentBufferSize + "|" + h.ClientCertificateOptions + "|" + h.SupportsAutomaticDecompression + "|" + h.SupportsProxy + "|" + h.SupportsRedirectConfiguration + "|" + (h.Credentials == null) + "|" + (h.Proxy == null); });
        Case("handler.maxredirect.bad", () => new HttpClientHandler { MaxAutomaticRedirections = 0 });
        Case("handler.maxrequest.bad", () => new HttpClientHandler { MaxRequestContentBufferSize = -1 });
        Case("handler.cookiecontainer.null", () => new HttpClientHandler { CookieContainer = null });
        Case("handler.after.send", () => { var h = new HttpClientHandler(); try { new HttpClient(h).GetAsync("http://127.0.0.1:1/").Wait(); } catch (Exception) { } try { h.AllowAutoRedirect = false; return "ok"; } catch (Exception e) { return e.GetType().Name + ":" + e.Message; } });
        Case("handler.connect.refused", () => { try { new HttpClient().GetAsync("http://127.0.0.1:1/").Wait(); return "ok"; } catch (AggregateException e) { var x = e.InnerException; return x.GetType().Name + ":" + x.Message + ":" + (x.InnerException == null ? "-" : x.InnerException.GetType().Name + ":" + x.InnerException.Message); } });
        Case("handler.badhost", () => { try { new HttpClient().GetAsync("http://no-such-host.invalid/").Wait(); return "ok"; } catch (AggregateException e) { var x = e.InnerException; return x.GetType().Name + ":" + x.Message + ":" + (x.InnerException == null ? "-" : x.InnerException.GetType().Name + ":" + x.InnerException.Message); } });
        Case("handler.loopback", () => {
            var l = new HttpListener(); var port = 0; var rnd = new Random(42);
            for (int i = 0; i < 50; i++) { port = 20000 + rnd.Next(20000); try { l = new HttpListener(); l.Prefixes.Add("http://127.0.0.1:" + port + "/"); l.Start(); break; } catch (Exception) { l = null; } }
            if (l == null) return "nolistener";
            var seen = new StringBuilder();
            var t = Task.Run(() => { for (int i = 0; i < 3; i++) { var ctx = l.GetContext(); var rq = ctx.Request; var body = new StreamReader(rq.InputStream).ReadToEnd(); seen.Append(rq.HttpMethod + " " + rq.RawUrl + " " + rq.ProtocolVersion + " " + rq.ContentLength64 + " " + rq.ContentType + " [" + body + "] ua=" + rq.UserAgent + " accept=" + string.Join(",", rq.AcceptTypes ?? new string[0]) + " conn=" + rq.Headers["Connection"] + " te=" + rq.Headers["Transfer-Encoding"] + " hasent=" + rq.HasEntityBody + "; "); ctx.Response.StatusCode = i == 1 ? 404 : 200; ctx.Response.Headers["X-R"] = "v" + i; var b = Encoding.UTF8.GetBytes("resp" + i); ctx.Response.ContentLength64 = b.Length; ctx.Response.OutputStream.Write(b, 0, b.Length); ctx.Response.Close(); } });
            var cl = new HttpClient(); cl.DefaultRequestHeaders.UserAgent.ParseAdd("difftest/1.0"); cl.DefaultRequestHeaders.Accept.ParseAdd("text/plain");
            var r0 = cl.GetAsync("http://127.0.0.1:" + port + "/a?b=c").Result;
            var r1 = cl.PostAsync("http://127.0.0.1:" + port + "/p", new StringContent("hello", Encoding.UTF8, "text/plain")).Result;
            var r2 = cl.PutAsync("http://127.0.0.1:" + port + "/q", new ByteArrayContent(new byte[] { 1, 2, 3 })).Result;
            t.Wait(10000); l.Stop();
            return seen + "|" + r0.StatusCode + r0.Content.ReadAsStringAsync().Result + r0.Headers.Contains("X-R") + "|" + r1.StatusCode + "," + r1.ReasonPhrase + "," + r1.Version + "|" + r2.StatusCode + "|" + Hdrs(r1.Headers).Replace("Date", "D").Length.ToString() .Length + "|" + Hdrs(r0.Content.Headers);
        });
    }

    class Cust : HttpContent {
        public bool Boom, Unknown; public string TryLen;
        protected override Task SerializeToStreamAsync(Stream s, TransportContext c) { if (Boom) throw new InvalidOperationException("boom"); var b = Encoding.ASCII.GetBytes("custom"); s.Write(b, 0, b.Length); return Task.FromResult(0); }
        protected override bool TryComputeLength(out long length) { length = 6; TryLen += "t"; if (Unknown) { length = 0; return false; } return true; }
    }
    class SlowHandler : HttpMessageHandler {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) {
            var tcs = new TaskCompletionSource<HttpResponseMessage>(); ct.Register(() => tcs.TrySetCanceled()); return tcs.Task;
        }
    }
    class TrackHandler : HttpMessageHandler {
        public bool Disposed;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) { return Task.FromResult(new HttpResponseMessage()); }
        protected override void Dispose(bool d) { Disposed = true; base.Dispose(d); }
    }
}
