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
    public static void Humanoid(Canvas c, Pose p, Rgba tunic, Rgba skin)
    {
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
            c.Ellipse(cx + p.Fx, hy0 - 4, 8.5f, 5f, Hair);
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
            c.Ellipse(cx + p.Fx, hy0 - 1, 8.5f, 8f, Hair);
        }

        if (p.FacesViewer) WeaponArm();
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
