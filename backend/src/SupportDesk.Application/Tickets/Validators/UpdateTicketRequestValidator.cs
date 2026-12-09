using FluentValidation;
using SupportDesk.Application.Team;
using SupportDesk.Application.Tickets.Dtos;

namespace SupportDesk.Application.Tickets.Validators;

// Rules here only look at the request; the "name or email must remain" rule needs the stored ticket and is
// checked by TicketPatcher.CheckCustomerContact.
// Errors are reported under the request field name, not under the wrapped value ("title", not "title.value").
public sealed class UpdateTicketRequestValidator : AbstractValidator<UpdateTicketRequest>
{
    public UpdateTicketRequestValidator(ITeamDirectory team)
    {
        RuleFor(x => x.Version).Cascade(CascadeMode.Stop).NotNull().GreaterThan(0);

        When(x => x.Title.IsSet, () => RuleFor(x => x.Title.Value)
            .HasTrimmedLength(TicketValidationRules.TitleMin, TicketValidationRules.TitleMax)
            .OverridePropertyName(nameof(UpdateTicketRequest.Title)));

        When(x => x.Description.IsSet, () => RuleFor(x => x.Description.Value)
            .HasTrimmedLength(1, TicketValidationRules.DescriptionMax)
            .OverridePropertyName(nameof(UpdateTicketRequest.Description)));

        // Null clears the field; an empty or blank string is an error, not a way to clear.
        When(x => x.CustomerName is { IsSet: true, Value: not null }, () => RuleFor(x => x.CustomerName.Value)
            .HasTrimmedLength(1, TicketValidationRules.CustomerNameMax)
            .OverridePropertyName(nameof(UpdateTicketRequest.CustomerName)));

        When(x => x.CustomerEmail is { IsSet: true, Value: not null }, () => RuleFor(x => x.CustomerEmail.Value)
            .IsEmail()
            .OverridePropertyName(nameof(UpdateTicketRequest.CustomerEmail)));

        When(x => x.Status.IsSet, () => RuleFor(x => x.Status.Value)
            .NotNull()
            .IsInEnum()
            .OverridePropertyName(nameof(UpdateTicketRequest.Status)));

        When(x => x.Priority.IsSet, () => RuleFor(x => x.Priority.Value)
            .NotNull()
            .IsInEnum()
            .OverridePropertyName(nameof(UpdateTicketRequest.Priority)));

        When(x => x.Category.IsSet, () => RuleFor(x => x.Category.Value)
            .NotNull()
            .IsInEnum()
            .OverridePropertyName(nameof(UpdateTicketRequest.Category)));

        When(x => x.Assignee.IsSet, () => RuleFor(x => x.Assignee.Value)
            .IsTeamMemberOrNull(team)
            .OverridePropertyName(nameof(UpdateTicketRequest.Assignee)));
    }
}
