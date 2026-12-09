using System.Text.Json;
using System.Text.Json.Serialization;

namespace SupportDesk.Application.Common;

internal sealed class OptionalJsonConverter<T> : JsonConverter<Optional<T>>
{
    // Without this an explicit null would be turned into default(Optional<T>), i.e. "absent".
    public override bool HandleNull => true;

    public override Optional<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        new(true, JsonSerializer.Deserialize<T>(ref reader, options));

    public override void Write(Utf8JsonWriter writer, Optional<T> value, JsonSerializerOptions options)
    {
        if (value.IsSet)
        {
            JsonSerializer.Serialize(writer, value.Value, options);
        }
        else
        {
            writer.WriteNullValue();
        }
    }
}
