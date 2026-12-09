using FluentValidation;
using SupportDesk.Application.Team;
using SupportDesk.Application.Tickets.Dtos;

namespace SupportDesk.Application.Tickets.Validators;

public sealed class BulkUpdateRequestValidator : AbstractValidator<BulkUpdateRequest>
{
    private const int MaxIds = 100;

    public BulkUpdateRequestValidator(ITeamDirectory team)
    {
        RuleFor(x => x.Ids)
            .NotNull()
            .Must(ids => ids.Count is >= 1 and <= MaxIds)
            .WithMessage($"'{{PropertyName}}' must contain between 1 and {MaxIds} ticket ids.");
        RuleForEach(x => x.Ids).GreaterThan(0);

        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x.Assignee).IsTeamMemberOrEmpty(team);

        RuleFor(x => x)
            .Must(x => x.Status is not null || x.Priority is not null || x.Assignee is not null)
            .OverridePropertyName(nameof(BulkUpdateRequest.Status))
            .WithMessage("Provide at least one of status, priority or assignee.");
    }
}
