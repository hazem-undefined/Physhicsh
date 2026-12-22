using nkast.Aether.Physics2D.Collision.Shapes;
using System.Collections.Generic;

namespace Physhicsh.Data.DTO;

public sealed class ShapeSaveDTO
{
    public ShapeType Kind { get; set; }
    public float Density { get; set; }
    public float? Radius { get; set; }
    public SysVec2 Position { get; set; }
    public List<AethVec2>? Vertices { get; set; }
    public AethVec2 Vertex1 { get; set; }
    public AethVec2 Vertex2 { get; set; }

    public static ShapeSaveDTO ToData(Shape s) => s switch
    {
        CircleShape c => new() { Kind = c.ShapeType, Radius = c.Radius, Density = c.Density, Position = new(c.Position.X, c.Position.Y) },
        PolygonShape p => new() { Kind = p.ShapeType, Vertices = p.Vertices, Density = p.Density },
        _ => throw new KeyNotFoundException($"Invalid shape {s.ShapeType}"),
    };

    public static Shape FromData(ShapeSaveDTO d) => d.Kind switch
    {
        ShapeType.Circle when d.Radius is { } radius => new CircleShape(radius, d.Density) { Density = d.Density, Position = new(d.Position.X, d.Position.Y) },
        ShapeType.Polygon when d.Vertices is not null => new PolygonShape(new(d.Vertices), d.Density),
        _ => throw new KeyNotFoundException($"Invalid or incomplete shape data for {d.Kind}.")
    };
}
