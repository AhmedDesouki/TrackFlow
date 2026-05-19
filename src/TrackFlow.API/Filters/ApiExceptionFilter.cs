using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using TrackFlow.Application.Clients.Exceptions;
using TrackFlow.Application.Projects.Exceptions;
using AssigneeNotInTeamException = TrackFlow.Application.Projects.Exceptions.AssigneeNotInTeamException;

namespace TrackFlow.API.Filters;

public sealed class ApiExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.Exception is DuplicateClientNameException or DuplicateProjectNameException or DuplicateTaskNameException)
        {
            var pd = new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["name"] = ["Already exists"] })
            {
                Type = "https://trackflow/errors/duplicate-name",
                Title = "Already exists",
                Status = StatusCodes.Status409Conflict,
            };
            context.Result = new ObjectResult(pd) { StatusCode = StatusCodes.Status409Conflict };
            context.ExceptionHandled = true;
        }
        else if (context.Exception is AssigneeNotInTeamException aex)
        {
            var pd = new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["assignee"] = [aex.Message] })
            {
                Status = StatusCodes.Status400BadRequest,
            };
            context.Result = new BadRequestObjectResult(pd);
            context.ExceptionHandled = true;
        }
        else if (context.Exception is ValidationException vex)
        {
            var errors = vex.Errors
                .GroupBy(e => e.PropertyName, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    g => ToCamelCase(g.Key),
                    g => g.Select(e => e.ErrorMessage).ToArray(),
                    StringComparer.OrdinalIgnoreCase);
            var pd = new ValidationProblemDetails(errors) { Status = StatusCodes.Status400BadRequest };
            context.Result = new BadRequestObjectResult(pd);
            context.ExceptionHandled = true;
        }
    }

    private static string ToCamelCase(string name)
    {
        if (string.IsNullOrEmpty(name)) return name;
        return char.ToLower(name[0], System.Globalization.CultureInfo.InvariantCulture) + name[1..];
    }
}
