using System.Text.Json;
using FluentValidation.Results;

namespace SupportDesk.Application.Common;

internal static class ValidationResultExtensions
{
    public static Error ToError(this ValidationResult result)
    {
        var details = result.Errors
            .GroupBy(failure => JsonNamingPolicy.CamelCase.ConvertName(failure.PropertyName))
            .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).Distinct().ToArray());

        return Error.Validation(details);
    }
}
