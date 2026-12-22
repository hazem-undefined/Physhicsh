using ImGuiNET;
using Newtonsoft.Json;
using nkast.Aether.Physics2D.Dynamics;
using Physhicsh.Config;
using Physhicsh.Debug;
using Physhicsh.Extensions;
using Physhicsh.Json.DTO;
using Physhicsh.Utils;
using Raylib_cs;
using System;

namespace Physhicsh.Physics.PhysicsObjects;

public sealed record PhysicsState(
    RayColor Color, bool Gay, bool Locked, BodyType BodyType,
    float Rotation, float Mass, float Friction, float Restitution);

public class PhysicsObject
{
    [JsonIgnore]
    public Body Body = null!;
    public BodySaveDTO BodyData { get; set; } = null!;
    public bool Gay { get; set; }
    public RayColor Color = Color.White;
    private RayColor _ogColorBeforeGay;
    public Fixture? Fixture { get; set; }
    public Texture2D? Texture;
    public bool Locked = false;
    private readonly TextureLoader _texLoader = new();
    private AethVec2 _startPosition = new();
    private BodyType _bodyType;
    private RayColor _randomColor;
    private float _t;
    private bool _seeded;
    private bool _started;
    private PhysicsState? _initState;
    public float SpawnRotation => GetState().Rotation;
    private bool _appliedInitialState = false;
    private float _restTime = 0f;
    public virtual void Start(World world)
    {
        if (_started) return;

        if (BodyData != null)
            Body = BodyData.Create(world);
        else
            Body = world.CreateBody(_startPosition, _initState?.Rotation ?? 0f, _initState?.BodyType ?? _bodyType);

        Body.Tag = this;

        Body.Awake = true;
        Body.Enabled = true;
        Body.SleepingAllowed = true;
        Body.ResetDynamics();

        _started = true;
    }


    public virtual void PhysicsUpdate(World world)
    {
        bool attached = Fixture is not null && Body.FixtureList.Contains(Fixture);
        if (!attached)
            Log.Error($"DETACHED fixture: {GetType().Name} at {Body.Position}");


        if (!_started) throw new Exception($"{this} didn't start.");
        if (!_appliedInitialState) throw new Exception($"{this} didn't apply initial state.");
        _bodyType = Body.BodyType;

        if (Body.BodyType == BodyType.Dynamic && Body.LinearVelocity.LengthSquared() < 0.0025f && MathF.Abs(Body.AngularVelocity) < 0.2f)
        {
            _restTime += Raylib.GetFrameTime();
            if (_restTime > 0.5f) Body.Awake = false;
        }
        else
        {
            _restTime = 0f;
        }
    }

    public virtual void Draw()
    {
        if (Gay)
        {
            if (!_seeded)
            {
                _ogColorBeforeGay = Color;
                _randomColor = RandomColorOnBlack();
                Color = _randomColor;
                _seeded = true;
            }

            _t += Raylib.GetFrameTime();
            float interval = SystemConfig.Instance.Graphics.GaySpeed;
            if (_t >= interval)
            {
                _t = 0f;
                _randomColor = RandomColorOnBlack();
            }

            Color = Color.Lerp(Color, _randomColor, 1f - MathF.Pow(0.001f, Raylib.GetFrameTime()));
            Color.A = 255;
        }
        else if (_seeded && !Gay)
        {
            Color = _ogColorBeforeGay;
        }
    }
    public virtual void DrawOutline()
    {

    }
    public virtual void Delete()
    {
        if (Body != null && Fixture != null && Body.FixtureList.Contains(Fixture)) Body.Remove(Fixture);

        Body.Tag = null;
        Body = null!;
    }
    protected PhysicsState GetState()
    {
        if (Body == null) return _initState ?? new PhysicsState(Color, Gay, Locked, _bodyType, 0f, 15f, 0.5f, 0.3f);

        return new PhysicsState(_seeded ? _ogColorBeforeGay : Color, Gay,
            Locked, _bodyType, Body.Rotation, Body.Mass,
            Fixture?.Friction ?? 0.5f, Fixture?.Restitution ?? 0.3f);
    }
    private static Color RandomColorOnBlack()
    {
        RayColor c = Raylib.ColorFromHSV(Random.Shared.NextSingle() * 360f, 0.9f, 0.9f);
        c.A = 255;
        return c;
    }
    public virtual void Properties()
    {
        SysVec3 color = Color.ToSysVector3();
        ImGuiUtils.DrawColorEdit3("Color",
            new ImColor(color.X, color.Y, color.Z),
            c => Color = new SysVec3(c.X, c.Y, c.Z).ToAetherVector3().ToColor());

        ImGuiUtils.DrawSliderFloat("Mass", Body.Mass, 0f, 100f, v => Body.Mass = v);
        ImGuiUtils.DrawSliderFloat("Rotation", Body.Rotation * (-180f / MathF.PI), -360f, 360f, x => Body.Rotation = -x * (MathF.PI / 180f));

        if (Fixture != null)
        {
            ImGuiUtils.DrawSliderFloat("Boingness", Fixture.Restitution, 0f, 2f, v => Fixture.Restitution = v);
            ImGuiUtils.DrawSliderFloat("Friction", Fixture.Friction, 0f, 2f, v => Fixture.Friction = v);
        }

        ImGuiUtils.DrawCheckbox("Lock", Locked, v => Locked = v);

        ImGui.Separator();
    }

    [JsonConstructor]
    public PhysicsObject(Body body, RayColor color, bool locked, Fixture fixture)
    {
        this.Body = body;
        this.Color = color;
        this.Locked = locked;
        this.Fixture = fixture;

        _startPosition = body.Position;
    }

    public PhysicsObject(float x, float y, RayColor color, BodyType bodyType = BodyType.Dynamic, bool locked = false)
    {
        this.Color = color;
        this.Locked = locked;
        this._startPosition = new(x, y);
        this._bodyType = bodyType;
    }

    protected PhysicsObject(PhysicsObject source)
    {
        PhysicsState state = source.GetState();

        _initState = state;
        Color = state.Color;
        Gay = state.Gay;
        Locked = state.Locked;
        _bodyType = state.BodyType;
        _startPosition = source.Body?.Position ?? source._startPosition;
    }

    public PhysicsObject Clone() => CreateCopy();

    protected virtual PhysicsObject CreateCopy() => new(this);

    /// <summary>
    /// This should be called at the end of every subclass Start(), after the fixture is built.
    /// </summary>
    protected void ApplyInitialState()
    {
        _appliedInitialState = true;

        if (_initState is not { } s) return;

        if (Fixture != null)
        {
            Fixture.Friction = s.Friction;
            Fixture.Restitution = s.Restitution;
        }

        if (s.Mass > 0f && Body.BodyType == BodyType.Dynamic) Body.Mass = s.Mass;
    }

    internal void RestoreFromSave(BodySaveDTO bodyData, RayColor color, bool locked, bool gay, float friction, float restitution)
    {
        BodyData = bodyData;
        _startPosition = bodyData.Position;
        _bodyType = bodyData.BodyType;
        Color = color;
        Locked = locked;
        Gay = gay;
        _initState = new PhysicsState(color, gay, locked, bodyData.BodyType, bodyData.Rotation, bodyData.Mass, friction, restitution);
    }
}
