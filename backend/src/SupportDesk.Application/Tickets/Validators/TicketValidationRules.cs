using System.Text.RegularExpressions;
using FluentValidation;
using SupportDesk.Application.Team;

namespace SupportDesk.Application.Tickets.Validators;

internal static partial class TicketValidationRules
{
    public const int TitleMin = 3;
    public const int TitleMax = 120;
    public const int DescriptionMax = 4000;
    public const int CustomerNameMax = 100;
    public const int CustomerEmailMax = 254;

    // Lengths are measured after trimming because the services store trimmed text.
    public static IRuleBuilderOptions<T, string?> HasTrimmedLength<T>(
        this IRuleBuilder<T, string?> rule, int min, int max) =>
        rule.Must(value => value is not null && value.Trim().Length >= min && value.Trim().Length <= max)
            .WithMessage(min <= 1
                ? $"'{{PropertyName}}' must not be empty or longer than {max} characters."
                : $"'{{PropertyName}}' must be between {min} and {max} characters.");

    // For optional fields: null and blank are allowed, and the limit counts the value as it will be stored.
    public static IRuleBuilderOptions<T, string?> HasTrimmedMaxLength<T>(this IRuleBuilder<T, string?> rule, int max) =>
        rule.Must(value => value is null || value.Trim().Length <= max)
            .WithMessage($"'{{PropertyName}}' must be {max} characters or fewer.");

    public static IRuleBuilderOptions<T, string?> IsEmail<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(value => value is not null && value.Trim().Length <= CustomerEmailMax
                && EmailPattern().IsMatch(value.Trim()))
            .WithMessage($"'{{PropertyName}}' must be a valid email address of at most {CustomerEmailMax} characters.");

    // The address ends up in a mailto: link, so anything beyond a plain local@domain (query strings, quoting,
    // comments, IP literals) is refused; EmailAddressAttribute accepts all of those.
    [GeneratedRegex(@"^[A-Za-z0-9._%+'-]+@(?:[A-Za-z0-9](?:[A-Za-z0-9-]*[A-Za-z0-9])?\.)+[A-Za-z]{2,}\z", RegexOptions.CultureInvariant)]
    private static partial Regex EmailPattern();

    public static IRuleBuilderOptions<T, string?> IsTeamMemberOrNull<T>(
        this IRuleBuilder<T, string?> rule, ITeamDirectory team) =>
        rule.Must(value => value is null || team.Members.Contains(value))
            .WithMessage("'{PropertyName}' must be null or a member of the support team.");
}
