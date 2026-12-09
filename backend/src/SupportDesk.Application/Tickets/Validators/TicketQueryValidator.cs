using FluentValidation;
using SupportDesk.Application.Tickets.Dtos;

namespace SupportDesk.Application.Tickets.Validators;

public sealed class TicketQueryValidator : AbstractValidator<TicketQuery>
{
    public const int MaxPageSize = 100;

    // Keeps (page - 1) * pageSize far from int overflow.
    public const int MaxPage = 10_000;

    public TicketQueryValidator()
    {
        RuleFor(x => x.Page).InclusiveBetween(1, MaxPage);
        RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize);
        RuleFor(x => x.Q).MaximumLength(200);
        RuleFor(x => x.Assignee).MaximumLength(TicketValidationRules.CustomerNameMax);
        RuleFor(x => x.Sort).IsInEnum();
        RuleFor(x => x.Dir).IsInEnum();
        RuleForEach(x => x.Status).IsInEnum();
        RuleForEach(x => x.Priority).IsInEnum();
        RuleForEach(x => x.Category).IsInEnum();
        RuleForEach(x => x.Sla).IsInEnum();

        RuleFor(x => x.CreatedTo)
            .GreaterThanOrEqualTo(x => x.CreatedFrom!.Value)
            .When(x => x.CreatedFrom is not null && x.CreatedTo is not null)
            .WithMessage("'Created To' must not be before 'Created From'.");
        RuleFor(x => x.ResolvedTo)
            .GreaterThanOrEqualTo(x => x.ResolvedFrom!.Value)
            .When(x => x.ResolvedFrom is not null && x.ResolvedTo is not null)
            .WithMessage("'Resolved To' must not be before 'Resolved From'.");
    }
}
