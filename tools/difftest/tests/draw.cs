using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Text;
using System.Windows.Forms;

// One PNG per case (draw_<name>.png) so a pixel difference points at one primitive; numeric results go to draw.txt.
static class Draw
{
    static readonly StringBuilder Log = new StringBuilder();

    static void Case(string name, int w, int h, Action<Graphics> body, SmoothingMode sm = SmoothingMode.AntiAlias)
    {
        try
        {
            using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.White);
                    g.SmoothingMode = sm;
                    body(g);
                }
                bmp.Save("draw_" + name + ".png", ImageFormat.Png);
            }
        }
        catch (Exception e) { Log.Append(name).Append("\tTHROW ").Append(e.GetType().FullName).Append('\n'); }
    }

    static void Val(string id, Func<object> f)
    {
        string r;
        try { object o = f(); r = o == null ? "null" : o.ToString(); } catch (Exception e) { r = "THROW " + e.GetType().FullName; }
        Log.Append(id).Append('\t').Append(r.Replace("\r", "\\r").Replace("\n", "\\n")).Append('\n');
    }

    static Bitmap Checker(int n)
    {
        var b = new Bitmap(n, n);
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) b.SetPixel(x, y, ((x / 4 + y / 4) & 1) == 0 ? Color.Crimson : Color.RoyalBlue);
        return b;
    }

    static void Main()
    {
        foreach (var dash in new[] { DashStyle.Solid, DashStyle.Dash, DashStyle.Dot, DashStyle.DashDot, DashStyle.DashDotDot })
            foreach (float w in new[] { 1f, 2.5f })
            {
                var d = dash; var ww = w;
                Case("pen_" + d + "_" + ww, 120, 60, g => { using (var p = new Pen(Color.Black, ww) { DashStyle = d }) { g.DrawLine(p, 5, 10, 110, 10); g.DrawRectangle(p, 10, 20, 90, 30); g.DrawLine(p, 5, 55, 115, 25); } });
            }
        foreach (var cap in new[] { LineCap.Flat, LineCap.Round, LineCap.Square, LineCap.Triangle, LineCap.ArrowAnchor, LineCap.DiamondAnchor, LineCap.RoundAnchor, LineCap.SquareAnchor })
        {
            var c = cap;
            Case("cap_" + c, 80, 40, g => { using (var p = new Pen(Color.DarkGreen, 6f) { StartCap = c, EndCap = c }) g.DrawLine(p, 15, 20, 65, 20); });
        }
        foreach (var join in new[] { LineJoin.Miter, LineJoin.Bevel, LineJoin.Round, LineJoin.MiterClipped })
        {
            var j = join;
            Case("join_" + j, 90, 70, g => { using (var p = new Pen(Color.Maroon, 8f) { LineJoin = j }) g.DrawLines(p, new[] { new Point(10, 60), new Point(40, 10), new Point(75, 60) }); });
        }
        Case("pen_align_inset", 100, 60, g => { using (var p = new Pen(Color.Black, 8f) { Alignment = PenAlignment.Inset }) g.DrawRectangle(p, 10, 10, 70, 40); });
        Case("pen_compound", 100, 60, g => { using (var p = new Pen(Color.Black, 10f) { CompoundArray = new[] { 0f, 0.2f, 0.4f, 0.6f, 0.8f, 1f } }) g.DrawLine(p, 10, 30, 90, 30); });
        Case("pen_custom_dash", 120, 40, g => { using (var p = new Pen(Color.Black, 3f) { DashPattern = new[] { 4f, 1f, 1f, 1f } }) g.DrawLine(p, 5, 20, 115, 20); });
        Case("pen_alpha", 100, 60, g => { using (var p = new Pen(Color.FromArgb(100, 255, 0, 0), 12f)) { g.DrawLine(p, 10, 10, 90, 50); g.DrawLine(p, 10, 50, 90, 10); } });
        foreach (SmoothingMode sm in new[] { SmoothingMode.None, SmoothingMode.HighSpeed, SmoothingMode.HighQuality, SmoothingMode.AntiAlias })
        {
            var s = sm;
            Case("smooth_" + s, 140, 100, g => { using (var p = new Pen(Color.Black)) { g.DrawEllipse(p, 5, 5, 60, 40); g.DrawLine(p, 5, 60, 130, 90); g.DrawArc(p, 70, 5, 60, 60, 20, 200); g.FillPolygon(Brushes.Orange, new[] { new Point(20, 95), new Point(50, 55), new Point(60, 95) }); } }, s);
        }
        foreach (PixelOffsetMode po in new[] { PixelOffsetMode.None, PixelOffsetMode.Half, PixelOffsetMode.HighQuality })
        {
            var o = po;
            Case("pixoff_" + o, 80, 60, g => { g.PixelOffsetMode = o; g.FillEllipse(Brushes.Black, 10, 10, 30, 30); g.DrawRectangle(Pens.Red, 45.5f, 10.5f, 20, 20); }, SmoothingMode.AntiAlias);
        }

        foreach (HatchStyle hs in Enum.GetValues(typeof(HatchStyle)))
        {
            var h = hs;
            Val("enum.name.hatch." + (int)h, () => h.ToString());
            Case("hatch_" + (int)h, 48, 48, g => { using (var b = new HatchBrush(h, Color.Black, Color.White)) g.FillRectangle(b, 0, 0, 48, 48); });
        }
        Case("grad_linear_h", 120, 40, g => { using (var b = new LinearGradientBrush(new Rectangle(0, 0, 120, 40), Color.Red, Color.Yellow, LinearGradientMode.Horizontal)) g.FillRectangle(b, 0, 0, 120, 40); });
        Case("grad_linear_diag", 120, 80, g => { using (var b = new LinearGradientBrush(new Rectangle(0, 0, 120, 80), Color.Navy, Color.Cyan, LinearGradientMode.ForwardDiagonal)) g.FillRectangle(b, 0, 0, 120, 80); });
        Case("grad_blend", 120, 40, g => { using (var b = new LinearGradientBrush(new Rectangle(0, 0, 120, 40), Color.Red, Color.Blue, 0f)) { b.InterpolationColors = new ColorBlend { Colors = new[] { Color.Red, Color.Lime, Color.Blue }, Positions = new[] { 0f, 0.3f, 1f } }; g.FillRectangle(b, 0, 0, 120, 40); } });
        Case("grad_gamma", 120, 40, g => { using (var b = new LinearGradientBrush(new Rectangle(0, 0, 120, 40), Color.Black, Color.White, 0f) { GammaCorrection = true }) g.FillRectangle(b, 0, 0, 120, 40); });
        Case("grad_wrap_tileflipx", 120, 40, g => { using (var b = new LinearGradientBrush(new Rectangle(0, 0, 30, 40), Color.Black, Color.White, 0f) { WrapMode = WrapMode.TileFlipX }) g.FillRectangle(b, 0, 0, 120, 40); });
        Case("grad_path", 100, 100, g =>
        {
            using (var gp = new GraphicsPath()) { gp.AddEllipse(10, 10, 80, 80); using (var b = new PathGradientBrush(gp) { CenterColor = Color.White, SurroundColors = new[] { Color.Blue } }) g.FillPath(b, gp); }
        });
        Case("grad_path_star", 100, 100, g =>
        {
            using (var b = new PathGradientBrush(new[] { new PointF(50, 5), new PointF(60, 40), new PointF(95, 40), new PointF(65, 60), new PointF(80, 95), new PointF(50, 72), new PointF(20, 95), new PointF(35, 60), new PointF(5, 40), new PointF(40, 40) })
            { CenterColor = Color.Yellow, SurroundColors = new[] { Color.Red, Color.Green, Color.Blue } }) g.FillRectangle(b, 0, 0, 100, 100);
        });
        foreach (WrapMode wm in new[] { WrapMode.Tile, WrapMode.TileFlipX, WrapMode.TileFlipXY, WrapMode.Clamp })
        {
            var w = wm;
            Case("texture_" + w, 100, 60, g => { using (var bmp = Checker(16)) using (var b = new TextureBrush(bmp, w)) { g.TranslateTransform(5, 5); g.FillRectangle(b, 0, 0, 90, 50); } });
        }
        Case("solid_alpha", 100, 60, g => { g.FillRectangle(Brushes.Blue, 10, 10, 50, 40); using (var b = new SolidBrush(Color.FromArgb(128, 255, 0, 0))) g.FillRectangle(b, 35, 20, 50, 30); });
        foreach (FillMode fm in new[] { FillMode.Alternate, FillMode.Winding })
        {
            var f = fm;
            Case("fillmode_" + f, 100, 100, g => g.FillPolygon(Brushes.Teal, new[] { new Point(50, 5), new Point(80, 95), new Point(10, 35), new Point(90, 35), new Point(20, 95) }, f));
        }

        Case("curve_closed", 120, 100, g => { var pts = new[] { new Point(10, 50), new Point(40, 10), new Point(80, 90), new Point(110, 30) }; g.FillClosedCurve(Brushes.LightGreen, pts); g.DrawClosedCurve(Pens.DarkGreen, pts, 0.8f, FillMode.Alternate); });
        Case("curve_open", 120, 100, g => { g.DrawCurve(Pens.Black, new[] { new Point(10, 50), new Point(40, 10), new Point(80, 90), new Point(110, 30) }, 1.2f); });
        Case("beziers", 130, 100, g => { g.DrawBeziers(Pens.Purple, new[] { new Point(5, 90), new Point(30, 0), new Point(60, 100), new Point(90, 10), new Point(100, 60), new Point(125, 70), new Point(120, 40) }); });
        Case("pie_arc", 120, 100, g => { g.FillPie(Brushes.Gold, 5, 5, 100, 80, 20, 250); g.DrawPie(Pens.Black, 5, 5, 100, 80, 20, 250); g.DrawArc(Pens.Red, 15, 15, 80, 60, 200, 120); });
        Case("round_rect_path", 120, 70, g =>
        {
            using (var gp = new GraphicsPath())
            {
                gp.AddArc(5, 5, 30, 30, 180, 90); gp.AddArc(85, 5, 30, 30, 270, 90); gp.AddArc(85, 35, 30, 30, 0, 90); gp.AddArc(5, 35, 30, 30, 90, 90); gp.CloseFigure();
                g.FillPath(Brushes.LightSteelBlue, gp); g.DrawPath(Pens.Navy, gp);
            }
        });
        Case("path_text", 200, 60, g => { using (var gp = new GraphicsPath()) { gp.AddString("Path ABC", new FontFamily("Arial"), (int)FontStyle.Bold, 32f, new PointF(5, 5), StringFormat.GenericDefault); g.FillPath(Brushes.DarkBlue, gp); g.DrawPath(Pens.Orange, gp); } });
        Case("path_widen_warp", 140, 80, g =>
        {
            using (var gp = new GraphicsPath()) using (var p = new Pen(Color.Black, 6f))
            {
                gp.AddLine(10, 60, 70, 10); gp.AddLine(70, 10, 130, 60);
                gp.Widen(p); g.FillPath(Brushes.SlateGray, gp);
                Val("path.widen.bounds", () => gp.GetBounds());
                Val("path.widen.points", () => gp.PointCount);
            }
        });
        Case("path_flatten", 120, 80, g => { using (var gp = new GraphicsPath()) { gp.AddEllipse(10, 10, 100, 60); gp.Flatten(null, 8f); g.DrawPath(Pens.Black, gp); Val("path.flatten.count", () => gp.PointCount); } });
        Case("path_marker_warp", 120, 80, g =>
        {
            using (var gp = new GraphicsPath())
            {
                gp.AddRectangle(new Rectangle(10, 10, 60, 40));
                gp.Warp(new[] { new PointF(20, 10), new PointF(110, 20), new PointF(10, 70), new PointF(100, 60) }, new RectangleF(10, 10, 60, 40));
                g.FillPath(Brushes.Coral, gp);
            }
        });

        Case("clip_region_union", 120, 80, g =>
        {
            using (var r = new Region(new Rectangle(10, 10, 60, 40))) { r.Union(new Rectangle(40, 30, 60, 40)); g.SetClip(r, CombineMode.Replace); g.FillRectangle(Brushes.Red, 0, 0, 120, 80); }
        });
        Case("clip_xor_exclude", 120, 80, g =>
        {
            using (var gp = new GraphicsPath()) { gp.AddEllipse(10, 10, 100, 60); g.SetClip(gp); g.ExcludeClip(new Rectangle(40, 20, 40, 40)); g.FillRectangle(Brushes.Green, 0, 0, 120, 80); }
        });
        Case("clip_intersect_transform", 120, 80, g => { g.SetClip(new Rectangle(10, 10, 80, 50)); g.RotateTransform(20); g.IntersectClip(new Rectangle(20, 0, 60, 60)); g.FillRectangle(Brushes.Magenta, -20, -20, 200, 200); });
        Val("region.bounds", () => { using (var r = new Region(new Rectangle(1, 2, 30, 40))) { r.Xor(new Rectangle(10, 10, 50, 50)); return r.GetBounds(Graphics.FromImage(new Bitmap(1, 1))); } });
        Val("region.scans", () => { using (var r = new Region(new Rectangle(1, 2, 30, 40))) { r.Exclude(new Rectangle(10, 10, 10, 10)); var s = r.GetRegionScans(new Matrix()); return s.Length + ":" + string.Join(",", Array.ConvertAll(s, x => x.ToString())); } });
        Val("region.visible", () => { using (var r = new Region(new Rectangle(0, 0, 10, 10))) return r.IsVisible(5, 5) + "," + r.IsVisible(10, 10) + "," + r.IsEmpty(Graphics.FromImage(new Bitmap(1, 1))); });

        Case("xform_rotate_scale", 120, 90, g => { g.TranslateTransform(60, 45); g.RotateTransform(30); g.ScaleTransform(1.5f, 0.7f); g.FillRectangle(Brushes.OrangeRed, -30, -20, 60, 40); g.DrawRectangle(Pens.Black, -30, -20, 60, 40); });
        Case("xform_matrix_shear", 120, 90, g => { using (var m = new Matrix(1, 0.4f, 0.3f, 1, 10, 5)) { g.Transform = m; g.DrawRectangle(Pens.Black, 10, 10, 60, 40); g.FillEllipse(Brushes.SkyBlue, 20, 20, 40, 20); } });
        Case("xform_page_unit_mm", 120, 90, g => { g.PageUnit = GraphicsUnit.Millimeter; g.PageScale = 0.5f; using (var p = new Pen(Color.Black, 0.2f)) g.DrawRectangle(p, 5, 5, 30, 20); });
        Case("xform_page_unit_pt", 120, 90, g => { g.PageUnit = GraphicsUnit.Point; using (var p = new Pen(Color.Black, 1f)) g.DrawRectangle(p, 5, 5, 40, 30); });
        Val("matrix.invert", () => { var m = new Matrix(2, 1, 1, 3, 5, 6); m.Invert(); return string.Join(",", Array.ConvertAll(m.Elements, e => e.ToString("F4"))); });
        Val("matrix.transform", () => { var m = new Matrix(); m.Rotate(33); m.Scale(2, 3, MatrixOrder.Append); var p = new[] { new PointF(1, 2) }; m.TransformPoints(p); return p[0].X.ToString("F3") + "," + p[0].Y.ToString("F3"); });
        Val("path.contains", () => { using (var gp = new GraphicsPath()) { gp.AddEllipse(0, 0, 40, 20); return gp.IsVisible(20, 10) + "," + gp.IsVisible(1, 1) + "," + gp.IsOutlineVisible(0, 10, Pens.Black) + "," + gp.GetBounds(); } });
        Val("path.bounds_pen", () => { using (var gp = new GraphicsPath()) using (var p = new Pen(Color.Black, 10f)) { gp.AddLine(0, 0, 50, 0); return gp.GetBounds(null, p); } });

        foreach (InterpolationMode im in new[] { InterpolationMode.NearestNeighbor, InterpolationMode.Bilinear, InterpolationMode.HighQualityBilinear, InterpolationMode.Bicubic, InterpolationMode.HighQualityBicubic, InterpolationMode.Low, InterpolationMode.High })
        {
            var i = im;
            Case("interp_up_" + i, 100, 100, g => { using (var bmp = Checker(12)) { g.InterpolationMode = i; g.DrawImage(bmp, new Rectangle(5, 5, 90, 90)); } });
            Case("interp_down_" + i, 40, 40, g => { using (var bmp = Checker(100)) { g.InterpolationMode = i; g.DrawImage(bmp, new Rectangle(5, 5, 30, 30)); } });
        }
        Case("image_rotated", 120, 120, g => { using (var bmp = Checker(32)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(bmp, new[] { new Point(60, 5), new Point(115, 40), new Point(25, 60) }); } });
        Case("image_srcrect", 100, 60, g => { using (var bmp = Checker(32)) g.DrawImage(bmp, new Rectangle(5, 5, 80, 40), 4, 4, 20, 14, GraphicsUnit.Pixel); });
        Case("image_colormatrix_gray", 80, 80, g =>
        {
            using (var bmp = Checker(32)) using (var ia = new ImageAttributes())
            {
                ia.SetColorMatrix(new ColorMatrix(new[] { new[] { .3f, .3f, .3f, 0, 0 }, new[] { .59f, .59f, .59f, 0, 0 }, new[] { .11f, .11f, .11f, 0, 0 }, new[] { 0f, 0, 0, 1, 0 }, new[] { 0f, 0, 0, 0, 1 } }));
                g.DrawImage(bmp, new Rectangle(10, 10, 60, 60), 0, 0, 32, 32, GraphicsUnit.Pixel, ia);
            }
        });
        Case("image_colormatrix_alpha", 80, 80, g =>
        {
            g.FillRectangle(Brushes.Yellow, 0, 0, 80, 40);
            using (var bmp = Checker(32)) using (var ia = new ImageAttributes())
            {
                var cm = new ColorMatrix { Matrix33 = 0.5f }; ia.SetColorMatrix(cm, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                g.DrawImage(bmp, new Rectangle(10, 10, 60, 60), 0, 0, 32, 32, GraphicsUnit.Pixel, ia);
            }
        });
        Case("image_colorkey_gamma", 80, 80, g =>
        {
            using (var bmp = Checker(32)) using (var ia = new ImageAttributes())
            {
                ia.SetColorKey(Color.Crimson, Color.Crimson); ia.SetGamma(2.2f);
                g.DrawImage(bmp, new Rectangle(10, 10, 60, 60), 0, 0, 32, 32, GraphicsUnit.Pixel, ia);
            }
        });
        Case("image_remap_wrap", 100, 60, g =>
        {
            using (var bmp = Checker(16)) using (var ia = new ImageAttributes())
            {
                ia.SetRemapTable(new[] { new ColorMap { OldColor = Color.Crimson, NewColor = Color.Lime } }); ia.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(bmp, new Rectangle(5, 5, 90, 50), 0, 0, 16, 16, GraphicsUnit.Pixel, ia);
            }
        });
        Case("image_icon", 80, 50, g => { g.DrawIcon(SystemIcons.Information, 5, 5); g.DrawIcon(SystemIcons.Error, new Rectangle(40, 5, 16, 16)); g.DrawIconUnstretched(SystemIcons.Warning, new Rectangle(60, 5, 32, 32)); });
        Case("image_imagelist", 100, 40, g =>
        {
            using (var il = new ImageList { ImageSize = new Size(16, 16), ColorDepth = ColorDepth.Depth32Bit }) using (var bmp = Checker(16)) { il.Images.Add(bmp); il.Draw(g, 5, 5, 0); il.Draw(g, 30, 5, 32, 32, 0); }
        });
        foreach (CompositingMode cmode in new[] { CompositingMode.SourceOver, CompositingMode.SourceCopy })
        {
            var cm = cmode;
            Case("compositing_" + cm, 100, 60, g => { g.FillRectangle(Brushes.Blue, 0, 0, 100, 60); g.CompositingMode = cm; using (var b = new SolidBrush(Color.FromArgb(100, Color.Red))) g.FillEllipse(b, 20, 10, 60, 40); });
        }
        foreach (CompositingQuality cq in new[] { CompositingQuality.HighSpeed, CompositingQuality.HighQuality, CompositingQuality.GammaCorrected, CompositingQuality.AssumeLinear })
        {
            var c = cq;
            Case("compquality_" + c, 100, 40, g => { g.CompositingQuality = c; using (var b = new SolidBrush(Color.FromArgb(128, Color.Red))) g.FillRectangle(b, 10, 5, 50, 30); using (var b = new SolidBrush(Color.FromArgb(128, Color.Blue))) g.FillRectangle(b, 35, 10, 50, 25); });
        }

        foreach (TextRenderingHint th in Enum.GetValues(typeof(TextRenderingHint)))
        {
            var t = th;
            Case("text_hint_" + (int)t, 220, 60, g => { g.TextRenderingHint = t; using (var f = new Font("Segoe UI", 11f)) { g.DrawString("Hello, World! gjpqy 0123 zażółć", f, Brushes.Black, 3, 3); } using (var f = new Font("Arial", 9f)) g.DrawString("small Arial text ffi fl", f, Brushes.Black, 3, 30); });
        }
        foreach (string fam in new[] { "Arial", "Times New Roman", "Courier New", "Verdana", "Tahoma", "Segoe UI", "Consolas", "Georgia", "Comic Sans MS", "Calibri", "Microsoft Sans Serif", "Lucida Console", "Trebuchet MS", "Impact", "Symbol", "Wingdings" })
        {
            var ff = fam;
            Case("font_" + ff.Replace(' ', '_'), 260, 70, g =>
            {
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                using (var f = new Font(ff, 12f)) g.DrawString("The quick brown fox 0123", f, Brushes.Black, 3, 3);
                using (var f = new Font(ff, 12f, FontStyle.Bold | FontStyle.Italic)) g.DrawString("Bold Italic jumps", f, Brushes.Black, 3, 25);
                using (var f = new Font(ff, 10f, FontStyle.Underline | FontStyle.Strikeout)) g.DrawString("Underline Strike", f, Brushes.Black, 3, 47);
            });
            Val("fontmetrics." + ff, () => { using (var f = new Font(ff, 12f)) using (var g = Graphics.FromHwnd(IntPtr.Zero)) return f.Name + "|" + f.GetHeight(96f).ToString("F3") + "|" + f.FontFamily.GetEmHeight(FontStyle.Regular) + "|" + f.FontFamily.GetCellAscent(FontStyle.Regular) + "|" + f.FontFamily.GetCellDescent(FontStyle.Regular) + "|" + f.FontFamily.GetLineSpacing(FontStyle.Regular) + "|" + g.MeasureString("The quick brown fox", f) + "|" + TextRenderer.MeasureText("The quick brown fox", f); });
        }
        foreach (float size in new[] { 6f, 8f, 9f, 10.5f, 14f, 24f, 48f })
        {
            var sz = size;
            Case("fontsize_" + sz, 260, (int)(sz * 2.2f) + 8, g => { g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit; using (var f = new Font("Arial", sz)) g.DrawString("Sphinx of black quartz", f, Brushes.Black, 2, 2); });
        }
        foreach (StringAlignment al in new[] { StringAlignment.Near, StringAlignment.Center, StringAlignment.Far })
        {
            var a = al;
            Case("strfmt_align_" + a, 160, 70, g =>
            {
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                using (var f = new Font("Arial", 10f)) using (var sf = new StringFormat { Alignment = a, LineAlignment = a })
                { g.DrawRectangle(Pens.Gray, 10, 10, 140, 50); g.DrawString("Aligned\ntext here", f, Brushes.Black, new RectangleF(10, 10, 140, 50), sf); }
            });
        }
        foreach (StringTrimming tr in new[] { StringTrimming.None, StringTrimming.Character, StringTrimming.Word, StringTrimming.EllipsisCharacter, StringTrimming.EllipsisWord, StringTrimming.EllipsisPath })
        {
            var t = tr;
            Case("strfmt_trim_" + t, 120, 50, g =>
            {
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                using (var f = new Font("Arial", 10f)) using (var sf = new StringFormat { Trimming = t, FormatFlags = StringFormatFlags.NoWrap })
                    g.DrawString("C:\\Some\\Long\\Path\\file name.txt", f, Brushes.Black, new RectangleF(5, 5, 100, 30), sf);
            });
        }
        Case("strfmt_vertical_rtl", 120, 120, g =>
        {
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using (var f = new Font("Arial", 11f)) { using (var sf = new StringFormat { FormatFlags = StringFormatFlags.DirectionVertical }) g.DrawString("Vertical", f, Brushes.Black, 5, 5, sf); using (var sf = new StringFormat { FormatFlags = StringFormatFlags.DirectionRightToLeft }) g.DrawString("RTL text", f, Brushes.Black, new RectangleF(30, 5, 85, 30), sf); }
        });
        Case("strfmt_tabs_hotkey", 200, 60, g =>
        {
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using (var f = new Font("Arial", 10f)) using (var sf = new StringFormat { HotkeyPrefix = HotkeyPrefix.Show }) { sf.SetTabStops(0, new[] { 40f, 40f }); g.DrawString("&File\tA\tB", f, Brushes.Black, 5, 5, sf); }
        });
        Case("text_unicode_mix", 260, 60, g => { g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; using (var f = new Font("Segoe UI", 12f)) g.DrawString("Ωμέγα \u4e2d\u6587 \u0627\u0644\u0639\u0631\u0628\u064a\u0629 \u05e2\u05d1\u05e8\u05d9\u05ea \u00e9\u00e8 \u2603", f, Brushes.Black, 3, 3); });
        Case("text_alpha_brush", 140, 50, g => { g.TextRenderingHint = TextRenderingHint.AntiAlias; using (var f = new Font("Arial", 20f, FontStyle.Bold)) using (var b = new SolidBrush(Color.FromArgb(120, Color.Red))) g.DrawString("Alpha", f, b, 5, 5); });
        Case("text_gradient_brush", 180, 50, g => { g.TextRenderingHint = TextRenderingHint.AntiAlias; using (var f = new Font("Arial", 22f, FontStyle.Bold)) using (var b = new LinearGradientBrush(new Rectangle(0, 0, 180, 50), Color.Red, Color.Blue, 0f)) g.DrawString("Gradient", f, b, 5, 5); });
        Case("text_rotated", 120, 120, g => { g.TextRenderingHint = TextRenderingHint.AntiAlias; g.TranslateTransform(60, 60); using (var f = new Font("Arial", 14f)) for (int a = 0; a < 360; a += 60) { g.ResetTransform(); g.TranslateTransform(60, 60); g.RotateTransform(a); g.DrawString("rot", f, Brushes.Black, 8, -8); } });
        Case("text_renderer_gdi", 260, 90, g =>
        {
            using (var f = new Font("Segoe UI", 10f))
            {
                TextRenderer.DrawText(g, "TextRenderer plain", f, new Point(3, 3), Color.Black);
                TextRenderer.DrawText(g, "Centered in rect", f, new Rectangle(3, 25, 250, 25), Color.DarkRed, Color.LightYellow, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g, "A long text that must be end-ellipsised somewhere", f, new Rectangle(3, 55, 150, 20), Color.Black, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        });
        Val("measure.string_format", () => { using (var g = Graphics.FromHwnd(IntPtr.Zero)) using (var f = new Font("Arial", 10f)) return g.MeasureString("one two three four five", f, 60) + "|" + g.MeasureString("one two three four five", f, 60, StringFormat.GenericTypographic) + "|" + Meas(g, f); });
        Val("measure.char_ranges", () => { using (var g = Graphics.FromHwnd(IntPtr.Zero)) using (var f = new Font("Arial", 10f)) using (var sf = new StringFormat()) { sf.SetMeasurableCharacterRanges(new[] { new CharacterRange(0, 3), new CharacterRange(4, 3) }); var rs = g.MeasureCharacterRanges("abc def", f, new RectangleF(0, 0, 200, 50), sf); return rs.Length + ":" + rs[0].GetBounds(g) + rs[1].GetBounds(g); } });
        Val("measure.textrenderer_flags", () => { using (var f = new Font("Segoe UI", 9f)) return TextRenderer.MeasureText("Hello world, wrapping test", f, new Size(70, 0), TextFormatFlags.WordBreak) + "|" + TextRenderer.MeasureText("Hello", f, Size.Empty, TextFormatFlags.NoPadding) + "|" + TextRenderer.MeasureText("&Hello", f, Size.Empty, TextFormatFlags.NoPrefix); });
        Val("graphics.dpi", () => { using (var bmp = new Bitmap(10, 10)) using (var g = Graphics.FromImage(bmp)) return g.DpiX + "," + g.DpiY + "," + bmp.HorizontalResolution; });
        Val("fontfamily.generics", () => FontFamily.GenericSansSerif.Name + "|" + FontFamily.GenericSerif.Name + "|" + FontFamily.GenericMonospace.Name);
        Val("fontfamily.count", () => FontFamily.Families.Length > 20);
        Val("font.fromhfont", () => { using (var f = new Font("Arial", 11f, FontStyle.Bold)) { var lf = new LOGFONT(); f.ToLogFont(lf); return lf.lfHeight + "," + lf.lfWeight + "," + lf.lfFaceName; } });
        Val("color.known", () => Color.FromKnownColor(KnownColor.ActiveCaption).ToArgb().ToString("x8") + Color.FromName("CornflowerBlue").ToArgb().ToString("x8") + SystemColors.GradientActiveCaption.ToArgb().ToString("x8") + SystemColors.MenuHighlight.ToArgb().ToString("x8"));
        Val("color.hsb", () => { var c = Color.FromArgb(200, 100, 50); return c.GetHue().ToString("F3") + "," + c.GetSaturation().ToString("F3") + "," + c.GetBrightness().ToString("F3"); });

        Case("bitmap_setpixel_lockbits", 60, 60, g =>
        {
            using (var bmp = new Bitmap(40, 40, PixelFormat.Format24bppRgb))
            {
                BitmapData d = bmp.LockBits(new Rectangle(0, 0, 40, 40), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
                var row = new byte[d.Stride];
                for (int y = 0; y < 40; y++) { for (int x = 0; x < 40; x++) { row[x * 3] = (byte)(x * 6); row[x * 3 + 1] = (byte)(y * 6); row[x * 3 + 2] = 128; } System.Runtime.InteropServices.Marshal.Copy(row, 0, d.Scan0 + y * d.Stride, d.Stride); }
                bmp.UnlockBits(d); g.DrawImageUnscaled(bmp, 10, 10);
                Val("bitmap.stride24", () => d.Stride);
            }
        });
        foreach (PixelFormat pf in new[] { PixelFormat.Format16bppRgb565, PixelFormat.Format16bppRgb555, PixelFormat.Format16bppArgb1555, PixelFormat.Format8bppIndexed, PixelFormat.Format4bppIndexed, PixelFormat.Format1bppIndexed, PixelFormat.Format32bppPArgb, PixelFormat.Format48bppRgb, PixelFormat.Format64bppArgb })
        {
            var f = pf;
            Case("pixfmt_" + (int)f, 70, 50, g =>
            {
                using (var bmp = new Bitmap(60, 40, f))
                {
                    try
                    {
                        using (var gg = Graphics.FromImage(bmp)) { gg.Clear(Color.White); using (var br = new LinearGradientBrush(new Rectangle(0, 0, 60, 40), Color.Red, Color.Blue, 0f)) gg.FillRectangle(br, 0, 0, 60, 40); gg.FillEllipse(Brushes.Lime, 15, 10, 30, 20); }
                    }
                    catch (Exception) { for (int y = 0; y < 40; y++) for (int x = 0; x < 60; x++) bmp.SetPixel(x, y, Color.FromArgb(x * 4, y * 6, 100)); }
                    g.DrawImageUnscaled(bmp, 5, 5);
                    Val("pixfmt.getpixel." + f, () => bmp.GetPixel(30, 20).ToArgb().ToString("x8") + bmp.GetPixel(2, 2).ToArgb().ToString("x8"));
                }
            });
        }
        Val("palette.8bpp", () => { using (var bmp = new Bitmap(4, 4, PixelFormat.Format8bppIndexed)) return bmp.Palette.Entries.Length + ":" + bmp.Palette.Entries[0].ToArgb().ToString("x8") + bmp.Palette.Entries[255].ToArgb().ToString("x8") + bmp.Palette.Entries[17].ToArgb().ToString("x8"); });
        Val("bitmap.rotateflip", () => { using (var bmp = Checker(10)) { bmp.RotateFlip(RotateFlipType.Rotate90FlipX); return bmp.GetPixel(0, 0).ToArgb().ToString("x8") + bmp.GetPixel(9, 5).ToArgb().ToString("x8") + bmp.Size; } });
        Val("bitmap.thumb", () => { using (var bmp = Checker(100)) using (var t = bmp.GetThumbnailImage(25, 25, null, IntPtr.Zero)) return t.Size + ":" + ((Bitmap)t).GetPixel(3, 3).ToArgb().ToString("x8") + ((Bitmap)t).GetPixel(20, 20).ToArgb().ToString("x8"); });
        Val("bitmap.clone", () => { using (var bmp = Checker(20)) using (var c = bmp.Clone(new Rectangle(2, 2, 10, 10), PixelFormat.Format32bppPArgb)) return c.PixelFormat + ":" + c.GetPixel(0, 0).ToArgb().ToString("x8"); });
        Val("bitmap.maketransparent", () => { using (var bmp = Checker(8)) { bmp.MakeTransparent(Color.Crimson); return bmp.GetPixel(0, 0).A + "," + bmp.GetPixel(5, 0).A + "," + bmp.PixelFormat; } });
        foreach (string enc in new[] { "png", "bmp", "gif", "jpeg", "tiff" })
        {
            var e = enc;
            Case("encode_" + e, 80, 60, g =>
            {
                using (var bmp = new Bitmap(60, 40)) using (var ms = new System.IO.MemoryStream())
                {
                    using (var gg = Graphics.FromImage(bmp)) { gg.Clear(Color.White); using (var br = new LinearGradientBrush(new Rectangle(0, 0, 60, 40), Color.Orange, Color.Purple, 45f)) gg.FillEllipse(br, 2, 2, 56, 36); }
                    ImageFormat fm = e == "png" ? ImageFormat.Png : e == "bmp" ? ImageFormat.Bmp : e == "gif" ? ImageFormat.Gif : e == "jpeg" ? ImageFormat.Jpeg : ImageFormat.Tiff;
                    bmp.Save(ms, fm);
                    Val("encode.len." + e, () => ms.Length);
                    ms.Position = 0;
                    using (var back = new Bitmap(ms)) { g.DrawImageUnscaled(back, 10, 10); Val("encode.back." + e, () => back.PixelFormat + "|" + back.GetPixel(30, 20).ToArgb().ToString("x8") + "|" + back.GetPixel(1, 1).ToArgb().ToString("x8") + "|" + back.RawFormat.Guid); }
                }
            });
        }
        Val("codecs", () => { var l = new List<string>(); foreach (var c in ImageCodecInfo.GetImageEncoders()) l.Add(c.FormatDescription + ":" + c.MimeType); l.Sort(); return string.Join(",", l.ToArray()); });
        Val("codecs.decoders", () => { var l = new List<string>(); foreach (var c in ImageCodecInfo.GetImageDecoders()) l.Add(c.FormatDescription); l.Sort(); return string.Join(",", l.ToArray()); });
        Val("jpeg.quality", () => { using (var bmp = Checker(64)) { long a, b; using (var ms = new System.IO.MemoryStream()) { var ep = new EncoderParameters(1); ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 10L); bmp.Save(ms, GetCodec(ImageFormat.Jpeg), ep); a = ms.Length; } using (var ms = new System.IO.MemoryStream()) { var ep = new EncoderParameters(1); ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 95L); bmp.Save(ms, GetCodec(ImageFormat.Jpeg), ep); b = ms.Length; } return a + "," + b; } });
        Val("icon.size", () => { using (var i = new Icon(SystemIcons.Application, 32, 32)) return i.Size + "," + SystemIcons.Application.Size + "," + new Icon(SystemIcons.Question, 16, 16).Size; });
        Case("icon_tobitmap", 60, 50, g => { using (var bmp = SystemIcons.Question.ToBitmap()) g.DrawImageUnscaled(bmp, 5, 5); using (var i = new Icon(SystemIcons.Shield, 16, 16)) g.DrawIcon(i, 40, 5); });
        Case("cursor_draw", 60, 50, g => { Cursors.Arrow.Draw(g, new Rectangle(5, 5, 32, 32)); Cursors.IBeam.DrawStretched(g, new Rectangle(40, 5, 12, 24)); });

        ControlPaintCases();
        RendererCases();

        System.IO.File.WriteAllText("draw.txt", Log.ToString(), Encoding.UTF8);
    }

    static string Meas(Graphics g, Font f) { int c, l; var sz = g.MeasureString("x", f, new SizeF(100, 100), StringFormat.GenericDefault, out c, out l); return sz + "|" + c + "|" + l; }

    class LOGFONT { public int lfHeight, lfWidth, lfEscapement, lfOrientation, lfWeight; public byte lfItalic, lfUnderline, lfStrikeOut, lfCharSet, lfOutPrecision, lfClipPrecision, lfQuality, lfPitchAndFamily; [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.ByValTStr, SizeConst = 32)] public string lfFaceName; }

    static ImageCodecInfo GetCodec(ImageFormat f) { foreach (var c in ImageCodecInfo.GetImageEncoders()) if (c.FormatID == f.Guid) return c; return null; }

    static void ControlPaintCases()
    {
        Case("cp_border3d_styles", 300, 100, g =>
        {
            int x = 5; foreach (Border3DStyle s in new[] { Border3DStyle.Raised, Border3DStyle.Sunken, Border3DStyle.Etched, Border3DStyle.Bump, Border3DStyle.Flat, Border3DStyle.RaisedInner, Border3DStyle.SunkenOuter, Border3DStyle.Adjust })
            { ControlPaint.DrawBorder3D(g, new Rectangle(x, 5, 30, 30), s); x += 36; }
            ControlPaint.DrawBorder3D(g, new Rectangle(5, 45, 100, 40), Border3DStyle.Raised, Border3DSide.Left | Border3DSide.Top);
        }, SmoothingMode.None);
        Case("cp_border_styles", 200, 80, g =>
        {
            ControlPaint.DrawBorder(g, new Rectangle(5, 5, 60, 30), Color.Red, ButtonBorderStyle.Solid);
            ControlPaint.DrawBorder(g, new Rectangle(75, 5, 60, 30), Color.Blue, 3, ButtonBorderStyle.Dashed, Color.Green, 2, ButtonBorderStyle.Dotted, Color.Black, 1, ButtonBorderStyle.Inset, Color.Gray, 4, ButtonBorderStyle.Outset);
            ControlPaint.DrawBorder(g, new Rectangle(5, 45, 60, 30), Color.Black, ButtonBorderStyle.Inset);
        }, SmoothingMode.None);
        foreach (ButtonState st in new[] { ButtonState.Normal, ButtonState.Pushed, ButtonState.Checked, ButtonState.Inactive, ButtonState.Flat, ButtonState.Checked | ButtonState.Inactive, ButtonState.Pushed | ButtonState.Flat })
        {
            var s = st;
            Case("cp_buttons_" + s.ToString().Replace(", ", "_"), 260, 40, g =>
            {
                ControlPaint.DrawButton(g, new Rectangle(3, 3, 40, 30), s);
                ControlPaint.DrawCheckBox(g, new Rectangle(50, 5, 20, 20), s);
                ControlPaint.DrawRadioButton(g, new Rectangle(80, 5, 20, 20), s);
                ControlPaint.DrawMixedCheckBox(g, new Rectangle(110, 5, 20, 20), s);
                ControlPaint.DrawScrollButton(g, new Rectangle(140, 5, 17, 17), ScrollButton.Down, s);
                ControlPaint.DrawCaptionButton(g, new Rectangle(165, 5, 20, 20), CaptionButton.Close, s);
                ControlPaint.DrawComboButton(g, new Rectangle(195, 5, 17, 17), s);
                ControlPaint.DrawMenuGlyph(g, new Rectangle(220, 5, 16, 16), MenuGlyph.Checkmark);
            }, SmoothingMode.None);
        }
        Case("cp_misc", 300, 120, g =>
        {
            ControlPaint.DrawFocusRectangle(g, new Rectangle(5, 5, 60, 25));
            ControlPaint.DrawFocusRectangle(g, new Rectangle(75, 5, 60, 25), Color.Black, Color.White);
            ControlPaint.DrawGrid(g, new Rectangle(145, 5, 60, 40), new Size(8, 8), Color.White);
            ControlPaint.DrawSizeGrip(g, SystemColors.Control, new Rectangle(215, 5, 16, 16));
            ControlPaint.DrawLockedFrame(g, new Rectangle(5, 40, 40, 30), true);
            ControlPaint.DrawSelectionFrame(g, true, new Rectangle(55, 40, 60, 40), new Rectangle(60, 45, 50, 30), Color.White);
            ControlPaint.DrawStringDisabled(g, "Disabled", SystemFonts.DefaultFont, SystemColors.Control, new RectangleF(125, 40, 70, 20), new StringFormat());
            ControlPaint.DrawImageDisabled(g, SystemIcons.Information.ToBitmap(), 215, 40, Color.White);
            ControlPaint.DrawContainerGrabHandle(g, new Rectangle(5, 85, 7, 7));
            ControlPaint.DrawGrabHandle(g, new Rectangle(20, 85, 7, 7), true, true);
            ControlPaint.DrawReversibleLine(new Point(0, 0), new Point(0, 0), Color.White);
        }, SmoothingMode.None);
        Case("cp_disabled_checker", 120, 50, g =>
        {
            using (var bmp = Checker(32)) { bmp.MakeTransparent(Color.Crimson); ControlPaint.DrawImageDisabled(g, bmp, 5, 5, SystemColors.Control); g.DrawImage(ToolStripRenderer.CreateDisabledImage(bmp), 50, 5); }
        }, SmoothingMode.None);
        Case("tsr_disabled_icon", 120, 50, g => { using (var bmp = SystemIcons.Information.ToBitmap()) g.DrawImage(ToolStripRenderer.CreateDisabledImage(bmp), 5, 5); }, SmoothingMode.None);
        foreach (string icn in new[] { "Application", "Information", "Error", "Warning", "Question", "Shield", "WinLogo" })
        {
            var name = icn;
            Val("icon.alpha." + name, () =>
            {
                var ic = (Icon)typeof(SystemIcons).GetProperty(name).GetValue(null, null);
                using (var bmp = ic.ToBitmap())
                {
                    long sum = 0; int a0 = 0, a255 = 0, mid = 0;
                    for (int y = 0; y < bmp.Height; y++) for (int x = 0; x < bmp.Width; x++) { int p = bmp.GetPixel(x, y).ToArgb(); int a = (p >> 24) & 255; if (a == 0) a0++; else if (a == 255) a255++; else mid++; sum += (long)(uint)p * (x + 1) % 1000003; }
                    return bmp.Size + "|" + bmp.PixelFormat + "|" + a0 + "," + mid + "," + a255 + "|" + sum + "|" + ic.Size;
                }
            });
        }
        foreach (bool enabled in new[] { true, false })
            foreach (int mode in new[] { 0, 1, 2 })
            {
                bool en = enabled; int md = mode;
                Case("toolstrip_btn_" + (en ? "on" : "off") + "_" + md, 120, 36, g =>
                {
                    using (var ts = new ToolStrip { Dock = DockStyle.None, GripStyle = ToolStripGripStyle.Hidden, AutoSize = false, Size = new Size(110, 28), Location = new Point(2, 2) })
                    using (var bmp = Checker(16))
                    using (var il = new ImageList { ImageSize = new Size(16, 16), ColorDepth = ColorDepth.Depth32Bit, TransparentColor = Color.Crimson })
                    {
                        if (md == 1) bmp.MakeTransparent(Color.Crimson);
                        il.Images.Add(bmp);
                        var b = new ToolStripButton { Enabled = en, DisplayStyle = ToolStripItemDisplayStyle.Image };
                        if (md == 2) { ts.ImageList = il; b.ImageIndex = 0; } else b.Image = bmp;
                        ts.Items.Add(b);
                        ts.Items.Add(new ToolStripButton("Txt") { Enabled = en });
                        var host = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, Location = new Point(20, 20), ClientSize = new Size(120, 36), BackColor = Color.White };
                        host.Controls.Add(ts); host.Show();
                        for (int i = 0; i < 5; i++) { Application.DoEvents(); System.Threading.Thread.Sleep(20); }
                        using (var bm = new Bitmap(120, 36)) { host.DrawToBitmap(bm, new Rectangle(0, 0, 120, 36)); g.DrawImageUnscaled(bm, 0, 0); }
                        host.Close();
                    }
                }, SmoothingMode.None);
            }
        Val("cp.colors", () => { var c = Color.FromArgb(120, 160, 200); return ControlPaint.Light(c).ToArgb().ToString("x8") + ControlPaint.Dark(c).ToArgb().ToString("x8") + ControlPaint.LightLight(c).ToArgb().ToString("x8") + ControlPaint.DarkDark(c).ToArgb().ToString("x8") + ControlPaint.Light(c, 0.3f).ToArgb().ToString("x8") + ControlPaint.Dark(c, 0.3f).ToArgb().ToString("x8") + ControlPaint.ContrastControlDark.ToArgb().ToString("x8"); });
    }

    static void RendererCases()
    {
        Application.EnableVisualStyles();
        foreach (var st in new[] { System.Windows.Forms.VisualStyles.PushButtonState.Normal, System.Windows.Forms.VisualStyles.PushButtonState.Hot, System.Windows.Forms.VisualStyles.PushButtonState.Pressed, System.Windows.Forms.VisualStyles.PushButtonState.Disabled, System.Windows.Forms.VisualStyles.PushButtonState.Default })
        {
            var s = st;
            Case("rend_button_" + s, 100, 40, g => ButtonRenderer.DrawButton(g, new Rectangle(5, 5, 80, 28), "Button", SystemFonts.DefaultFont, true, s), SmoothingMode.None);
        }
        foreach (var st in new[] { System.Windows.Forms.VisualStyles.CheckBoxState.UncheckedNormal, System.Windows.Forms.VisualStyles.CheckBoxState.CheckedNormal, System.Windows.Forms.VisualStyles.CheckBoxState.MixedPressed, System.Windows.Forms.VisualStyles.CheckBoxState.CheckedDisabled, System.Windows.Forms.VisualStyles.CheckBoxState.UncheckedHot })
        {
            var s = st;
            Case("rend_check_" + s, 120, 30, g => CheckBoxRenderer.DrawCheckBox(g, new Point(5, 5), new Rectangle(25, 5, 90, 20), "Check", SystemFonts.DefaultFont, false, s), SmoothingMode.None);
        }
        foreach (var st in new[] { System.Windows.Forms.VisualStyles.RadioButtonState.UncheckedNormal, System.Windows.Forms.VisualStyles.RadioButtonState.CheckedHot, System.Windows.Forms.VisualStyles.RadioButtonState.CheckedDisabled })
        {
            var s = st;
            Case("rend_radio_" + s, 120, 30, g => RadioButtonRenderer.DrawRadioButton(g, new Point(5, 5), new Rectangle(25, 5, 90, 20), "Radio", SystemFonts.DefaultFont, false, s), SmoothingMode.None);
        }
        Case("rend_combo_text_group", 260, 100, g =>
        {
            ComboBoxRenderer.DrawTextBox(g, new Rectangle(5, 5, 100, 22), "text", SystemFonts.DefaultFont, System.Windows.Forms.VisualStyles.ComboBoxState.Normal);
            ComboBoxRenderer.DrawDropDownButton(g, new Rectangle(110, 5, 18, 22), System.Windows.Forms.VisualStyles.ComboBoxState.Hot);
            TextBoxRenderer.DrawTextBox(g, new Rectangle(140, 5, 100, 22), "tb", SystemFonts.DefaultFont, System.Windows.Forms.VisualStyles.TextBoxState.Disabled);
            GroupBoxRenderer.DrawGroupBox(g, new Rectangle(5, 40, 120, 50), "Group", SystemFonts.DefaultFont, System.Windows.Forms.VisualStyles.GroupBoxState.Normal);
            ProgressBarRenderer.DrawHorizontalBar(g, new Rectangle(140, 40, 100, 16));
            ProgressBarRenderer.DrawHorizontalChunks(g, new Rectangle(142, 42, 50, 12));
        }, SmoothingMode.None);
        Case("rend_scroll_tab_track", 260, 120, g =>
        {
            ScrollBarRenderer.DrawArrowButton(g, new Rectangle(5, 5, 17, 17), System.Windows.Forms.VisualStyles.ScrollBarArrowButtonState.DownNormal);
            ScrollBarRenderer.DrawHorizontalThumb(g, new Rectangle(30, 5, 40, 17), System.Windows.Forms.VisualStyles.ScrollBarState.Hot);
            ScrollBarRenderer.DrawLeftHorizontalTrack(g, new Rectangle(80, 5, 40, 17), System.Windows.Forms.VisualStyles.ScrollBarState.Normal);
            ScrollBarRenderer.DrawSizeBox(g, new Rectangle(130, 5, 17, 17), System.Windows.Forms.VisualStyles.ScrollBarSizeBoxState.LeftAlign);
            TabRenderer.DrawTabItem(g, new Rectangle(5, 35, 60, 24), "Tab", SystemFonts.DefaultFont, true, System.Windows.Forms.VisualStyles.TabItemState.Selected);
            TabRenderer.DrawTabItem(g, new Rectangle(66, 37, 60, 22), "Tab2", SystemFonts.DefaultFont, false, System.Windows.Forms.VisualStyles.TabItemState.Normal);
            TabRenderer.DrawTabPage(g, new Rectangle(5, 59, 120, 40));
            TrackBarRenderer.DrawHorizontalTrack(g, new Rectangle(140, 40, 100, 6));
            TrackBarRenderer.DrawHorizontalThumb(g, new Rectangle(180, 36, 11, 21), System.Windows.Forms.VisualStyles.TrackBarThumbState.Hot);
            TrackBarRenderer.DrawHorizontalTicks(g, new Rectangle(140, 62, 100, 8), 6, System.Windows.Forms.VisualStyles.EdgeStyle.Raised);
        }, SmoothingMode.None);
        Case("rend_visualstyle_elements", 300, 120, g =>
        {
            int x = 5;
            foreach (var el in new[] { System.Windows.Forms.VisualStyles.VisualStyleElement.Header.Item.Hot, System.Windows.Forms.VisualStyles.VisualStyleElement.TreeView.Glyph.Opened, System.Windows.Forms.VisualStyles.VisualStyleElement.Spin.Up.Normal, System.Windows.Forms.VisualStyles.VisualStyleElement.ToolBar.Button.Checked, System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel.Preview.Normal, System.Windows.Forms.VisualStyles.VisualStyleElement.Menu.Item.Normal, System.Windows.Forms.VisualStyles.VisualStyleElement.Rebar.Gripper.Normal })
            {
                if (System.Windows.Forms.VisualStyles.VisualStyleRenderer.IsElementDefined(el)) { var r = new System.Windows.Forms.VisualStyles.VisualStyleRenderer(el); r.DrawBackground(g, new Rectangle(x, 5, 36, 24)); }
                x += 40;
            }
        }, SmoothingMode.None);
        Val("visualstyle.info", () => Application.RenderWithVisualStyles + "|" + System.Windows.Forms.VisualStyles.VisualStyleInformation.IsEnabledByUser + "|" + System.Windows.Forms.VisualStyles.VisualStyleInformation.DisplayName + "|" + System.Windows.Forms.VisualStyles.VisualStyleInformation.ColorScheme + "|" + System.Windows.Forms.VisualStyles.VisualStyleInformation.TextControlBorder.ToArgb().ToString("x8"));
        Val("visualstyle.metrics", () => { var r = new System.Windows.Forms.VisualStyles.VisualStyleRenderer(System.Windows.Forms.VisualStyles.VisualStyleElement.Button.PushButton.Normal); using (var g = Graphics.FromHwnd(IntPtr.Zero)) return r.GetPartSize(g, System.Windows.Forms.VisualStyles.ThemeSizeType.True) + "|" + r.GetColor(System.Windows.Forms.VisualStyles.ColorProperty.TextColor).ToArgb().ToString("x8") + "|" + r.GetInteger(System.Windows.Forms.VisualStyles.IntegerProperty.BorderSize); });
        Val("checkbox.glyphsize", () => { using (var g = Graphics.FromHwnd(IntPtr.Zero)) return CheckBoxRenderer.GetGlyphSize(g, System.Windows.Forms.VisualStyles.CheckBoxState.CheckedNormal) + "|" + RadioButtonRenderer.GetGlyphSize(g, System.Windows.Forms.VisualStyles.RadioButtonState.CheckedNormal); });
        Val("sysinfo.metrics", () => string.Join(",", new object[] { SystemInformation.CaptionHeight, SystemInformation.MenuHeight, SystemInformation.BorderSize, SystemInformation.Border3DSize, SystemInformation.FixedFrameBorderSize, SystemInformation.FrameBorderSize, SystemInformation.SizingBorderWidth, SystemInformation.VerticalScrollBarWidth, SystemInformation.HorizontalScrollBarHeight, SystemInformation.IconSize, SystemInformation.SmallIconSize, SystemInformation.CursorSize, SystemInformation.DoubleClickSize, SystemInformation.DragSize, SystemInformation.ToolWindowCaptionHeight, SystemInformation.MenuButtonSize, SystemInformation.MinimumWindowSize, SystemInformation.PrimaryMonitorSize, SystemInformation.WorkingArea, SystemInformation.MenuFont.Name + SystemInformation.MenuFont.Size, SystemInformation.UserInteractive, SystemInformation.MouseWheelScrollLines, SystemInformation.CaretWidth, SystemInformation.FontSmoothingType, SystemInformation.IsFontSmoothingEnabled, SystemInformation.HighContrast }));
        Val("syscolors.all", () => { var sb = new StringBuilder(); foreach (var p in typeof(SystemColors).GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)) if (p.PropertyType == typeof(Color)) sb.Append(p.Name).Append('=').Append(((Color)p.GetValue(null, null)).ToArgb().ToString("x8")).Append(';'); return sb.ToString(); });
    }
}
