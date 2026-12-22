using nkast.Aether.Physics2D.Collision.Shapes;
using nkast.Aether.Physics2D.Dynamics;
using Physhicsh.Common;
using Physhicsh.Config;
using Physhicsh.Core.Input;
using Physhicsh.Debug;
using Physhicsh.Extensions;
using Physhicsh.Physics.PhysicsObjects;
using Physhicsh.Scenes;
using Physhicsh.UI;
using Physhicsh.UI.ImGuiWindows;
using Raylib_cs;
using rlImGui_cs;
using System;

namespace Physhicsh.Core;

public class MainWindow
{
    private InputController? _input;

    private readonly CoreContext _coreContext = new();
    private readonly EditorState _editorState = new();
    private readonly UiContext _ui = new();
    private readonly ObjectRegistry _objectReg = new();
    private SceneIO _sceneIO;
    private bool _screenSet = false;
    private int _screenWidth;
    private int _screenHeight;
    private readonly SceneSettings _sceneSettings = new();
    public void Start()
    {
        _coreContext.InitCamera();
        _coreContext.World.Init(_sceneSettings.GravityScale);

        _sceneIO = new(_coreContext, _coreContext.World.CurrentWorld, _editorState, _objectReg);

        _ui.Windows.Register(
            new DebugWindow(_coreContext, _objectReg, _editorState),
            new PropertiesWindow(_ui, _editorState),
            new SettingsWindow(_coreContext, _sceneIO, _ui));

        Raylib.SetConfigFlags(SystemConfig.Instance.Graphics.WindowFlags);

        _screenWidth = SystemConfig.Instance.Graphics.ScreenWidth;
        _screenHeight = SystemConfig.Instance.Graphics.ScreenHeight;
        Raylib.InitWindow(_screenWidth, _screenHeight, "Physhicsh");

        Raylib.SetWindowFocused();

        Raylib.SetTargetFPS(SystemConfig.Instance.Graphics.MaxFPS);

        InitializeImGui();

        _input = new(_editorState, _coreContext, _objectReg, _ui, _sceneIO);

        _sceneIO.LoadScene("demo");

        while (!Raylib.WindowShouldClose())
        {
            Update();
            GraphicsUpdate();
        }

        foreach (PhysicsObject o in _objectReg.PhysicsObjects)
        {
            bool attached = o.Fixture is not null && o.Body.FixtureList.Contains(o.Fixture);
            if (!attached) Log.Error($"DETACHED fixture: {o.GetType().Name} at {o.Body.Position}");
        }

        Raylib.CloseWindow();
    }

    private void InitializeImGui()
    {
        rlImGui.SetupUserFonts += io => _ui.Font.Load(io);
        rlImGui.Setup(true);
    }

    // :)
    private void SpawnDemoObjects()
    {
        _objectReg.PhysicsObjects.Add(new CirclePhysicsObject(0, 10, 0.5f, Color.Green));
        _objectReg.PhysicsObjects.Add(new RectanglePhysicsObject(0, 0, 1, 1, Color.DarkGray, 1));
        _objectReg.PhysicsObjects.Add(new RectanglePhysicsObject(5, 0, 1, 1, Color.DarkGray, 1));
        _objectReg.PhysicsObjects.Add(new RectanglePhysicsObject(0, -5, 10, 2, Color.SkyBlue, bodyType: BodyType.Static));
        _objectReg.PhysicsObjects.Add(new RectanglePhysicsObject(0, -10, 100, 2, Color.SkyBlue, bodyType: BodyType.Static));
        _objectReg.PhysicsObjects.Add(new RectanglePhysicsObject(20, -10, 1, 100, Color.SkyBlue, bodyType: BodyType.Static));
        _objectReg.PhysicsObjects.Add(new RectanglePhysicsObject(-20, -10, 1, 100, Color.SkyBlue, bodyType: BodyType.Static));
    }


    private void Update()
    {
        _coreContext.Profiler.Measure("PHYSICS", () => _coreContext.World.StepPhysics(Raylib.GetFrameTime()));
        _coreContext.Profiler.Measure("UPDATE", () => UpdatePhysicsObjects());

        if (Raylib.IsWindowResized())
        {
            int w = Raylib.GetScreenWidth();
            int h = Raylib.GetScreenHeight();

            _screenWidth = w;
            _screenHeight = h;
        }

        if (Raylib.IsMouseButtonPressed(MouseButton.Right))
        {
            AethVec2 worldPos = _input.MousePosWorld;
            PhysicsObject? target = _editorState.PickedObject;

            _ui.Popups.Show("##world_context", Raylib.GetMousePosition(), menu =>
            {
                menu.Item("Settings", () => _ui.Windows.Open(WindowId.Settings))
                    .Separator()
                    .SubMenu("Quick spawn", sub =>
                        ImGuiStaticPopups.DrawQuickSpawnMenu(_coreContext.World.CurrentWorld, worldPos, sub, _objectReg.PhysicsObjects));

                if (target is not null)
                {
                    menu.Separator()
                        .Item("Delete", () => _sceneIO.DeletePhysicsObject(target))
                        .Item("Properties", () =>
                        {
                            _editorState.PropertiesObject = target;
                            _ui.Windows.Open(WindowId.Properties);
                        });
                }
            });
        }


        foreach (PhysicsObject item in _objectReg.PhysicsObjects.ToArray())
        {
            if (IsOutOfBounds(item))
            {
                _sceneIO.DeletePhysicsObject(item);
            }
        }

        _input.Tick();
        _input.TickMouse();
    }

    private bool IsOutOfBounds(PhysicsObject item)
    {
        float boundsX = SystemConfig.Instance.Limits.BoundsLimit.X;
        float boundsY = SystemConfig.Instance.Limits.BoundsLimit.Y;

        return MathF.Abs(item.Body.Position.X) > boundsX || MathF.Abs(item.Body.Position.Y) > boundsY;
    }

    private void GraphicsUpdate()
    {
        Raylib.BeginDrawing();
        Raylib.ClearBackground(_coreContext.SceneSettings.CurrentBgColor);

        Raylib.BeginMode2D(_coreContext.GetRenderCamera());

        DrawPhysicsObjects();
        if (_input != null && _editorState.PickedObject != null)
        {
            _input.DrawSelectionLine();
        }

        Raylib.EndMode2D();

        rlImGui.Begin();

        _ui.Render();

        rlImGui.End();
        Raylib.EndDrawing();
    }

    private void UpdatePhysicsObjects()
    {
        foreach (PhysicsObject item in _objectReg.PhysicsObjects)
        {
            item.PhysicsUpdate(_coreContext.World.CurrentWorld);
            item.Gay = SystemConfig.Instance.Graphics.Gay;
        }
    }

    private void DrawPhysicsDebug()
    {
        float ppm = SystemConfig.Instance.Graphics.PPM;
        foreach (Body body in _coreContext.World.CurrentWorld.BodyList)
        {
            foreach (Fixture f in body.FixtureList)
            {
                switch (f.Shape)
                {
                    case CircleShape c:
                        SysVec2 center = body.GetWorldPoint(c.Position).WorldToScreen().ToNumericsVector2();
                        Raylib.DrawCircleLinesV(center, c.Radius * ppm, Color.Magenta);
                        break;
                    case PolygonShape p:
                        for (int i = 0; i < p.Vertices.Count; i++)
                        {
                            SysVec2 a = body.GetWorldPoint(p.Vertices[i]).WorldToScreen().ToNumericsVector2();
                            SysVec2 b = body.GetWorldPoint(p.Vertices[(i + 1) % p.Vertices.Count]).WorldToScreen().ToNumericsVector2();
                            Raylib.DrawLineV(a, b, Color.Magenta);
                        }
                        break;
                }
            }
        }
    }
    private void DrawPhysicsObjects()
    {
        foreach (PhysicsObject obj in _objectReg.PhysicsObjects)
        {
            obj.Draw();
            if (obj == _editorState.PickedObject && !obj.Locked && SystemConfig.Instance.Graphics.ShowOutline)
            {
                obj.DrawOutline();
            }
        }
    }

}