using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SupportDesk.Application.Common;

namespace SupportDesk.Api.Http;

// Different model-state keys can normalize to the same field name, so they are grouped before the dictionary is built.
// Binding failures (malformed JSON, unknown enum names, bad query values) use the same error shape as validation.
internal static class InvalidModelStateResponse
{
    public static IActionResult Create(ActionContext context)
    {
        var details = context.ModelState
            .Where(entry => entry.Value is { Errors.Count: > 0 })
            .GroupBy(entry => ToFieldName(entry.Key))
            .ToDictionary(
                group => group.Key,
                group => group.SelectMany(entry => entry.Value!.Errors).Select(Describe).Distinct().ToArray());

        return ApiProblems.ToResult(context.HttpContext, Error.Validation(details));
    }

    private static string ToFieldName(string key)
    {
        var name = key.TrimStart('$', '.');

        return name.Length == 0 ? "request" : JsonNamingPolicy.CamelCase.ConvertName(name);
    }

    // Deserialisation messages quote type names and byte positions, which should not reach the client.
    private static string Describe(ModelError error) =>
        error.Exception is not null || error.ErrorMessage.Contains("JSON", StringComparison.Ordinal)
            ? "The value is not valid."
            : error.ErrorMessage;
}
