using System.Text.Json.Serialization;

namespace SupportDesk.Application.Common;

// Tells "property absent" (IsSet == false) apart from "property present with null", which a plain
// nullable member cannot. PATCH bodies use it so that null can mean "clear" and absent can mean "keep".
[JsonConverter(typeof(OptionalJsonConverterFactory))]
public readonly record struct Optional<T>(bool IsSet, T? Value);
