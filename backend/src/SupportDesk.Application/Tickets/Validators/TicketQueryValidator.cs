using FluentValidation;
using SupportDesk.Application.Tickets.Dtos;

namespace SupportDesk.Application.Tickets.Validators;

public sealed class TicketQueryValidator : AbstractValidator<TicketQuery>
{
    public const int MaxPageSize = 100;

    public TicketQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize);
        RuleFor(x => x.Q).MaximumLength(200);
        RuleFor(x => x.Assignee).MaximumLength(TicketValidationRules.CustomerNameMax);
        RuleFor(x => x.Sort).IsInEnum();
        RuleFor(x => x.Dir).IsInEnum();
        RuleForEach(x => x.Status).IsInEnum();
        RuleForEach(x => x.Priority).IsInEnum();
        RuleForEach(x => x.Category).IsInEnum();
        RuleForEach(x => x.Sla).IsInEnum();
    }
}
