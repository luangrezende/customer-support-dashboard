using System.ComponentModel.DataAnnotations;
using FluentValidation;
using SupportDesk.Application.Team;

namespace SupportDesk.Application.Tickets.Validators;

internal static class TicketValidationRules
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

    public static IRuleBuilderOptions<T, string?> IsEmail<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(value => value is not null && value.Trim().Length <= CustomerEmailMax
                && new EmailAddressAttribute().IsValid(value.Trim()))
            .WithMessage($"'{{PropertyName}}' must be a valid email address of at most {CustomerEmailMax} characters.");

    public static IRuleBuilderOptions<T, string?> IsTeamMemberOrNull<T>(
        this IRuleBuilder<T, string?> rule, ITeamDirectory team) =>
        rule.Must(value => value is null || team.Members.Contains(value))
            .WithMessage("'{PropertyName}' must be null or a member of the support team.");
}
