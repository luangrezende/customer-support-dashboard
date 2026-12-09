using System.Text.Json;
using System.Text.Json.Serialization;

namespace SupportDesk.Api.Http;

internal static class ApiJson
{
    public static void Configure(JsonSerializerOptions options) =>
        options.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
}
