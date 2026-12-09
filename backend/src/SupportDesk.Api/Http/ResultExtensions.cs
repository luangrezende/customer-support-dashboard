using Microsoft.AspNetCore.Mvc;
using SupportDesk.Application.Common;

namespace SupportDesk.Api.Http;

internal static class ResultExtensions
{
    public static IActionResult ToActionResult<T>(
        this ControllerBase controller, Result<T> result, Func<T, IActionResult>? onSuccess = null) =>
        result.IsSuccess
            ? onSuccess?.Invoke(result.Value) ?? controller.Ok(result.Value)
            : ApiProblems.ToResult(controller.HttpContext, result.Error);

    public static IActionResult ToNoContent(this ControllerBase controller, Result result) =>
        result.IsSuccess ? controller.NoContent() : ApiProblems.ToResult(controller.HttpContext, result.Error);
}
