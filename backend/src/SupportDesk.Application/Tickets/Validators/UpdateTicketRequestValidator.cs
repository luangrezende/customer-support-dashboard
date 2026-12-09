using FluentValidation;
using SupportDesk.Application.Team;
using SupportDesk.Application.Tickets.Dtos;

namespace SupportDesk.Application.Tickets.Validators;

public sealed class UpdateTicketRequestValidator : AbstractValidator<UpdateTicketRequest>
{
    public UpdateTicketRequestValidator(ITeamDirectory team)
    {
        RuleFor(x => x.Version).Cascade(CascadeMode.Stop).NotNull().GreaterThan(0);

        RuleFor(x => x.Title)
            .HasTrimmedLength(TicketValidationRules.TitleMin, TicketValidationRules.TitleMax)
            .When(x => x.Title is not null);
        RuleFor(x => x.Description)
            .HasTrimmedLength(1, TicketValidationRules.DescriptionMax)
            .When(x => x.Description is not null);

        RuleFor(x => x.CustomerName)
            .MaximumLength(TicketValidationRules.CustomerNameMax)
            .When(x => x.CustomerName is not null);
        RuleFor(x => x.CustomerEmail)
            .MaximumLength(TicketValidationRules.CustomerEmailMax)
            .EmailAddress()
            .When(x => !string.IsNullOrWhiteSpace(x.CustomerEmail));

        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x.Assignee).IsTeamMemberOrEmpty(team);
    }
}
