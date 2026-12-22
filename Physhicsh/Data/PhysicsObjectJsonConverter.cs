using Newtonsoft.Json;
using Physhicsh.Data.DTO;
using Physhicsh.Physics.PhysicsObjects;
using System;

namespace Physhicsh.Data;

public sealed class PhysicsObjectJsonConverter : JsonConverter
{
    public override bool CanConvert(Type objectType) => typeof(PhysicsObject).IsAssignableFrom(objectType);

    public override object? ReadJson(JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null)
            return null;

        PhysicsObjectDTO data = serializer.Deserialize<PhysicsObjectDTO>(reader)
            ?? throw new JsonSerializationException("Scene object data was empty.");
        return data.ToObject();
    }

    public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
    {
        if (value is null)
        {
            writer.WriteNull();
            return;
        }

        serializer.Serialize(writer, PhysicsObjectDTO.FromObject((PhysicsObject)value));
    }
}
