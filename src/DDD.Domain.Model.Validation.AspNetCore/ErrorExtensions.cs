using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Utils.Functional;
using Utils.Rules;
using Utils.Validation;

namespace DDD.Domain.Validation.AspNetCore;

/// <summary>
/// Extension methods that translate domain validation errors into ASP.NET Core
/// <see cref="ProblemDetails"/> so they can be returned from HTTP endpoints.
/// </summary>
public static class ErrorExtensions
{
    /// <summary>
    /// Converts a domain error into an RFC 7807 <see cref="ProblemDetails"/>
    /// payload. Aggregate errors are flattened, including nested aggregates, and
    /// expanded into problems keyed by the field each <see cref="IFieldError"/> names; a
    /// lone <c>NotFoundError</c> yields a 404 response, errors that are all
    /// <see cref="RuleError"/>s yield 409 Conflict, because the request was valid but the
    /// current state refused the operation, and any other errors map to 400 Bad Request.
    /// Every error involved, whether given directly or aggregated, contributes its
    /// <see cref="Error.Metadata"/> as extension members; keys claimed by more than
    /// one aggregated error end up holding an array of the values.
    /// A <c>traceId</c> is attached when available.
    /// </summary>
    /// <typeparam name="TError">The concrete error type.</typeparam>
    /// <param name="error">The error to convert.</param>
    /// <param name="httpContext">
    /// The current HTTP context, used to populate the request path and trace
    /// identifier. Optional.
    /// </param>
    /// <returns>The problem details describing the error.</returns>
    public static ProblemDetails ToProblemDetails<TError>(
        this TError error,
        HttpContext? httpContext = null
    )
        where TError : IError => ErrorExtensions.CreateProblemDetails((dynamic)error, httpContext);

    private static ProblemDetails CreateProblemDetails(IError error, HttpContext? httpContext)
    {
        ProblemDetails problemDetails = new()
        {
            Instance = httpContext?.Request.Path,
            Detail = error.Message,
            Status =
                error is RuleError ? (int)HttpStatusCode.Conflict : (int)HttpStatusCode.BadRequest,
        };

        ErrorExtensions.AddMetadata(problemDetails, [error]);
        problemDetails.Extensions["traceId"] = Activity.Current?.Id ?? httpContext?.TraceIdentifier;

        return problemDetails;
    }

    private static ProblemDetails CreateProblemDetails<TError>(
        IAggregateError<TError> errors,
        HttpContext? httpContext
    )
        where TError : IError
    {
        IReadOnlyCollection<IError> flattenedErrors =
        [
            .. ErrorExtensions.Flatten(errors.Errors.Cast<IError>()),
        ];

        if (flattenedErrors.OfType<NotFoundError>().Count() == 1 && flattenedErrors.Count == 1)
        {
            return ErrorExtensions.CreateNotFoundProblemDetails(
                errors.Message,
                flattenedErrors,
                httpContext
            );
        }

        return ErrorExtensions.CreateFieldProblemDetails(
            errors.Message,
            flattenedErrors,
            flattenedErrors.All(error => error is RuleError)
                ? HttpStatusCode.Conflict
                : HttpStatusCode.BadRequest,
            httpContext
        );
    }

    /// <summary>
    /// Expands the errors into a flat sequence of leaf errors, descending into every
    /// nested aggregate. Problem details are flat by definition, so an error buried in
    /// a nested aggregate has to be lifted to the top level to be represented at all.
    /// </summary>
    private static IEnumerable<IError> Flatten(IEnumerable<IError> errors) =>
        errors.SelectMany(error =>
            error is IAggregateError<IError> nestedErrors
                ? ErrorExtensions.Flatten(nestedErrors.Errors)
                : [error]
        );

    private static IEnumerable<KeyValuePair<string, string[]>> ConvertErrorsToKeyValuePairs(
        IEnumerable<IError> errors
    ) =>
        errors
            .Select(error =>
                error is IFieldError fieldError
                    ? (new { FieldName = fieldError.FieldName ?? "", fieldError.Message })
                    : (new { FieldName = "", error.Message })
            )
            .GroupBy(
                error => error.FieldName,
                error => error.Message,
                (fieldName, messages) =>
                    new KeyValuePair<string, string[]>(fieldName, messages.ToArray())
            );

    private static ProblemDetails CreateNotFoundProblemDetails(
        string message,
        IEnumerable<IError> errors,
        HttpContext? httpContext
    )
    {
        ProblemDetails problemDetails = new()
        {
            Detail = message,
            Status = (int)HttpStatusCode.NotFound,
            Instance = httpContext?.Request.Path,
        };

        ErrorExtensions.AddMetadata(problemDetails, errors);

        problemDetails.Extensions["traceId"] = Activity.Current?.Id ?? httpContext?.TraceIdentifier;

        return problemDetails;
    }

    /// <summary>
    /// Copies the <see cref="Error.Metadata"/> of the given errors into the problem
    /// details as extension members. When more than one error contributes the same key,
    /// the values are collected into an array, in the order the errors appear.
    /// </summary>
    private static void AddMetadata(ProblemDetails problemDetails, IEnumerable<IError> errors)
    {
        IEnumerable<IGrouping<string, object?>> groupedMetadata = errors
            .OfType<Error>()
            .SelectMany(error => error.Metadata)
            .GroupBy(entry => entry.Key, entry => entry.Value);

        foreach (IGrouping<string, object?> entry in groupedMetadata)
        {
            object?[] values = [.. entry];

            problemDetails.Extensions[entry.Key] = values.Length == 1 ? values[0] : values;
        }
    }

    private static ValidationProblemDetails CreateFieldProblemDetails(
        string message,
        IEnumerable<IError> errors,
        HttpStatusCode status,
        HttpContext? httpContext
    )
    {
        ValidationProblemDetails validationProblemDetails = new(
            new Dictionary<string, string[]>(ErrorExtensions.ConvertErrorsToKeyValuePairs(errors))
        )
        {
            Detail = message,
            Status = (int)status,
            Instance = httpContext?.Request.Path,
        };

        ErrorExtensions.AddMetadata(validationProblemDetails, errors);

        validationProblemDetails.Extensions["traceId"] =
            Activity.Current?.Id ?? httpContext?.TraceIdentifier;

        return validationProblemDetails;
    }
}
