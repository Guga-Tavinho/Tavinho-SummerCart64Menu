using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text.RegularExpressions;

// Redes sociais do projeto: links e ícones (desenhados aqui, sem arquivos de imagem).
internal static class Social
{
    public const string GitHubUrl = "https://github.com/Guga-Tavinho";
    public const string InstagramUrl = "https://instagram.com/tavinho.games";
    public const string YouTubeUrl = "https://youtube.com/@tavinho-games";

    public const string GitHubText = "github.com/Guga-Tavinho";
    public const string InstagramText = "instagram.com/tavinho.games";
    public const string YouTubeText = "youtube.com/@tavinho-games";

    // Marca do GitHub (octicon "mark-github", 16x16).
    private const string GitHubMark =
        "M8 0c4.42 0 8 3.58 8 8a8.013 8.013 0 0 1-5.45 7.59c-.4.08-.55-.17-.55-.38 0-.27.01-1.13.01-2.2 " +
        "0-.75-.25-1.23-.54-1.48 1.78-.2 3.65-.88 3.65-3.95 0-.88-.31-1.59-.82-2.15.08-.2.36-1.02-.08-2.12 " +
        "0 0-.67-.22-2.2.82-.64-.18-1.32-.27-2-.27-.68 0-1.36.09-2 .27-1.53-1.03-2.2-.82-2.2-.82-.44 1.1-.16 " +
        "1.92-.08 2.12-.51.56-.82 1.28-.82 2.15 0 3.06 1.86 3.75 3.64 3.95-.23.2-.44.55-.51 1.07-.46.21-1.61.55-2.33-.66" +
        "-.15-.24-.6-.83-1.23-.82-.67.01-.27.38.01.53.34.19.73.9.82 1.13.16.45.68 1.31 2.69.94 0 .67.01 1.3.01 1.49 " +
        "0 .21-.15.45-.55.38A7.995 7.995 0 0 1 0 8c0-4.42 3.58-8 8-8Z";

    private static Bitmap NewCanvas(int size, out Graphics g)
    {
        Bitmap b = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        g = Graphics.FromImage(b);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.Clear(Color.Transparent);
        return b;
    }

    public static Bitmap GitHub(int size, Color color)
    {
        Graphics g;
        Bitmap b = NewCanvas(size, out g);
        using (g)
        using (GraphicsPath p = SvgPath.Parse(GitHubMark))
        using (Matrix m = new Matrix())
        using (SolidBrush brush = new SolidBrush(color))
        {
            float s = size / 16f;
            m.Scale(s, s);
            p.Transform(m);
            g.FillPath(brush, p);
        }
        return b;
    }

    public static Bitmap Instagram(int size)
    {
        Graphics g;
        Bitmap b = NewCanvas(size, out g);
        using (g)
        {
            float s = size;
            RectangleF box = new RectangleF(0.5f, 0.5f, s - 1f, s - 1f);
            using (GraphicsPath back = RoundRect(box, s * 0.26f))
            using (LinearGradientBrush grad = new LinearGradientBrush(new PointF(0, s), new PointF(s, 0), Color.Black, Color.Black))
            {
                ColorBlend cb = new ColorBlend();
                cb.Colors = new Color[] {
                    Color.FromArgb(254, 218, 117), Color.FromArgb(250, 126, 30), Color.FromArgb(214, 41, 118),
                    Color.FromArgb(150, 47, 191), Color.FromArgb(79, 91, 213) };
                cb.Positions = new float[] { 0f, 0.25f, 0.5f, 0.75f, 1f };
                grad.InterpolationColors = cb;
                g.FillPath(grad, back);
            }
            float w = Math.Max(1.2f, s * 0.075f);
            using (Pen pen = new Pen(Color.White, w))
            using (SolidBrush white = new SolidBrush(Color.White))
            {
                RectangleF inner = new RectangleF(s * 0.2f, s * 0.2f, s * 0.6f, s * 0.6f);
                using (GraphicsPath frame = RoundRect(inner, s * 0.17f)) g.DrawPath(pen, frame);
                float r = s * 0.14f;
                g.DrawEllipse(pen, s * 0.5f - r, s * 0.5f - r, r * 2, r * 2);
                float d = s * 0.048f;
                g.FillEllipse(white, s * 0.665f - d, s * 0.335f - d, d * 2, d * 2);
            }
        }
        return b;
    }

    public static Bitmap YouTube(int size)
    {
        Graphics g;
        Bitmap b = NewCanvas(size, out g);
        using (g)
        {
            float s = size;
            float h = s * 0.70f;
            RectangleF box = new RectangleF(0.5f, (s - h) / 2f, s - 1f, h);
            using (GraphicsPath back = RoundRect(box, h * 0.30f))
            using (SolidBrush red = new SolidBrush(Color.FromArgb(255, 0, 0)))
            {
                g.FillPath(red, back);
            }
            float cx = s * 0.5f, cy = s * 0.5f, th = h * 0.40f;
            PointF[] tri = {
                new PointF(cx - th * 0.40f, cy - th / 2f),
                new PointF(cx - th * 0.40f, cy + th / 2f),
                new PointF(cx + th * 0.48f, cy) };
            using (SolidBrush white = new SolidBrush(Color.White)) g.FillPolygon(white, tri);
        }
        return b;
    }

    private static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
        GraphicsPath p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

// Leitor mínimo de caminhos SVG (M L H V C S Q T A Z, absolutos e relativos).
internal static class SvgPath
{
    private static readonly Regex Token = new Regex(@"[A-Za-z]|[+-]?(?:\d+\.?\d*|\.\d+)(?:[eE][+-]?\d+)?");

    public static GraphicsPath Parse(string d)
    {
        List<string> t = new List<string>();
        foreach (Match m in Token.Matches(d)) t.Add(m.Value);
        GraphicsPath path = new GraphicsPath(FillMode.Winding);
        PointF cur = PointF.Empty, start = PointF.Empty, lastCtrl = PointF.Empty;
        char cmd = ' ', prev = ' ';
        int i = 0;
        while (i < t.Count)
        {
            if (Char.IsLetter(t[i][0])) { cmd = t[i][0]; i++; }
            bool rel = Char.IsLower(cmd);
            char up = Char.ToUpperInvariant(cmd);
            Func<float> n = delegate { return Single.Parse(t[i++], CultureInfo.InvariantCulture); };
            switch (up)
            {
                case 'M':
                {
                    float x = n(), y = n();
                    cur = rel ? new PointF(cur.X + x, cur.Y + y) : new PointF(x, y);
                    start = cur;
                    path.StartFigure();
                    cmd = rel ? 'l' : 'L';   // pares seguintes são linhas
                    break;
                }
                case 'L':
                {
                    float x = n(), y = n();
                    PointF p = rel ? new PointF(cur.X + x, cur.Y + y) : new PointF(x, y);
                    path.AddLine(cur, p); cur = p;
                    break;
                }
                case 'H':
                {
                    float x = n();
                    PointF p = new PointF(rel ? cur.X + x : x, cur.Y);
                    path.AddLine(cur, p); cur = p;
                    break;
                }
                case 'V':
                {
                    float y = n();
                    PointF p = new PointF(cur.X, rel ? cur.Y + y : y);
                    path.AddLine(cur, p); cur = p;
                    break;
                }
                case 'C':
                {
                    PointF c1 = Pt(n(), n(), rel, cur), c2 = Pt(n(), n(), rel, cur), p = Pt(n(), n(), rel, cur);
                    path.AddBezier(cur, c1, c2, p); lastCtrl = c2; cur = p;
                    break;
                }
                case 'S':
                {
                    PointF c1 = (prev == 'C' || prev == 'S') ? new PointF(2 * cur.X - lastCtrl.X, 2 * cur.Y - lastCtrl.Y) : cur;
                    PointF c2 = Pt(n(), n(), rel, cur), p = Pt(n(), n(), rel, cur);
                    path.AddBezier(cur, c1, c2, p); lastCtrl = c2; cur = p;
                    break;
                }
                case 'Q':
                {
                    PointF q = Pt(n(), n(), rel, cur), p = Pt(n(), n(), rel, cur);
                    AddQuad(path, cur, q, p); lastCtrl = q; cur = p;
                    break;
                }
                case 'T':
                {
                    PointF q = (prev == 'Q' || prev == 'T') ? new PointF(2 * cur.X - lastCtrl.X, 2 * cur.Y - lastCtrl.Y) : cur;
                    PointF p = Pt(n(), n(), rel, cur);
                    AddQuad(path, cur, q, p); lastCtrl = q; cur = p;
                    break;
                }
                case 'A':
                {
                    float rx = n(), ry = n(), rot = n(), large = n(), sweep = n();
                    PointF p = Pt(n(), n(), rel, cur);
                    AddArc(path, cur, p, rx, ry, rot, large != 0, sweep != 0);
                    cur = p;
                    break;
                }
                case 'Z':
                    path.CloseFigure();
                    cur = start;
                    break;
                default:
                    throw new FormatException("Comando SVG não suportado: " + cmd);
            }
            prev = up;
        }
        return path;
    }

    private static PointF Pt(float x, float y, bool rel, PointF cur)
    {
        return rel ? new PointF(cur.X + x, cur.Y + y) : new PointF(x, y);
    }

    private static void AddQuad(GraphicsPath path, PointF p0, PointF q, PointF p)
    {
        PointF c1 = new PointF(p0.X + 2f / 3f * (q.X - p0.X), p0.Y + 2f / 3f * (q.Y - p0.Y));
        PointF c2 = new PointF(p.X + 2f / 3f * (q.X - p.X), p.Y + 2f / 3f * (q.Y - p.Y));
        path.AddBezier(p0, c1, c2, p);
    }

    // Arco elíptico do SVG convertido em curvas de Bézier (SVG 1.1, apêndice F.6).
    private static void AddArc(GraphicsPath path, PointF p0, PointF p1, float rxIn, float ryIn, float rotDeg, bool large, bool sweep)
    {
        if (p0 == p1) return;
        double rx = Math.Abs(rxIn), ry = Math.Abs(ryIn);
        if (rx == 0 || ry == 0) { path.AddLine(p0, p1); return; }
        double phi = rotDeg * Math.PI / 180, cos = Math.Cos(phi), sin = Math.Sin(phi);
        double dx = (p0.X - p1.X) / 2.0, dy = (p0.Y - p1.Y) / 2.0;
        double x1 = cos * dx + sin * dy, y1 = -sin * dx + cos * dy;
        double lambda = (x1 * x1) / (rx * rx) + (y1 * y1) / (ry * ry);
        if (lambda > 1) { double k = Math.Sqrt(lambda); rx *= k; ry *= k; }
        double num = rx * rx * ry * ry - rx * rx * y1 * y1 - ry * ry * x1 * x1;
        double den = rx * rx * y1 * y1 + ry * ry * x1 * x1;
        double coef = Math.Sqrt(Math.Max(0, num / den)) * (large == sweep ? -1 : 1);
        double cxp = coef * rx * y1 / ry, cyp = -coef * ry * x1 / rx;
        double cx = cos * cxp - sin * cyp + (p0.X + p1.X) / 2.0;
        double cy = sin * cxp + cos * cyp + (p0.Y + p1.Y) / 2.0;
        double t1 = Angle(1, 0, (x1 - cxp) / rx, (y1 - cyp) / ry);
        double dt = Angle((x1 - cxp) / rx, (y1 - cyp) / ry, (-x1 - cxp) / rx, (-y1 - cyp) / ry);
        if (!sweep && dt > 0) dt -= 2 * Math.PI;
        else if (sweep && dt < 0) dt += 2 * Math.PI;
        int segs = (int)Math.Ceiling(Math.Abs(dt) / (Math.PI / 2));
        double step = dt / segs;
        double kappa = 4.0 / 3.0 * Math.Tan(step / 4);
        PointF from = p0;
        for (int s = 0; s < segs; s++)
        {
            double a = t1 + s * step, b = a + step;
            double ca = Math.Cos(a), sa = Math.Sin(a), cb = Math.Cos(b), sb = Math.Sin(b);
            PointF c1 = Map(ca - kappa * sa, sa + kappa * ca, rx, ry, cos, sin, cx, cy);
            PointF c2 = Map(cb + kappa * sb, sb - kappa * cb, rx, ry, cos, sin, cx, cy);
            PointF to = s == segs - 1 ? p1 : Map(cb, sb, rx, ry, cos, sin, cx, cy);
            path.AddBezier(from, c1, c2, to);
            from = to;
        }
    }

    private static PointF Map(double ux, double uy, double rx, double ry, double cos, double sin, double cx, double cy)
    {
        double x = ux * rx, y = uy * ry;
        return new PointF((float)(cos * x - sin * y + cx), (float)(sin * x + cos * y + cy));
    }

    private static double Angle(double ux, double uy, double vx, double vy)
    {
        return Math.Atan2(ux * vy - uy * vx, ux * vx + uy * vy);
    }
}
