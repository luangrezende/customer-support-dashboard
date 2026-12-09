using FluentValidation;
using SupportDesk.Application.Team;
using SupportDesk.Application.Tickets.Dtos;

namespace SupportDesk.Application.Tickets.Validators;

public sealed class BulkUpdateRequestValidator : AbstractValidator<BulkUpdateRequest>
{
    private const int MaxItems = 100;

    public BulkUpdateRequestValidator(ITeamDirectory team)
    {
        RuleFor(x => x.Items)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .Must(items => items.Count is >= 1 and <= MaxItems)
            .WithMessage($"'{{PropertyName}}' must contain between 1 and {MaxItems} tickets.")
            .Must(items => items.Select(item => item.Id).Distinct().Count() == items.Count)
            .WithMessage("'{PropertyName}' must not repeat a ticket.");
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.Id).GreaterThan(0);
            item.RuleFor(i => i.Version).Cascade(CascadeMode.Stop).NotNull().GreaterThan(0);
        });

        When(x => x.Status.IsSet, () => RuleFor(x => x.Status.Value)
            .NotNull()
            .IsInEnum()
            .OverridePropertyName(nameof(BulkUpdateRequest.Status)));

        When(x => x.Priority.IsSet, () => RuleFor(x => x.Priority.Value)
            .NotNull()
            .IsInEnum()
            .OverridePropertyName(nameof(BulkUpdateRequest.Priority)));

        When(x => x.Assignee.IsSet, () => RuleFor(x => x.Assignee.Value)
            .IsTeamMemberOrNull(team)
            .OverridePropertyName(nameof(BulkUpdateRequest.Assignee)));

        RuleFor(x => x)
            .Must(x => x.Status.IsSet || x.Priority.IsSet || x.Assignee.IsSet)
            .OverridePropertyName(nameof(BulkUpdateRequest.Status))
            .WithMessage("Provide at least one of status, priority or assignee.");
    }
}
