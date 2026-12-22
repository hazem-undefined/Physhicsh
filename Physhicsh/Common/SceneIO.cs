using nkast.Aether.Physics2D.Dynamics;
using Physhicsh.Debug;
using Physhicsh.Physics.PhysicsObjects;
using Physhicsh.Scenes;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Physhicsh.Common;

public sealed class SceneIO
{
    public SceneManager SceneManager { get; } = new();
    public Scene CurrentScene { get; private set; } = new();
    public string SettingsImportExportMsg { get; private set; } = string.Empty;

    private readonly World _currentWorld;
    private readonly EditorState _edState;
    private readonly ObjectRegistry _reg;
    private readonly CoreContext _core;

    public SceneIO(CoreContext core, World currentWorld, EditorState edState, ObjectRegistry reg)
    {
        _core = core;
        _currentWorld = currentWorld;
        _edState = edState;
        _reg = reg;
    }

    public void LoadScene(string path)
    {
        Scene? scene;
        try
        {
            scene = SceneManager.LoadSceneFromFile(path);
        }
        catch (Exception ex)
        {
            ReportLoadFailure(path, ex);
            return;
        }

        if (scene is null)
        {
            SettingsImportExportMsg = $"Couldn't find {Path.GetFileName(path)}.";
            return;
        }

        List<PhysicsObject> started = [];
        try
        {
            foreach (PhysicsObject obj in scene.Objects)
            {
                started.Add(obj);
                obj.Start(_currentWorld);
            }
        }
        catch (Exception ex)
        {
            foreach (PhysicsObject obj in started)
            {
                if (obj.Body is null)
                    continue;

                try { obj.Delete(); }
                catch (Exception cleanupException) { Log.Error(cleanupException.Message); }
            }

            ReportLoadFailure(path, ex);
            return;
        }

        ClearAllPhysObjects();
        _reg.PhysicsObjects.AddRange(started);
        CurrentScene = scene;

        if (scene.Camera is { } camera)
            _core.Camera = camera;

        SettingsImportExportMsg = $"Loaded {Path.GetFileName(path)}";
    }

    public void SaveScene(string path)
    {
        Scene scene = new()
        {
            Objects = [.. _reg.PhysicsObjects],
            Camera = _core.Camera
        };

        try
        {
            string savedPath = SceneManager.SaveSceneToFile(path, scene);
            CurrentScene = scene;
            SettingsImportExportMsg = $"Saved to {savedPath}";
        }
        catch (Exception ex)
        {
            SettingsImportExportMsg = $"Couldn't save {Path.GetFileName(path)}, check log.";
            Log.Error(ex.Message);
        }
    }

    public void ClearAllPhysObjects()
    {
        _edState.PropertiesObject = null;
        _edState.PickedObject = null;

        foreach (PhysicsObject item in _reg.PhysicsObjects.ToArray())
            DeletePhysicsObject(item);

        _reg.PhysicsObjects.Clear();
        _reg.LatestDeletedObjects.Clear();
    }

    public void DeletePhysicsObject(PhysicsObject obj, bool storeInStack = false)
    {
        if (obj.Body == null || !_reg.PhysicsObjects.Contains(obj))
            return;

        if (storeInStack)
        {
            Dictionary<PhysicsObject, AethVec2> deleted = [];
            deleted.Add(obj.Clone(), obj.Body.Position);
            _reg.LatestDeletedObjects.Push(deleted);
        }

        obj.Delete();
        _reg.PhysicsObjects.Remove(obj);

        if (ReferenceEquals(_edState.PropertiesObject, obj))
            _edState.PropertiesObject = null;
        if (ReferenceEquals(_edState.PickedObject, obj))
            _edState.PickedObject = null;
    }

    private void ReportLoadFailure(string path, Exception exception)
    {
        SettingsImportExportMsg = $"Couldn't load {Path.GetFileName(path)}, check log.";
        Log.Error(exception.Message);
    }
}
