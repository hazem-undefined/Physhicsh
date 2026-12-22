using Newtonsoft.Json;
using Physhicsh.Physics.PhysicsObjects;
using Raylib_cs;
using System.Collections.Generic;

namespace Physhicsh.Scenes;

public class Scene
{
    [JsonProperty(Required = Required.Always)]
    public List<PhysicsObject> Objects { get; set; } = [];

    [JsonProperty]
    public Camera2D? Camera { get; set; }
}
