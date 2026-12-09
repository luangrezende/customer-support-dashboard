using FluentValidation;
using SupportDesk.Application.Tickets.Validators;

namespace SupportDesk.Application.Comments;

public sealed class AddCommentRequestValidator : AbstractValidator<AddCommentRequest>
{
    public AddCommentRequestValidator()
    {
        RuleFor(x => x.Author).HasTrimmedLength(1, 80);
        RuleFor(x => x.Body).HasTrimmedLength(1, 2000);
    }
}
