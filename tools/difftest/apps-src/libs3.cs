using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Processing.Processors.Quantization;
using SixLabors.ImageSharp.ColorSpaces;
using SixLabors.ImageSharp.ColorSpaces.Conversion;
// ImageSharp pixel operations, one hash per operation (found a GIF encoder difference between the native CLR and Mono).
class P {
    static string Sha(byte[] b) { using (var s = System.Security.Cryptography.SHA256.Create()) return BitConverter.ToString(s.ComputeHash(b)).Replace("-", "").Substring(0, 12); }
    static void T(string id, Func<object> a) {
        string r;
        try { r = Convert.ToString(a(), System.Globalization.CultureInfo.InvariantCulture); } catch (Exception e) { var x = e; while (x.InnerException != null && (x is System.Reflection.TargetInvocationException || x is TypeInitializationException)) x = x.InnerException; r = "EXC " + x.GetType().Name + ": " + x.Message.Split('\n')[0]; }
        Console.WriteLine(id + "\t" + (r ?? "null")); Console.Out.Flush();
    }
    static Image<Rgba32> Make(int w, int h, int seed) { var img = new Image<Rgba32>(w, h); var r = new Random(seed); for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) img[x, y] = new Rgba32((byte)((x * 255 / w + r.Next(20)) & 255), (byte)((y * 255 / h + r.Next(20)) & 255), (byte)(((x + y) * 3 + r.Next(30)) & 255), 255); return img; }
    static string Raw(Image<Rgba32> img) { var px = new Rgba32[img.Width * img.Height]; for (int y = 0; y < img.Height; y++) for (int x = 0; x < img.Width; x++) px[y * img.Width + x] = img[x, y]; var b = new byte[px.Length * 4]; for (int i = 0; i < px.Length; i++) { b[i * 4] = px[i].R; b[i * 4 + 1] = px[i].G; b[i * 4 + 2] = px[i].B; b[i * 4 + 3] = px[i].A; } return Sha(b); }
    static string Enc(Image<Rgba32> img, string fmt) { var ms = new MemoryStream(); switch (fmt) { case "gif": img.SaveAsGif(ms); break; case "png": img.SaveAsPng(ms); break; case "jpg": img.SaveAsJpeg(ms); break; case "bmp": img.SaveAsBmp(ms); break; } return Sha(ms.ToArray()); }
    static void Op(string id, Action<IImageProcessingContext> op) { T(id, () => { using (var img = Make(64, 48, 7)) { img.Mutate(op); return Raw(img) + " " + img.Width + "x" + img.Height; } }); }
    static void Main() {
        T("vector.accel", () => Vector.IsHardwareAccelerated + " " + Vector<float>.Count);
        T("vector4.ops", () => { var a = new Vector4(1.5f, 2.25f, -3.125f, 4); var b = new Vector4(0.1f, 0.2f, 0.3f, 0.4f); return (a * b + Vector4.Clamp(a, Vector4.Zero, Vector4.One) - Vector4.Normalize(a)).ToString("R") + " " + Vector4.Dot(a, b).ToString("R") + " " + Vector4.Lerp(a, b, 0.3f).ToString("R") + " " + Vector4.SquareRoot(Vector4.Abs(a)).ToString("R") + " " + Vector4.Transform(a, Matrix4x4.CreateRotationZ(0.3f)).ToString("R"); });
        T("vector.generic", () => { var a = new float[16]; for (int i = 0; i < 16; i++) a[i] = i * 1.1f; var v = new Vector<float>(a); return (v * v + v / new Vector<float>(3f)).ToString() + " " + Vector.Dot(v, v).ToString("R") + " " + Vector.SquareRoot(v).ToString(); });
        T("vector.convert", () => { var f = new Vector<float>(new float[] { 1.5f, 2.5f, -1.5f, 0.49f, 255.6f, 300f, -2f, 0f }); return Vector.ConvertToInt32(f).ToString() + " " + Vector.Min(f, new Vector<float>(2f)).ToString(); });
        T("rgba.convert", () => { var p = new Rgba32(10, 200, 30, 255); var v = p.ToVector4(); var q = default(Rgba32); q.FromVector4(new Vector4(0.333f, 0.5f, 1.2f, -0.1f)); var c = default(Bgra32); c.FromRgba32(p); return v.ToString("R") + " " + q + " " + c; });
        T("rgb.float.convert", () => { var res = new List<string>(); var r = new Random(3); for (int i = 0; i < 20; i++) { var v = new Vector4((float)r.NextDouble() * 1.4f - 0.2f, (float)r.NextDouble(), (float)r.NextDouble(), 1); var p = default(Rgba32); p.FromVector4(v); res.Add(p.R + "." + p.G + "." + p.B); } return string.Join(",", res); });
        T("colorspace", () => { var cv = new ColorSpaceConverter(); var rgb = new Rgb(0.2f, 0.6f, 0.9f); var lab = cv.ToCieLab(ref rgb); var hsv = cv.ToHsv(ref rgb); var ycc = cv.ToYCbCr(ref rgb); return lab.ToString() + hsv + ycc + cv.ToRgb(ref lab); });
        T("raw.make", () => { using (var i = Make(64, 48, 7)) return Raw(i); });
        foreach (var f in new[] { "png", "jpg", "bmp", "gif" }) { string ff = f; T("encode." + f, () => { using (var i = Make(64, 48, 7)) return Enc(i, ff); }); }
        T("encode.gif.small", () => { using (var i = Make(8, 8, 1)) return Enc(i, "gif"); });
        T("encode.gif.flat", () => { using (var i = new Image<Rgba32>(32, 32, new Rgba32(10, 20, 30))) return Enc(i, "gif"); });
        T("encode.gif.two", () => { using (var i = new Image<Rgba32>(32, 32, new Rgba32(10, 20, 30))) { for (int x = 0; x < 16; x++) for (int y = 0; y < 32; y++) i[x, y] = new Rgba32(200, 100, 50); return Enc(i, "gif"); } });
        T("quant.octree", () => { using (var i = Make(64, 48, 7)) { i.Mutate(c => c.Quantize(new OctreeQuantizer())); return Raw(i); } });
        T("quant.wu", () => { using (var i = Make(64, 48, 7)) { i.Mutate(c => c.Quantize(new WuQuantizer())); return Raw(i); } });
        T("quant.websafe", () => { using (var i = Make(64, 48, 7)) { i.Mutate(c => c.Quantize(new WebSafePaletteQuantizer())); return Raw(i); } });
        T("quant.werner", () => { using (var i = Make(64, 48, 7)) { i.Mutate(c => c.Quantize(new WernerPaletteQuantizer())); return Raw(i); } });
        T("quant.octree16", () => { using (var i = Make(64, 48, 7)) { i.Mutate(c => c.Quantize(new OctreeQuantizer(new QuantizerOptions { MaxColors = 16 }))); return Raw(i); } });
        T("quant.octree.nodither", () => { using (var i = Make(64, 48, 7)) { i.Mutate(c => c.Quantize(new OctreeQuantizer(new QuantizerOptions { Dither = null }))); return Raw(i); } });
        T("quant.wu.nodither", () => { using (var i = Make(64, 48, 7)) { i.Mutate(c => c.Quantize(new WuQuantizer(new QuantizerOptions { Dither = null }))); return Raw(i); } });
        T("dither.ordered", () => { using (var i = Make(64, 48, 7)) { i.Mutate(c => c.Dither(KnownDitherings.Bayer4x4)); return Raw(i); } });
        T("dither.error", () => { using (var i = Make(64, 48, 7)) { i.Mutate(c => c.Dither(KnownDitherings.FloydSteinberg)); return Raw(i); } });
        Op("resize.bicubic", c => c.Resize(40, 30));
        Op("resize.nearest", c => c.Resize(new ResizeOptions { Size = new Size(100, 80), Sampler = KnownResamplers.NearestNeighbor }));
        Op("resize.lanczos3", c => c.Resize(new ResizeOptions { Size = new Size(33, 21), Sampler = KnownResamplers.Lanczos3 }));
        Op("resize.triangle", c => c.Resize(new ResizeOptions { Size = new Size(90, 70), Sampler = KnownResamplers.Triangle }));
        Op("resize.pad", c => c.Resize(new ResizeOptions { Size = new Size(50, 50), Mode = ResizeMode.Pad }));
        Op("blur.gauss", c => c.GaussianBlur(2.2f));
        Op("blur.box", c => c.BoxBlur(3));
        Op("sharpen", c => c.GaussianSharpen(1.5f));
        Op("rotate33", c => c.Rotate(33f));
        Op("rotate90", c => c.Rotate(RotateMode.Rotate90));
        Op("skew", c => c.Skew(10, 20));
        Op("flip", c => c.Flip(FlipMode.Vertical));
        Op("crop", c => c.Crop(30, 20));
        Op("grayscale", c => c.Grayscale());
        Op("sepia", c => c.Sepia());
        Op("invert", c => c.Invert());
        Op("brightness", c => c.Brightness(1.3f));
        Op("contrast", c => c.Contrast(0.7f));
        Op("saturate", c => c.Saturate(1.8f));
        Op("hue", c => c.Hue(45f));
        Op("opacity", c => c.Opacity(0.5f));
        Op("polaroid", c => c.Polaroid());
        Op("kodachrome", c => c.Kodachrome());
        Op("lomograph", c => c.Lomograph());
        Op("vignette", c => c.Vignette());
        Op("glow", c => c.Glow());
        Op("pixelate", c => c.Pixelate(4));
        Op("oilpaint", c => c.OilPaint());
        Op("edge", c => c.DetectEdges());
        Op("edge.kirsch", c => c.DetectEdges(KnownEdgeDetectorKernels.Kirsch));
        Op("histeq", c => c.HistogramEqualization());
        Op("binarize", c => c.BinaryThreshold(0.5f));
        Op("adaptive", c => c.AdaptiveThreshold());
        Op("entropycrop", c => c.EntropyCrop());
        Op("bgcolor", c => c.BackgroundColor(Color.Red));
        Op("colorblind", c => c.ColorBlindness(ColorBlindnessMode.Deuteranopia));
    }
}
