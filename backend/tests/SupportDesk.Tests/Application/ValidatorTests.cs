using SupportDesk.Application.Comments;
using SupportDesk.Application.Common;
using SupportDesk.Application.Tickets.Dtos;
using SupportDesk.Application.Tickets.Validators;
using SupportDesk.Domain.Enums;
using SupportDesk.Infrastructure.Team;

namespace SupportDesk.Tests.Application;

public sealed class ValidatorTests
{
    private static readonly MockTeamDirectory Team = new();

    private static CreateTicketRequest ValidCreate() =>
        new("Cannot export report", "The export never finishes.", "Priya Nair", null, TicketPriority.Medium, null, null);

    [Fact]
    public void A_complete_create_request_is_valid() =>
        Assert.True(new CreateTicketRequestValidator(Team).Validate(ValidCreate()).IsValid);

    [Theory]
    [InlineData("ab")]
    [InlineData("   ")]
    public void Create_rejects_short_titles(string title) =>
        Assert.False(new CreateTicketRequestValidator(Team).Validate(ValidCreate() with { Title = title }).IsValid);

    [Fact]
    public void Create_needs_a_customer_name_or_email()
    {
        var request = ValidCreate() with { CustomerName = null, CustomerEmail = " " };

        Assert.False(new CreateTicketRequestValidator(Team).Validate(request).IsValid);
        Assert.True(new CreateTicketRequestValidator(Team).Validate(request with { CustomerEmail = "priya@example.com" }).IsValid);
    }

    [Fact]
    public void Create_reports_the_missing_contact_under_customerName()
    {
        var request = ValidCreate() with { CustomerName = "  ", CustomerEmail = null };

        var errors = new CreateTicketRequestValidator(Team).Validate(request).Errors;

        Assert.Contains(errors, e => e.PropertyName == "CustomerName" && e.ErrorMessage.Contains("name or", StringComparison.Ordinal));
    }

    [Fact]
    public void Create_limits_the_customer_name_as_it_will_be_stored()
    {
        var validator = new CreateTicketRequestValidator(Team);
        var longest = new string('x', 100);

        Assert.True(validator.Validate(ValidCreate() with { CustomerName = longest + "  " }).IsValid);
        Assert.False(validator.Validate(ValidCreate() with { CustomerName = longest + "x" }).IsValid);
    }

    [Fact]
    public void Create_accepts_an_email_without_a_name_and_checks_its_format_when_present()
    {
        var validator = new CreateTicketRequestValidator(Team);

        Assert.True(validator.Validate(ValidCreate() with { CustomerName = null, CustomerEmail = "priya@example.com" }).IsValid);
        Assert.False(validator.Validate(ValidCreate() with { CustomerName = "Priya Nair", CustomerEmail = "priya@" }).IsValid);
        Assert.False(validator.Validate(ValidCreate() with { CustomerName = null, CustomerEmail = "not-an-email" }).IsValid);
    }

    [Fact]
    public void Create_rejects_invalid_emails_and_unknown_assignees_and_missing_priority()
    {
        var validator = new CreateTicketRequestValidator(Team);

        Assert.False(validator.Validate(ValidCreate() with { CustomerEmail = "not-an-email" }).IsValid);
        Assert.False(validator.Validate(ValidCreate() with { Assignee = "Nobody Here" }).IsValid);
        Assert.False(validator.Validate(ValidCreate() with { Priority = null }).IsValid);
    }

    [Fact]
    public void Update_requires_a_version()
    {
        var request = new UpdateTicketRequest(null, default, default, default, default, default, default, default, default);

        Assert.Contains(new UpdateTicketRequestValidator(Team).Validate(request).Errors, e => e.PropertyName == "Version");
    }

    [Fact]
    public void Update_reports_errors_under_the_request_field_name()
    {
        var request = new UpdateTicketRequest(
            1, new(true, null), default, new(true, ""), new(true, "nope"), default, default, default, new(true, ""));

        var names = new UpdateTicketRequestValidator(Team).Validate(request).Errors.Select(e => e.PropertyName).Distinct().Order();

        Assert.Equal(["Assignee", "CustomerEmail", "CustomerName", "Title"], names);
    }

    [Fact]
    public void Update_accepts_null_for_assignee_name_and_email_but_not_for_other_fields()
    {
        var validator = new UpdateTicketRequestValidator(Team);

        Assert.True(validator.Validate(new UpdateTicketRequest(1, default, default, default, default, default, default, default, new(true, null))).IsValid);
        Assert.True(validator.Validate(new UpdateTicketRequest(1, default, default, new(true, null), default, default, default, default, default)).IsValid);
        Assert.True(validator.Validate(new UpdateTicketRequest(1, default, default, default, new(true, null), default, default, default, default)).IsValid);
        Assert.False(validator.Validate(new UpdateTicketRequest(1, new(true, null), default, default, default, default, default, default, default)).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Update_rejects_blank_customer_name_and_email(string blank)
    {
        var request = new UpdateTicketRequest(1, default, default, new(true, blank), new(true, blank), default, default, default, default);

        var names = new UpdateTicketRequestValidator(Team).Validate(request).Errors.Select(e => e.PropertyName).Distinct().Order();

        Assert.Equal(["CustomerEmail", "CustomerName"], names);
    }

    [Fact]
    public void Bulk_limits_the_number_of_items_and_rejects_duplicates_and_empty_changes()
    {
        var validator = new BulkUpdateRequestValidator(Team);
        Optional<TicketStatus?> status = new(true, TicketStatus.Closed);

        var tooMany = Enumerable.Range(1, 101).Select(id => new BulkItem(id, 1)).ToList();
        Assert.False(validator.Validate(new BulkUpdateRequest(tooMany, status, default, default)).IsValid);
        Assert.False(validator.Validate(new BulkUpdateRequest([], status, default, default)).IsValid);
        Assert.False(validator.Validate(new BulkUpdateRequest([new(1, 1), new(1, 1)], status, default, default)).IsValid);
        Assert.False(validator.Validate(new BulkUpdateRequest([new(1, 1)], default, default, default)).IsValid);
        Assert.False(validator.Validate(new BulkUpdateRequest([new(1, null)], status, default, default)).IsValid);
        Assert.True(validator.Validate(new BulkUpdateRequest([new(1, 1)], status, default, default)).IsValid);
    }

    [Theory]
    [InlineData(0, 25, false)]
    [InlineData(1, 0, false)]
    [InlineData(1, 101, false)]
    [InlineData(1, 100, true)]
    [InlineData(10_000, 100, true)]
    [InlineData(10_001, 25, false)]
    [InlineData(int.MaxValue, 100, false)]
    public void List_paging_is_bounded(int page, int pageSize, bool valid) =>
        Assert.Equal(valid, new TicketQueryValidator().Validate(new TicketQuery(Page: page, PageSize: pageSize)).IsValid);

    [Fact]
    public void List_rejects_a_reversed_date_range() =>
        Assert.False(new TicketQueryValidator().Validate(
            new TicketQuery(CreatedFrom: new(2026, 12, 8), CreatedTo: new(2026, 12, 1))).IsValid);

    [Theory]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("Looks good", true)]
    public void Comments_need_a_body(string body, bool valid) =>
        Assert.Equal(valid, new AddCommentRequestValidator().Validate(new AddCommentRequest(body)).IsValid);
}
