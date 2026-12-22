using Physhicsh.Json.DTO;
using Physhicsh.Physics.PhysicsObjects;
using Raylib_cs;
using System;

namespace Physhicsh.Data.DTO;

public sealed class PhysicsObjectDTO
{
    public string Kind { get; set; } = string.Empty;
    public BodySaveDTO? Body { get; set; }
    public ShapeSaveDTO? Shape { get; set; }
    public RayColor Color { get; set; }
    public bool Locked { get; set; }
    public bool Gay { get; set; }
    public float Friction { get; set; }
    public float Restitution { get; set; }

    public static PhysicsObjectDTO FromObject(PhysicsObject physicsObject)
    {
        ArgumentNullException.ThrowIfNull(physicsObject);

        if (physicsObject.Body is null || physicsObject.Fixture is null)
            throw new InvalidOperationException($"Cannot save unstarted or incomplete {physicsObject.GetType().Name}.");

        string kind = physicsObject switch
        {
            CirclePhysicsObject => "circle",
            RectanglePhysicsObject => "rectangle",
            _ => throw new NotSupportedException($"Scene saving is not registered for {physicsObject.GetType().FullName}.")
        };

        return new PhysicsObjectDTO
        {
            Kind = kind,
            Body = BodySaveDTO.ToData(physicsObject.Body),
            Shape = ShapeSaveDTO.ToData(physicsObject.Fixture.Shape),
            Color = physicsObject.Color,
            Locked = physicsObject.Locked,
            Gay = physicsObject.Gay,
            Friction = physicsObject.Fixture.Friction,
            Restitution = physicsObject.Fixture.Restitution
        };
    }

    public PhysicsObject ToObject()
    {
        if (Body is null || Shape is null)
            throw new InvalidOperationException("Scene object is missing its body or shape data.");

        PhysicsObject physicsObject = Kind switch
        {
            "circle" => CreateCircle(),
            "rectangle" => CreateRectangle(),
            _ => throw new NotSupportedException($"Scene object kind '{Kind}' is not supported.")
        };

        physicsObject.RestoreFromSave(Body, Color, Locked, Gay, Friction, Restitution);
        return physicsObject;
    }

    private CirclePhysicsObject CreateCircle()
    {
        if (Shape?.Kind != nkast.Aether.Physics2D.Collision.Shapes.ShapeType.Circle || Shape.Radius is not { } radius)
            throw new InvalidOperationException("Circle scene object has invalid shape data.");

        return new CirclePhysicsObject(Body!.Position.X, Body.Position.Y, radius, Color, Shape.Density, Body.BodyType);
    }

    private RectanglePhysicsObject CreateRectangle()
    {
        if (Shape?.Kind != nkast.Aether.Physics2D.Collision.Shapes.ShapeType.Polygon || Shape.Vertices is not { Count: > 0 } vertices)
            throw new InvalidOperationException("Rectangle scene object has invalid shape data.");

        float minX = float.MaxValue;
        float maxX = float.MinValue;
        float minY = float.MaxValue;
        float maxY = float.MinValue;
        foreach (AethVec2 vertex in vertices)
        {
            minX = MathF.Min(minX, vertex.X);
            maxX = MathF.Max(maxX, vertex.X);
            minY = MathF.Min(minY, vertex.Y);
            maxY = MathF.Max(maxY, vertex.Y);
        }

        float width = maxX - minX;
        float height = maxY - minY;
        if (width <= 0f || height <= 0f)
            throw new InvalidOperationException("Rectangle scene object has invalid dimensions.");

        return new RectanglePhysicsObject(Body!.Position.X, Body.Position.Y, width, height, Color, Shape.Density, Body.BodyType);
    }
}
