using Newtonsoft.Json;
using Physhicsh.Data;
using Physhicsh.Utils;
using System;
using System.IO;

namespace Physhicsh.Scenes;

public sealed class SceneManager
{
    public Scene? LoadSceneFromFile(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        string resolvedPath = Format(path);
        if (!File.Exists(resolvedPath))
            return null;

        try
        {
            string json = File.ReadAllText(resolvedPath);
            Scene? scene = JsonConvert.DeserializeObject<Scene>(json, JsonSerializerConfig.Settings);
            Validate(scene, resolvedPath);
            return scene;
        }
        catch (JsonException ex)
        {
            throw new FileLoadException($"'{resolvedPath}' is not a valid scene file.", ex);
        }
    }

    public string SaveSceneToFile(string path, Scene scene)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(scene);
        Validate(scene, path);

        string resolvedPath = Format(path);
        string? directory = Path.GetDirectoryName(resolvedPath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        string json = JsonConvert.SerializeObject(scene, JsonSerializerConfig.Settings);
        File.WriteAllText(resolvedPath, json);
        return resolvedPath;
    }

    private static void Validate(Scene? scene, string path)
    {
        if (scene is null)
            throw new FileLoadException($"'{path}' does not contain a scene.");
        if (scene.Objects is null)
            throw new FileLoadException($"'{path}' is missing the Objects collection.");

        for (int i = 0; i < scene.Objects.Count; i++)
        {
            if (scene.Objects[i] is null)
                throw new FileLoadException($"'{path}' contains a null object at index {i}.");
        }

        if (scene.Camera is { } camera
            && (!float.IsFinite(camera.Offset.X) || !float.IsFinite(camera.Offset.Y)
                || !float.IsFinite(camera.Target.X) || !float.IsFinite(camera.Target.Y)
                || !float.IsFinite(camera.Rotation) || !float.IsFinite(camera.Zoom) || camera.Zoom <= 0f))
        {
            throw new FileLoadException($"'{path}' contains an invalid camera.");
        }
    }

    private static string Format(string path)
    {
        if (Path.IsPathRooted(path)
            && path.EndsWith(Config.SystemConfig.PHYSHICSH_SCENE_FILE, StringComparison.OrdinalIgnoreCase))
        {
            return path;
        }

        return FormatUtils.FormatPath(path, Config.SystemConfig.PHYSHICSH_SCENE_FILE, Config.SystemConfig.Instance.Paths.ScenesPath);
    }
}
