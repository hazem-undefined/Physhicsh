using ImGuiNET;
using Newtonsoft.Json;
using nkast.Aether.Physics2D.Collision.Shapes;
using nkast.Aether.Physics2D.Dynamics;
using Physhicsh.Config;
using Physhicsh.Extensions;
using Raylib_cs;
using System;

namespace Physhicsh.Physics.PhysicsObjects
{
    public class RectanglePhysicsObject : PhysicsObject
    {
        public AethVec2 Size;
        private readonly float _density;
        private float _widthPx;
        private float _heightPx;
        private Rectangle _rec;
        private AethVec2 _origin;
        private float _rotationDegrees;
        [JsonConstructor]
        public RectanglePhysicsObject(float x, float y, float width, float height, RayColor color, float density = 1f, BodyType bodyType = BodyType.Dynamic)
            : base(x, y, color, bodyType)
        {
            Size = new AethVec2(width, height);
            _density = density;
        }


        private RectanglePhysicsObject(RectanglePhysicsObject source) : base(source)
        {
            Size = source.Size;
            _density = source._density;
        }

        protected override PhysicsObject CreateCopy() => new RectanglePhysicsObject(this);

        public override void Start(World world)
        {
            base.Start(world);
            BuildFixture();
            ApplyInitialState();
        }

        public override void Draw()
        {
            base.Draw();

            (_widthPx, _heightPx) = MeasurePolygon(Fixture.Shape as PolygonShape);
            AethVec2 screenPos = Body.Position.WorldToScreen();

            _rec = new(screenPos.X, screenPos.Y, _widthPx, _heightPx);
            _origin = new(_widthPx / 2f, _heightPx / 2f);
            _rotationDegrees = -Body.Rotation * (180f / MathF.PI);

            Raylib.DrawRectanglePro(_rec, _origin.ToNumericsVector2(), _rotationDegrees, Color);
        }

        // Vibe coded
        public override void DrawOutline()
        {
            AethVec2 center = new(_rec.X, _rec.Y);

            float rad = _rotationDegrees * MathF.PI / 180f;
            float cos = MathF.Cos(rad);
            float sin = MathF.Sin(rad);

            float hw = _origin.X;
            float hh = _origin.Y;

            float thickness = SystemConfig.Instance.Graphics.OutlineThickness;
            float half = thickness / 2f;
            RayColor color = SystemConfig.Instance.Graphics.OutLineColor;

            Span<float> lx = [-hw, hw, hw, -hw];
            Span<float> ly = [-hh, -hh, hh, hh];
            Span<SysVec2> corners = stackalloc SysVec2[4];

            for (int i = 0; i < 4; i++)
            {
                float rx = (lx[i] * cos) - ly[i] * sin;
                float ry = (lx[i] * sin) + ly[i] * cos;
                corners[i] = new SysVec2(center.X + rx, center.Y + ry);
            }

            for (int i = 0; i < 4; i++)
            {
                SysVec2 a = corners[i];
                SysVec2 b = corners[(i + 1) % 4];

                SysVec2 dir = SysVec2.Normalize(b - a);
                SysVec2 ext = dir * half;

                Raylib.DrawLineEx(a - ext, b + ext, thickness, color);
            }
        }
        public void Resize(AethVec2 newSize)
        {
            if (newSize == AethVec2.Zero) return;
            if (newSize == Size) return;

            Size = newSize;

            float friction = Fixture.Friction;
            float restit = Fixture.Restitution;
            object tag = Fixture.Tag;

            Body.Remove(Fixture);

            BuildFixture();

            Fixture.Friction = friction;
            Fixture.Restitution = restit;
            Fixture.Tag = tag;

        }

        private void BuildFixture()
        {
            Fixture = Body.CreateRectangle(Size.X, Size.Y, _density, AethVec2.Zero);
            Fixture.Restitution = 0.3f;
            Fixture.Friction = 0.5f;

            Fixture.Tag = this;

        }

        // Vibe coded
        private static (float width, float height) MeasurePolygon(PolygonShape polygon)
        {
            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;

            foreach (AethVec2 v in polygon.Vertices)
            {
                minX = MathF.Min(minX, v.X);
                maxX = MathF.Max(maxX, v.X);
                minY = MathF.Min(minY, v.Y);
                maxY = MathF.Max(maxY, v.Y);
            }

            return ((maxX - minX) * SystemConfig.Instance.Graphics.PPM, (maxY - minY) * Config.SystemConfig.Instance.Graphics.PPM);
        }
        public override void Properties()
        {
            base.Properties();

            SysVec2 sizeRefSlider = Size.ToNumericsVector2();
            SysVec2 limit = SystemConfig.Instance.Limits.RectangleSpawnSizeLimit;
            if (ImGui.SliderFloat2("Size", ref sizeRefSlider, limit.X, limit.Y))
            {
                Resize(sizeRefSlider.ToAetherVector2());
            }
        }
    }
}
