using FluentValidation;
using SupportDesk.Application.Common;
using SupportDesk.Application.Team;
using SupportDesk.Application.Tickets.Dtos;

namespace SupportDesk.Application.Tickets.Validators;

public sealed class CreateTicketRequestValidator : AbstractValidator<CreateTicketRequest>
{
    public CreateTicketRequestValidator(ITeamDirectory team)
    {
        RuleFor(x => x.Title).HasTrimmedLength(TicketValidationRules.TitleMin, TicketValidationRules.TitleMax);
        RuleFor(x => x.Description).HasTrimmedLength(1, TicketValidationRules.DescriptionMax);

        RuleFor(x => x.CustomerName)
            .MaximumLength(TicketValidationRules.CustomerNameMax)
            .When(x => x.CustomerName is not null);
        RuleFor(x => x.CustomerEmail)
            .MaximumLength(TicketValidationRules.CustomerEmailMax)
            .EmailAddress()
            .When(x => !string.IsNullOrWhiteSpace(x.CustomerEmail));
        RuleFor(x => x)
            .Must(x => x.CustomerName.TrimToNull() is not null || x.CustomerEmail.TrimToNull() is not null)
            .OverridePropertyName(nameof(CreateTicketRequest.CustomerName))
            .WithMessage("Provide a customer name or a customer email.");

        RuleFor(x => x.Priority).NotNull().IsInEnum();
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x.Assignee).IsTeamMemberOrEmpty(team);
    }
}
