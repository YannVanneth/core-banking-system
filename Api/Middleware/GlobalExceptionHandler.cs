using System.Diagnostics;
using CoreBankingSystem.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CoreBankingSystem.Api.Middleware;

public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation("Request was cancelled by the client: {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);

            httpContext.Response.StatusCode = 499;
            return true;
        }

        var (statusCode, title, detail, extensions) = MapException(exception);

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception while processing {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            logger.LogWarning("Request failed with {StatusCode} ({Title}) on {Method} {Path}: {Message}",
                statusCode, title, httpContext.Request.Method, httpContext.Request.Path, exception.Message);
        }

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        problemDetails.Extensions["traceId"] = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        if (extensions is not null)
        {
            foreach (var (key, value) in extensions)
            {
                problemDetails.Extensions[key] = value;
            }
        }

        httpContext.Response.StatusCode = statusCode;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problemDetails
        });
    }

    private (int StatusCode, string Title, string Detail, Dictionary<string, object?>? Extensions) MapException(
        Exception exception)
    {
        return exception switch
        {
            UnauthorizedException ex => (
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                ex.Message,
                null),

            ForbiddenException ex => (
                StatusCodes.Status403Forbidden,
                "Forbidden",
                ex.Message,
                null),

            AccountLockedException ex => (
                StatusCodes.Status423Locked,
                "Account Locked",
                ex.Message,
                new Dictionary<string, object?>
                {
                    ["lockedUntil"] = ex.LockedUntil
                }),

            InsufficientFundsException ex => (
                StatusCodes.Status422UnprocessableEntity,
                "Insufficient Funds",
                ex.Message,
                new Dictionary<string, object?>
                {
                    ["accountId"] = ex.AccountId,
                    ["requestedAmount"] = ex.RequestedAmount,
                    ["availableBalance"] = ex.AvailableBalance,
                    ["currency"] = ex.Currency.ToString()
                }),

            InvalidAccountStateException ex => (
                StatusCodes.Status409Conflict,
                "Invalid Account State",
                ex.Message,
                new Dictionary<string, object?>
                {
                    ["accountId"] = ex.AccountId,
                    ["currentStatus"] = ex.CurrentStatus.ToString()
                }),

            DomainException ex => (
                StatusCodes.Status400BadRequest,
                "Domain Validation Error",
                ex.Message,
                null),

            KeyNotFoundException ex => (
                StatusCodes.Status404NotFound,
                "Resource Not Found",
                ex.Message,
                null),

            DbUpdateConcurrencyException => (
                StatusCodes.Status409Conflict,
                "Concurrency Conflict",
                "The resource was modified by another request. Please retry.",
                null),

            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } => (
                StatusCodes.Status409Conflict,
                "Duplicate Resource",
                "A resource with the same unique value already exists.",
                null),

            NotImplementedException => (
                StatusCodes.Status501NotImplemented,
                "Not Implemented",
                "This endpoint is not yet implemented.",
                null),

            _ => (
                StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                environment.IsDevelopment() ? exception.Message : "An unexpected error occurred.",
                null)
        };
    }
}
