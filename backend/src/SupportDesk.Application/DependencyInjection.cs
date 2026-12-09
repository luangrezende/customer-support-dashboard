using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SupportDesk.Application.Assist;
using SupportDesk.Application.Comments;
using SupportDesk.Application.Tickets;
using SupportDesk.Application.Tickets.Validators;

namespace SupportDesk.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<TicketQueryValidator>();
        services.AddScoped<ITicketService, TicketService>();
        services.AddScoped<ICommentService, CommentService>();
        services.AddScoped<IAssistService, AssistService>();

        return services;
    }
}
