using Godot;

namespace Game.Gameplay.World;

/// <summary>
/// Builds the low-poly tile meshes. Every mesh is centered in a 1 × 0.5 × 1 cell (GridMap centers items in cells).
/// Surface 0 is the walkable top, surface 1 the sides and bottom, so each can take its own material.
/// </summary>
public static class TileMeshFactory
{
    private const float H = 0.5f;   // half width
    private const float HY = 0.25f; // half height

    /// <summary>Water surface sits this far below the top of its cell.</summary>
    public const float WaterSurfaceDrop = 0.1f;

    public static ArrayMesh Block(Material top, Material sides) => Box(HY, top, sides);

    public static ArrayMesh WaterSurface(Material material) => Box(HY - WaterSurfaceDrop, material, material);

    /// <summary>A ramp rising from the +Z edge (low) to the -Z edge (high), i.e. its high edge faces north.</summary>
    public static ArrayMesh Ramp(Material top, Material sides)
    {
        var lowFront = new[] { new Vector3(-H, -HY, H), new Vector3(H, -HY, H) };
        var highBack = new[] { new Vector3(-H, HY, -H), new Vector3(H, HY, -H) };

        var mesh = new ArrayMesh();
        var st = Begin();
        Quad(st, lowFront[0], lowFront[1], highBack[1], highBack[0], new Vector3(0, 1, 1));
        Commit(st, mesh, top);

        st = Begin();
        // back wall (north)
        Quad(st, new(-H, -HY, -H), new(H, -HY, -H), highBack[1], highBack[0], Vector3.Forward);
        // side triangles
        Tri(st, new(-H, -HY, H), new(-H, -HY, -H), new(-H, HY, -H), Vector3.Left);
        Tri(st, new(H, -HY, H), new(H, -HY, -H), new(H, HY, -H), Vector3.Right);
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

    private static ArrayMesh Box(float topY, Material top, Material sides)
    {
        var mesh = new ArrayMesh();
        float b = -HY;

        var st = Begin();
        Quad(st, new(-H, topY, -H), new(H, topY, -H), new(H, topY, H), new(-H, topY, H), Vector3.Up);
        Commit(st, mesh, top);

        st = Begin();
        Quad(st, new(-H, b, H), new(H, b, H), new(H, topY, H), new(-H, topY, H), Vector3.Back);
        Quad(st, new(H, b, -H), new(-H, b, -H), new(-H, topY, -H), new(H, topY, -H), Vector3.Forward);
        Quad(st, new(H, b, H), new(H, b, -H), new(H, topY, -H), new(H, topY, H), Vector3.Right);
        Quad(st, new(-H, b, -H), new(-H, b, H), new(-H, topY, H), new(-H, topY, -H), Vector3.Left);
        Quad(st, new(-H, b, -H), new(H, b, -H), new(H, b, H), new(-H, b, H), Vector3.Down);
        Commit(st, mesh, sides);
        return mesh;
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
        if (Mathf.Abs(normal.Y) > 0.5f)
            return new Vector2(v.X + H, v.Z + H);
        float u = Mathf.Abs(normal.X) > Mathf.Abs(normal.Z) ? v.Z + H : v.X + H;
        return new Vector2(u, HY - v.Y);
    }
}
