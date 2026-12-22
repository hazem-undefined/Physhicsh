using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Raylib_cs;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Physhicsh.Data;

public static class JsonSerializerConfig
{
    private static readonly Dictionary<Type, HashSet<string>> _allowed = new()
    {
        [typeof(Camera2D)] = ["Offset", "Target", "Rotation", "Zoom"]
    };

    public static readonly JsonSerializerSettings Settings = new()
    {
        TypeNameHandling = TypeNameHandling.None,
        ContractResolver = new AllowList(),
        Converters = [new PhysicsObjectJsonConverter()],
        MissingMemberHandling = MissingMemberHandling.Error,
        ConstructorHandling = ConstructorHandling.AllowNonPublicDefaultConstructor,
        NullValueHandling = NullValueHandling.Include,
        ObjectCreationHandling = ObjectCreationHandling.Replace
    };

    private sealed class AllowList : DefaultContractResolver
    {
        protected override IList<JsonProperty> CreateProperties(Type type, MemberSerialization memberSerialization)
        {
            if (type.IsValueType && !type.IsPrimitive && !type.IsEnum)
                memberSerialization = MemberSerialization.Fields;

            IList<JsonProperty> properties = base.CreateProperties(type, memberSerialization);
            if (!_allowed.TryGetValue(type, out HashSet<string>? allowed))
                return properties;

            return properties.Where(property => allowed.Contains(property.PropertyName)).ToList();
        }
    }
}
