using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SupportDesk.Application.Common;

namespace SupportDesk.Api.Http;

// Binding failures (malformed JSON, unknown enum names, bad query values) use the same error shape as validation.
internal static class InvalidModelStateResponse
{
    public static IActionResult Create(ActionContext context)
    {
        var details = context.ModelState
            .Where(entry => entry.Value is { Errors.Count: > 0 })
            .ToDictionary(
                entry => ToFieldName(entry.Key),
                entry => entry.Value!.Errors.Select(Describe).Distinct().ToArray());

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
