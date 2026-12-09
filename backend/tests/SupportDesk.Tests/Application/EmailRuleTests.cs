using SupportDesk.Application.Tickets.Dtos;
using SupportDesk.Application.Tickets.Validators;
using SupportDesk.Domain.Enums;
using SupportDesk.Infrastructure.Team;

namespace SupportDesk.Tests.Application;

public sealed class EmailRuleTests
{
    private static readonly CreateTicketRequestValidator Validator = new(new MockTeamDirectory());

    [Theory]
    [InlineData("aisha.rahman@example.org")]
    [InlineData("taylor.4f9c2a@example.com")]
    [InlineData("first+tag@mail.example.co.uk")]
    [InlineData("o'brien@example.io")]
    [InlineData("under_score%x-y@sub-domain.example.com")]
    [InlineData("  padded@example.com  ")]
    public void Plain_addresses_are_accepted(string email) => Assert.True(IsValid(email));

    [Theory]
    [InlineData("a@b.com?subject=x&body=y")]
    [InlineData("a@b.com/path")]
    [InlineData("a@b.com#frag")]
    [InlineData("a@b")]
    [InlineData("a@b.c")]
    [InlineData("a@b.123")]
    [InlineData("a@b..com")]
    [InlineData("a@.com")]
    [InlineData("a@-.com")]
    [InlineData("a@example-.com")]
    [InlineData("@example.com")]
    [InlineData("a b@example.com")]
    [InlineData("a@exa mple.com")]
    [InlineData("a@b@example.com")]
    [InlineData("\"quoted\"@example.com")]
    [InlineData("a@example.com\nbcc:x@example.com")]
    [InlineData("a@[127.0.0.1]")]
    public void Addresses_that_would_change_a_mailto_link_are_rejected(string email) => Assert.False(IsValid(email));

    [Fact]
    public void The_whole_address_is_limited_to_254_characters()
    {
        var domain = "@example.com";

        Assert.True(IsValid(new string('a', 254 - domain.Length) + domain));
        Assert.False(IsValid(new string('a', 255 - domain.Length) + domain));
    }

    private static bool IsValid(string email) =>
        Validator.Validate(new CreateTicketRequest("Export fails", "The export spins forever.", null, email, TicketPriority.Medium, null, null)).IsValid;
}
