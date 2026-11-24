// Generates placeholder art: 8-direction sprite sheets (idle / walk / attack) and item icons.
// Run from the repo root:   dotnet run --file tools/ArtGen/GeneratePlaceholderArt.cs
// Layout matches docs/sprite-format.md; replace the PNGs with real art of the same layout.

using System.IO.Compression;

var root = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();

var styles = new (string Id, string Kind, int W, int H, Rgba Main, Rgba Accent)[]
{
    ("player",   "humanoid", 48, 64, new(52, 96, 178), new(222, 186, 140)),
    ("jelly",    "blob",     48, 48, new(96, 190, 92), new(200, 255, 190)),
    ("shroomling","mushroom",48, 56, new(196, 64, 56), new(236, 220, 190)),
    ("elder",    "elder",    48, 64, new(78, 128, 86), new(226, 190, 150)),
    ("merchant", "merchant", 48, 64, new(196, 120, 48), new(214, 170, 126)),
};

string[] anims = ["idle", "walk", "attack"];
int[] frames = [4, 8, 6];
const int Columns = 8;

foreach (var s in styles)
{
    var sheet = new Canvas(s.W * Columns, s.H * 8 * anims.Length);
    for (int a = 0; a < anims.Length; a++)
    for (int d = 0; d < 8; d++)
    for (int f = 0; f < frames[a]; f++)
    {
        var c = new Canvas(s.W, s.H);
        var p = new Pose(d, anims[a], f, frames[a]);
        switch (s.Kind)
        {
            case "humanoid": Draw.Humanoid(c, p, s.Main, s.Accent); break;
            case "elder": Draw.Humanoid(c, p, s.Main, s.Accent, hair: new Rgba(232, 232, 236), armed: false, beard: true); break;
            case "merchant": Draw.Humanoid(c, p, s.Main, s.Accent, hair: new Rgba(40, 34, 30), armed: false); break;
            case "blob": Draw.Blob(c, p, s.Main, s.Accent); break;
            default: Draw.Mushroom(c, p, s.Main, s.Accent); break;
        }
        c.Outline(new Rgba(24, 20, 28));
        sheet.Blit(c, f * s.W, (a * 8 + d) * s.H);
    }
    var dir = Path.Combine(root, "assets", "sprites", s.Id);
    Directory.CreateDirectory(dir);
    var path = Path.Combine(dir, $"{s.Id}.png");
    Png.Write(path, sheet);
    Console.WriteLine($"wrote {path} ({sheet.W}x{sheet.H})");
}

// Item icons: 32x32, transparent, outlined.
var icons = new (string Id, Action<Canvas> Paint)[]
{
    ("red_potion", c =>
    {
        c.Rect(13, 5, 6, 3, new Rgba(150, 110, 70));           // cork
        c.Rect(14, 8, 4, 5, new Rgba(220, 230, 240, 200));     // neck
        c.Ellipse(16, 20, 9, 9, new Rgba(205, 40, 50), new Rgba(150, 25, 35));
        c.Ellipse(12.5f, 17, 2.2f, 2.8f, new Rgba(255, 170, 170));
    }),
    ("jelly_goo", c =>
    {
        c.Ellipse(16, 21, 11, 7, new Rgba(96, 190, 92), new Rgba(70, 150, 70));
        c.Ellipse(16, 14, 6, 6, new Rgba(110, 205, 104));
        c.Ellipse(13, 12, 2, 2, new Rgba(210, 255, 200));
    }),
    ("mushroom_cap", c =>
    {
        c.Ellipse(16, 16, 13, 8, new Rgba(196, 64, 56), new Rgba(150, 45, 40));
        foreach (var (x, y) in new[] { (10f, 14f), (19f, 12f), (22f, 17f), (14f, 19f) })
            c.Ellipse(x, y, 2.2f, 1.8f, new Rgba(236, 220, 190));
        c.Rect(13, 23, 6, 4, new Rgba(236, 220, 190));
    }),
    ("knife", c =>
    {
        c.Line(9, 23, 22, 8, new Rgba(214, 220, 232), 3);        // blade
        c.Line(11, 21, 21, 10, new Rgba(250, 252, 255), 1);      // edge glint
        c.Line(6, 22, 12, 28, new Rgba(120, 90, 60), 2);         // guard
        c.Line(5, 27, 9, 23, new Rgba(92, 60, 36), 3);           // grip
    }),
    ("club", c =>
    {
        c.Line(7, 26, 18, 13, new Rgba(120, 82, 48), 3);         // handle
        c.Ellipse(21, 10, 6, 6, new Rgba(146, 100, 58), new Rgba(108, 72, 40));
        c.Ellipse(19, 8, 1.5f, 1.5f, new Rgba(186, 140, 92));
    }),
    ("wooden_buckler", c =>
    {
        c.Ellipse(16, 16, 12, 12, new Rgba(150, 104, 60), new Rgba(112, 76, 42));
        c.Ellipse(16, 16, 9, 9, new Rgba(170, 122, 74), new Rgba(130, 90, 52));
        c.Ellipse(16, 16, 3, 3, new Rgba(190, 196, 206));
        c.Line(16, 5, 16, 27, new Rgba(120, 82, 46), 1);
    }),
    ("cotton_shirt", c =>
    {
        var cloth = new Rgba(232, 226, 206);
        c.Rect(9, 9, 14, 17, cloth);
        c.Rect(4, 9, 5, 9, cloth);
        c.Rect(23, 9, 5, 9, cloth);
        c.Rect(13, 8, 6, 3, new Rgba(196, 186, 160));            // collar
        c.Rect(9, 22, 14, 4, new Rgba(206, 198, 174));           // hem shade
    }),
    ("leather_cap", c =>
    {
        c.Ellipse(16, 17, 11, 9, new Rgba(140, 92, 56), new Rgba(100, 64, 38));
        c.Rect(4, 19, 24, 4, new Rgba(112, 72, 42));             // brim
        c.Line(9, 13, 23, 13, new Rgba(172, 120, 80), 1);        // stitching
    }),
    ("clover_charm", c =>
    {
        c.Line(16, 4, 16, 9, new Rgba(170, 150, 90), 1);         // cord
        var leaf = new Rgba(70, 170, 80);
        var dark = new Rgba(46, 128, 58);
        c.Ellipse(12, 14, 4.5f, 4.5f, leaf, dark);
        c.Ellipse(20, 14, 4.5f, 4.5f, leaf, dark);
        c.Ellipse(12, 21, 4.5f, 4.5f, leaf, dark);
        c.Ellipse(20, 21, 4.5f, 4.5f, leaf, dark);
        c.Ellipse(16, 17.5f, 2, 2, new Rgba(230, 210, 90));
    }),
    ("zeny", c =>
    {
        var gold = new Rgba(236, 196, 64);
        var dark = new Rgba(186, 140, 36);
        c.Ellipse(11, 22, 7, 4, gold, dark);
        c.Ellipse(21, 23, 7, 4, gold, dark);
        c.Ellipse(16, 17, 7, 4, gold, dark);
        c.Ellipse(14, 16, 2, 1, new Rgba(255, 240, 170));
    }),
};
foreach (var (id, paint) in icons)
{
    var c = new Canvas(32, 32);
    paint(c);
    c.Outline(new Rgba(24, 20, 28));
    var dir = Path.Combine(root, "assets", "items");
    Directory.CreateDirectory(dir);
    var path = Path.Combine(dir, $"{id}.png");
    Png.Write(path, c);
    Console.WriteLine($"wrote {path}");
}

// Bust portraits: drawn at 96x128 and scaled x4 to 384x512, one PNG per expression.
// Characters face screen-right; the dialogue scene flips right-side slots.
string[] expressions = ["neutral", "happy", "angry", "sad", "surprised"];
var cast = new (string Id, Rgba Cloth, Rgba Skin, Rgba Hair, bool Beard)[]
{
    ("hero",  new(52, 96, 178), new(222, 186, 140), new(98, 60, 36), false),
    ("elder", new(78, 128, 86), new(226, 190, 150), new(232, 232, 236), true),
    ("merchant", new(196, 120, 48), new(214, 170, 126), new(40, 34, 30), false),
};
foreach (var who in cast)
foreach (var expr in expressions)
{
    var small = new Canvas(96, 128);
    Draw.Portrait(small, expr, who.Cloth, who.Skin, who.Hair, who.Beard);
    small.Outline(new Rgba(24, 20, 28));
    var big = small.Scaled(4);
    var dir = Path.Combine(root, "assets", "portraits", who.Id);
    Directory.CreateDirectory(dir);
    var path = Path.Combine(dir, $"{expr}.png");
    Png.Write(path, big);
    Console.WriteLine($"wrote {path}");
}

// A pixel-art vista for image backgrounds (480x270, shown scaled with nearest filtering).
{
    var bg = new Canvas(480, 270);
    for (int y = 0; y < 270; y++)
    for (int x = 0; x < 480; x++)
    {
        float t = y / 270f;
        bg.Set(x, y, new Rgba((int)(250 - 120 * t), (int)(190 - 40 * t), (int)(140 + 80 * t)));
    }
    bg.Ellipse(360, 120, 26, 26, new Rgba(255, 236, 170));
    static float Hill(float x, float baseY, float amp, float freq, float phase) =>
        baseY + MathF.Sin(x * freq + phase) * amp + MathF.Sin(x * freq * 2.3f + phase * 1.7f) * amp * 0.4f;
    var layers = new (float BaseY, float Amp, float Freq, float Phase, Rgba Color)[]
    {
        (150, 14, 0.012f, 0.5f, new Rgba(120, 110, 150)),
        (175, 12, 0.018f, 2.1f, new Rgba(86, 120, 110)),
        (205, 10, 0.025f, 4.0f, new Rgba(76, 140, 72)),
        (235, 6, 0.03f, 1.0f, new Rgba(98, 168, 70)),
    };
    foreach (var l in layers)
        for (int x = 0; x < 480; x++)
            for (int y = (int)Hill(x, l.BaseY, l.Amp, l.Freq, l.Phase); y < 270; y++)
                bg.Set(x, y, l.Color);
    for (int y = 205; y < 270; y++)
    {
        float rx = 240 + MathF.Sin(y * 0.08f) * 20 + (y - 205) * 1.2f;
        int half = (int)(2 + (y - 205) * 0.35f);
        bg.Rect((int)rx - half, y, half * 2, 1, new Rgba(196, 164, 110));
    }
    var dir = Path.Combine(root, "assets", "backgrounds");
    Directory.CreateDirectory(dir);
    var path = Path.Combine(dir, "meadow_vista.png");
    Png.Write(path, bg);
    Console.WriteLine($"wrote {path}");
}

readonly record struct Rgba(byte R, byte G, byte B, byte A = 255)
{
    public Rgba(int r, int g, int b) : this((byte)r, (byte)g, (byte)b) { }
    public Rgba Shade(float k) => new((byte)Math.Clamp(R * k, 0, 255), (byte)Math.Clamp(G * k, 0, 255), (byte)Math.Clamp(B * k, 0, 255), A);
}

/// <summary>Screen-space facing for direction index d (S, SW, W, NW, N, NE, E, SE); +y is down.</summary>
readonly record struct Pose(int Dir, string Anim, int Frame, int FrameCount)
{
    static readonly (int X, int Y)[] Vectors = [(0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1), (1, 0), (1, 1)];
    public int Fx => Vectors[Dir].X;
    public int Fy => Vectors[Dir].Y;
    public bool FacesViewer => Fy >= 0;
    public bool Side => Fy == 0;
    public float Phase => Frame / (float)FrameCount * MathF.PI * 2f;
}

sealed class Canvas(int w, int h)
{
    public int W { get; } = w;
    public int H { get; } = h;
    public Rgba[] Px { get; } = new Rgba[w * h];

    public void Set(int x, int y, Rgba c) { if (x >= 0 && y >= 0 && x < W && y < H) Px[y * W + x] = c; }
    public Rgba Get(int x, int y) => x >= 0 && y >= 0 && x < W && y < H ? Px[y * W + x] : default;

    public void Ellipse(float cx, float cy, float rx, float ry, Rgba c, Rgba? shadeBottom = null)
    {
        for (int y = (int)(cy - ry - 1); y <= cy + ry + 1; y++)
        for (int x = (int)(cx - rx - 1); x <= cx + rx + 1; x++)
        {
            float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
            if (dx * dx + dy * dy <= 1f)
                Set(x, y, shadeBottom is { } sb && dy > 0.45f ? sb : c);
        }
    }

    public void Rect(int x0, int y0, int w, int h, Rgba c)
    {
        for (int y = y0; y < y0 + h; y++) for (int x = x0; x < x0 + w; x++) Set(x, y, c);
    }

    public void Line(float x0, float y0, float x1, float y1, Rgba c, int thick = 1)
    {
        int n = (int)MathF.Max(MathF.Abs(x1 - x0), MathF.Abs(y1 - y0)) + 1;
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n;
            Rect((int)(x0 + (x1 - x0) * t), (int)(y0 + (y1 - y0) * t), thick, thick, c);
        }
    }

    /// <summary>Draws a 1px dark outline around every opaque shape.</summary>
    public void Outline(Rgba c)
    {
        var copy = (Rgba[])Px.Clone();
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            if (copy[y * W + x].A != 0) continue;
            bool edge = false;
            foreach (var (ox, oy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int nx = x + ox, ny = y + oy;
                if (nx >= 0 && ny >= 0 && nx < W && ny < H && copy[ny * W + nx].A != 0) { edge = true; break; }
            }
            if (edge) Px[y * W + x] = c;
        }
    }

    public Canvas Scaled(int k)
    {
        var big = new Canvas(W * k, H * k);
        for (int y = 0; y < big.H; y++) for (int x = 0; x < big.W; x++) big.Px[y * big.W + x] = Px[(y / k) * W + x / k];
        return big;
    }

    public void Blit(Canvas src, int ox, int oy)
    {
        for (int y = 0; y < src.H; y++) for (int x = 0; x < src.W; x++) Set(ox + x, oy + y, src.Px[y * src.W + x]);
    }
}

static class Draw
{
    static readonly Rgba Eye = new(30, 24, 36);
    static readonly Rgba Steel = new(210, 214, 224);
    static readonly Rgba Hair = new(98, 60, 36);
    static readonly Rgba Boots = new(70, 48, 34);

    /// <summary>Anchor (feet) is at bottom center: (W/2, H-3).</summary>
    public static void Humanoid(Canvas c, Pose p, Rgba tunic, Rgba skin, Rgba? hair = null, bool armed = true, bool beard = false)
    {
        var hairColor = hair ?? Hair;
        float cx = c.W / 2f;
        int ground = c.H - 3;
        float bob = p.Anim switch
        {
            "walk" => MathF.Abs(MathF.Sin(p.Phase)) * -2f,
            "idle" => p.Frame % 2 == 1 ? 1f : 0f,
            _ => 0f,
        };

        // Legs
        float spread = p.Side ? 1.5f : 4f;
        float swing = p.Anim == "walk" ? MathF.Sin(p.Phase) : 0f;
        for (int leg = -1; leg <= 1; leg += 2)
        {
            float lift = p.Anim == "walk" ? MathF.Max(0f, swing * leg) * 3f : 0f;
            float stride = p.Side ? swing * leg * 4f * p.Fx : 0f;
            int lx = (int)(cx + leg * spread + stride - 2);
            c.Rect(lx, (int)(ground - 12 + bob), 4, (int)(12 - lift), Boots);
        }

        // Attack arm: behind the body when facing away
        float reach = p.Anim == "attack" ? new[] { 0f, 3f, 8f, 13f, 8f, 3f }[Math.Min(p.Frame, 5)] : 0f;
        void WeaponArm()
        {
            if (!armed) { float ax = cx + (p.Fx == 0 ? 9 : p.Fx * 8); c.Rect((int)ax - 1, (int)(ground - 28 + bob), 3, 9, tunic.Shade(0.85f)); return; }
            float sx = cx + (p.Side ? 0 : (p.Fx == 0 ? 8 : p.Fx * 7)), sy = ground - 26 + bob;
            float hx = sx + p.Fx * (3 + reach), hy = sy + 6 + p.Fy * reach * 0.4f;
            if (p.Fx == 0) hx = sx + 2;
            c.Line(sx, sy, hx, hy, tunic.Shade(0.8f), 3);
            float bx = p.Fx != 0 ? p.Fx : 0.3f, by = p.Fy != 0 ? p.Fy * 0.6f : -0.9f;
            if (p.Anim != "attack") { bx = p.Fx * 0.3f; by = -1f; }
            c.Line(hx, hy, hx + bx * 12, hy + by * 12, Steel, 2);
        }
        if (!p.FacesViewer) WeaponArm();

        // Body
        float bodyRx = p.Side ? 6.5f : 9f;
        c.Ellipse(cx, ground - 22 + bob, bodyRx, 10f, tunic, tunic.Shade(0.8f));
        c.Rect((int)(cx - bodyRx + 1), (int)(ground - 17 + bob), (int)(bodyRx * 2 - 1), 2, new Rgba(90, 64, 40));

        // Other arm
        if (!p.Side)
        {
            float ax = cx - (p.Fx == 0 ? 9 : p.Fx * 8);
            c.Rect((int)ax - 2, (int)(ground - 28 + bob), 3, 9, tunic.Shade(0.85f));
        }

        // Head
        float hy0 = ground - 40 + bob;
        c.Ellipse(cx + p.Fx, hy0, 8.5f, 8.5f, skin);
        if (p.FacesViewer)
        {
            c.Ellipse(cx + p.Fx, hy0 - 4, 8.5f, 5f, hairColor);
            if (beard) c.Ellipse(cx + p.Fx * 2, hy0 + 7, 5.5f, 4.5f, hairColor);
            int ey = (int)(hy0 + 1);
            if (p.Fx == 0)
            {
                c.Rect((int)cx - 4, ey, 2, 3, Eye);
                c.Rect((int)cx + 2, ey, 2, 3, Eye);
            }
            else
            {
                c.Rect((int)(cx + p.Fx * 5) - 1, ey, 2, 3, Eye);
                if (!p.Side) c.Rect((int)(cx + p.Fx * 1) - 1, ey, 2, 3, Eye);
            }
        }
        else
        {
            c.Ellipse(cx + p.Fx, hy0 - 1, 8.5f, 8f, hairColor);
        }

        if (p.FacesViewer) WeaponArm();
    }

    /// <summary>Head-and-shoulders bust with an expression and a small symbol (placeholder for real art).</summary>
    public static void Portrait(Canvas c, string expr, Rgba cloth, Rgba skin, Rgba hair, bool beard)
    {
        // Shoulders and collar
        c.Ellipse(48, 134, 44, 36, cloth, cloth.Shade(0.8f));
        c.Rect(40, 92, 16, 14, skin.Shade(0.9f));
        c.Ellipse(48, 102, 12, 5, cloth.Shade(1.15f));
        // Head, turned slightly to the right
        c.Ellipse(50, 62, 23, 27, skin);
        c.Ellipse(72, 64, 3, 5, skin.Shade(0.9f));
        // Hair swept to the right so flipping is visible
        c.Ellipse(46, 42, 26, 16, hair);
        c.Ellipse(30, 52, 8, 16, hair);
        c.Ellipse(62, 38, 14, 8, hair.Shade(1.1f));
        if (beard)
            c.Ellipse(52, 86, 15, 12, hair);

        var eye = new Rgba(30, 24, 36);
        var brow = hair.Shade(0.6f);
        int ly = 60, lx = 42, rx = 60;
        switch (expr)
        {
            case "happy":
                c.Line(lx - 3, ly + 1, lx, ly - 2, eye, 2); c.Line(lx, ly - 2, lx + 3, ly + 1, eye, 2);
                c.Line(rx - 3, ly + 1, rx, ly - 2, eye, 2); c.Line(rx, ly - 2, rx + 3, ly + 1, eye, 2);
                if (!beard) { c.Line(44, 76, 50, 80, eye, 2); c.Line(50, 80, 57, 76, eye, 2); }
                else c.Line(46, 79, 56, 79, eye, 2);
                c.Line(82, 18, 82, 30, new Rgba(255, 230, 120), 2); c.Line(76, 24, 88, 24, new Rgba(255, 230, 120), 2);
                break;
            case "angry":
                c.Line(lx - 5, ly - 9, lx + 4, ly - 5, brow, 3); c.Line(rx - 4, ly - 5, rx + 5, ly - 9, brow, 3);
                c.Rect(lx - 2, ly - 1, 4, 4, eye); c.Rect(rx - 2, ly - 1, 4, 4, eye);
                c.Line(45, 80, 50, 77, eye, 2); c.Line(50, 77, 56, 80, eye, 2);
                var red = new Rgba(220, 50, 50);
                c.Line(78, 22, 84, 28, red, 2); c.Line(84, 22, 78, 28, red, 2); c.Line(81, 18, 81, 32, red, 2);
                break;
            case "sad":
                c.Line(lx - 5, ly - 5, lx + 4, ly - 9, brow, 2); c.Line(rx - 4, ly - 9, rx + 5, ly - 5, brow, 2);
                c.Rect(lx - 2, ly, 4, 3, eye); c.Rect(rx - 2, ly, 4, 3, eye);
                c.Line(45, 80, 50, 77, eye, 2); c.Line(50, 77, 56, 80, eye, 2);
                c.Ellipse(rx + 3, ly + 9, 2, 3, new Rgba(120, 180, 255));
                break;
            case "surprised":
                c.Line(lx - 4, ly - 10, lx + 4, ly - 10, brow, 2); c.Line(rx - 4, ly - 10, rx + 4, ly - 10, brow, 2);
                c.Ellipse(lx, ly, 3.5f, 4.5f, eye); c.Ellipse(rx, ly, 3.5f, 4.5f, eye);
                c.Ellipse(lx - 1, ly - 2, 1.2f, 1.2f, new Rgba(255, 255, 255)); c.Ellipse(rx - 1, ly - 2, 1.2f, 1.2f, new Rgba(255, 255, 255));
                c.Ellipse(50, 79, 3.5f, 4.5f, eye);
                c.Rect(80, 12, 4, 14, new Rgba(255, 220, 60)); c.Rect(80, 29, 4, 4, new Rgba(255, 220, 60));
                break;
            default:
                c.Line(lx - 4, ly - 7, lx + 4, ly - 7, brow, 2); c.Line(rx - 4, ly - 7, rx + 4, ly - 7, brow, 2);
                c.Rect(lx - 2, ly - 1, 4, 5, eye); c.Rect(rx - 2, ly - 1, 4, 5, eye);
                c.Line(46, 78, 55, 78, eye, 2);
                break;
        }
    }

    /// <summary>A jelly blob that hops when walking and lunges when attacking.</summary>
    public static void Blob(Canvas c, Pose p, Rgba body, Rgba light)
    {
        float cx = c.W / 2f;
        int ground = c.H - 3;
        float squash = p.Anim switch
        {
            "idle" => MathF.Sin(p.Phase) * 0.08f,
            "walk" => MathF.Cos(p.Phase) * 0.15f,
            _ => 0f,
        };
        float hop = p.Anim == "walk" ? MathF.Max(0f, MathF.Sin(p.Phase)) * 6f : 0f;
        float lunge = p.Anim == "attack" ? new[] { 0f, -2f, 4f, 9f, 5f, 1f }[Math.Min(p.Frame, 5)] : 0f;

        float rx = 14f * (1f + squash), ry = 11f * (1f - squash);
        float bx = cx + p.Fx * lunge, by = ground - ry - hop + p.Fy * lunge * 0.3f;
        c.Ellipse(bx, by, rx, ry, body, body.Shade(0.78f));
        c.Ellipse(bx - rx * 0.4f, by - ry * 0.45f, 3f, 2.2f, light);

        if (p.FacesViewer)
        {
            int ey = (int)(by - 1);
            if (p.Fx == 0) { c.Rect((int)bx - 6, ey, 3, 4, Eye); c.Rect((int)bx + 3, ey, 3, 4, Eye); }
            else { c.Rect((int)(bx + p.Fx * 7) - 1, ey, 3, 4, Eye); if (!p.Side) c.Rect((int)(bx + p.Fx * 1) - 1, ey, 3, 4, Eye); }
        }
    }

    /// <summary>A walking mushroom with a spotted cap; headbutts when attacking.</summary>
    public static void Mushroom(Canvas c, Pose p, Rgba cap, Rgba stem)
    {
        float cx = c.W / 2f;
        int ground = c.H - 3;
        float swing = p.Anim == "walk" ? MathF.Sin(p.Phase) : 0f;
        float bob = p.Anim == "walk" ? MathF.Abs(swing) * -2f : (p.Anim == "idle" && p.Frame % 2 == 1 ? 1f : 0f);
        float butt = p.Anim == "attack" ? new[] { 0f, -2f, 3f, 7f, 4f, 1f }[Math.Min(p.Frame, 5)] : 0f;

        for (int leg = -1; leg <= 1; leg += 2)
        {
            float lift = MathF.Max(0f, swing * leg) * 3f;
            c.Rect((int)(cx + leg * (p.Side ? 1 : 4) - 2 + (p.Side ? swing * leg * 3 * p.Fx : 0)), (int)(ground - 6 + bob), 4, (int)(6 - lift), Boots);
        }
        c.Ellipse(cx, ground - 13 + bob, p.Side ? 6f : 8f, 9f, stem, stem.Shade(0.85f));
        if (p.FacesViewer)
        {
            int ey = (int)(ground - 14 + bob);
            if (p.Fx == 0) { c.Rect((int)cx - 4, ey, 2, 3, Eye); c.Rect((int)cx + 2, ey, 2, 3, Eye); }
            else { c.Rect((int)(cx + p.Fx * 4) - 1, ey, 2, 3, Eye); }
        }
        float capX = cx + p.Fx * butt, capY = ground - 26 + bob + p.Fy * butt * 0.3f;
        c.Ellipse(capX, capY, 16f, 9f, cap, cap.Shade(0.8f));
        foreach (var (sx, sy) in new[] { (-8f, -2f), (5f, -4f), (-1f, -6f), (10f, 1f) })
            c.Ellipse(capX + sx + p.Fx * 2, capY + sy, 2.2f, 1.8f, stem);
    }
}

static class Png
{
    public static void Write(string path, Canvas c)
    {
        using var fs = File.Create(path);
        fs.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);

        var ihdr = new byte[13];
        BE(ihdr, 0, (uint)c.W); BE(ihdr, 4, (uint)c.H);
        ihdr[8] = 8; ihdr[9] = 6; // 8-bit RGBA
        Chunk(fs, "IHDR", ihdr);

        using var raw = new MemoryStream();
        using (var z = new ZLibStream(raw, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            var row = new byte[1 + c.W * 4];
            for (int y = 0; y < c.H; y++)
            {
                row[0] = 0;
                for (int x = 0; x < c.W; x++)
                {
                    var p = c.Px[y * c.W + x];
                    row[1 + x * 4] = p.R; row[2 + x * 4] = p.G; row[3 + x * 4] = p.B; row[4 + x * 4] = p.A;
                }
                z.Write(row);
            }
        }
        Chunk(fs, "IDAT", raw.ToArray());
        Chunk(fs, "IEND", []);
    }

    static void Chunk(Stream s, string type, byte[] data)
    {
        var len = new byte[4]; BE(len, 0, (uint)data.Length); s.Write(len);
        var td = new byte[4 + data.Length];
        for (int i = 0; i < 4; i++) td[i] = (byte)type[i];
        data.CopyTo(td, 4);
        s.Write(td);
        var crc = new byte[4]; BE(crc, 0, Crc(td)); s.Write(crc);
    }

    static void BE(byte[] b, int o, uint v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }

    static uint Crc(byte[] data)
    {
        uint c = 0xFFFFFFFF;
        foreach (var b in data)
        {
            c ^= b;
            for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
        }
        return c ^ 0xFFFFFFFF;
    }
}
