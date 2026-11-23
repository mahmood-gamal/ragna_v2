using Godot;

namespace Game.Gameplay.World;

/// <summary>
/// Builds the low-poly tile meshes. Every mesh is centered in a 1 × 0.5 × 1 cell (GridMap centers items in cells).
/// Surface 0 is the walkable top, surface 1 the sides and bottom, so each can take its own material
/// (a <see cref="Fill"/> block has only the sides surface).
/// </summary>
public static class TileMeshFactory
{
    private const float H = 0.5f;   // half width
    private const float HY = 0.25f; // half height

    /// <summary>
    /// Side walls stop this far below the top face. Every cell has all its walls, and a wall's top edge lying
    /// exactly in the neighbor's top plane z-fights with it, which drew 1-pixel lines along tile rows.
    /// </summary>
    private const float SideDrop = 0.004f;

    /// <summary>Top faces overhang their walls by this much, which hides the <see cref="SideDrop"/> gap from the 45� camera.</summary>
    private const float T = H + 0.005f;

    /// <summary>Water surface sits this far below the top of its cell.</summary>
    public const float WaterSurfaceDrop = 0.1f;

    public static ArrayMesh Block(Material top, Material sides) => Box(HY, top, sides, T, HY - SideDrop);

    /// <summary>A buried block: full-height walls and a bottom, no top (the cell above covers it).</summary>
    public static ArrayMesh Fill(Material sides)
    {
        var mesh = new ArrayMesh();
        var st = Begin();
        AddWalls(st, -HY, HY);
        Commit(st, mesh, sides);
        return mesh;
    }

    /// <summary>A water-filled cell. No top overlap: overlapping transparent faces would draw darker seams.</summary>
    public static ArrayMesh WaterBlock(Material material) => Box(HY, material, material, H, HY);

    public static ArrayMesh WaterSurface(Material material) => Box(HY - WaterSurfaceDrop, material, material, H, HY - WaterSurfaceDrop);

    /// <summary>A ramp rising from the +Z edge (low) to the -Z edge (high), i.e. its high edge faces north.</summary>
    public static ArrayMesh Ramp(Material top, Material sides)
    {
        var mesh = new ArrayMesh();
        var st = Begin();
        Quad(st, new(-T, -HY, T), new(T, -HY, T), new(T, HY, -T), new(-T, HY, -T), new Vector3(0, 1, 1));
        Commit(st, mesh, top);

        st = Begin();
        const float wallTop = HY - SideDrop;
        // back wall (north)
        Quad(st, new(-H, -HY, -H), new(H, -HY, -H), new(H, wallTop, -H), new(-H, wallTop, -H), Vector3.Forward);
        // side triangles
        Tri(st, new(-H, -HY, H), new(-H, -HY, -H), new(-H, wallTop, -H), Vector3.Left);
        Tri(st, new(H, -HY, H), new(H, -HY, -H), new(H, wallTop, -H), Vector3.Right);
        // bottom
        Quad(st, new(-H, -HY, -H), new(H, -HY, -H), new(H, -HY, H), new(-H, -HY, H), Vector3.Down);
        Commit(st, mesh, sides);
        return mesh;
    }

    /// <summary>Convex collision for the ramp, matching <see cref="Ramp"/>.</summary>
    public static ConvexPolygonShape3D RampShape() => new()
    {
        Points =
        [
            new(-H, -HY, H), new(H, -HY, H),
            new(-H, -HY, -H), new(H, -HY, -H),
            new(-H, HY, -H), new(H, HY, -H),
        ],
    };

    public static BoxShape3D BlockShape() => new() { Size = new Vector3(1f, 0.5f, 1f) };

    private static ArrayMesh Box(float topY, Material top, Material sides, float topHalf, float wallTop)
    {
        var mesh = new ArrayMesh();
        float b = -HY;

        var st = Begin();
        float t = topHalf;
        Quad(st, new(-t, topY, -t), new(t, topY, -t), new(t, topY, t), new(-t, topY, t), Vector3.Up);
        Commit(st, mesh, top);

        st = Begin();
        AddWalls(st, b, wallTop);
        Commit(st, mesh, sides);
        return mesh;
    }

    /// <summary>Four walls from <paramref name="b"/> up to <paramref name="w"/>, plus the bottom.</summary>
    private static void AddWalls(SurfaceTool st, float b, float w)
    {
        Quad(st, new(-H, b, H), new(H, b, H), new(H, w, H), new(-H, w, H), Vector3.Back);
        Quad(st, new(H, b, -H), new(-H, b, -H), new(-H, w, -H), new(H, w, -H), Vector3.Forward);
        Quad(st, new(H, b, H), new(H, b, -H), new(H, w, -H), new(H, w, H), Vector3.Right);
        Quad(st, new(-H, b, -H), new(-H, b, H), new(-H, w, H), new(-H, w, -H), Vector3.Left);
        Quad(st, new(-H, b, -H), new(H, b, -H), new(H, b, H), new(-H, b, H), Vector3.Down);
    }

    private static SurfaceTool Begin()
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        return st;
    }

    private static void Commit(SurfaceTool st, ArrayMesh mesh, Material material)
    {
        st.SetMaterial(material);
        st.Commit(mesh);
    }

    private static void Quad(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
    {
        Tri(st, a, b, c, outward);
        Tri(st, a, c, d, outward);
    }

    /// <summary>
    /// Adds a flat-shaded triangle facing <paramref name="outward"/>. Godot treats clockwise winding
    /// (seen from the front) as front-facing, so the vertex order is fixed up here instead of by hand.
    /// </summary>
    private static void Tri(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
    {
        var normal = (b - a).Cross(c - a).Normalized();
        if (normal.Dot(outward) < 0f)
            normal = -normal;
        else
            (b, c) = (c, b); // cross product pointed outward = counter-clockwise; flip to clockwise

        foreach (var v in new[] { a, b, c })
        {
            st.SetNormal(normal);
            st.SetUV(Uv(v, normal));
            st.AddVertex(v);
        }
    }

    /// <summary>Planar UVs: tops map X/Z across the full texture; sides map one cell's height to half the texture.</summary>
    private static Vector2 Uv(Vector3 v, Vector3 normal)
    {
        if (Mathf.Abs(normal.Y) > 0.5f) // clamped so the overlap doesn't wrap to the far edge of the texture
            return new Vector2(Mathf.Clamp(v.X + H, 0f, 1f), Mathf.Clamp(v.Z + H, 0f, 1f));
        float u = Mathf.Abs(normal.X) > Mathf.Abs(normal.Z) ? v.Z + H : v.X + H;
        return new Vector2(u, HY - v.Y);
    }
}
