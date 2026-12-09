using FluentValidation;
using SupportDesk.Application.Tickets.Validators;

namespace SupportDesk.Application.Assist;

public sealed class TriageRequestValidator : AbstractValidator<TriageRequest>
{
    public TriageRequestValidator()
    {
        RuleFor(x => x.Title).MaximumLength(TicketValidationRules.TitleMax);
        RuleFor(x => x.Description).MaximumLength(TicketValidationRules.DescriptionMax);
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.Title) || !string.IsNullOrWhiteSpace(x.Description))
            .OverridePropertyName(nameof(TriageRequest.Description))
            .WithMessage("Provide a title or a description to analyse.");
    }
}
