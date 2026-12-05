using System.Diagnostics;
using System.Net;
using DDD.Domain.Validation.AspNetCore;
using DDD.Tests.Unit.Domain.Validation.AspNetCore.TestDoubles;
using DDD.Tests.Unit.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Utils.Functional;
using Utils.Rules;
using Utils.Validation;
using ErrorCase = (
    string? Path,
    Utils.Functional.IError Error,
    Microsoft.AspNetCore.Mvc.ProblemDetails ExpectedProblemDetails
);
using ErrorWithReasonsCase = (
    string? Path,
    object Error,
    Microsoft.AspNetCore.Mvc.ProblemDetails ExpectedProblemDetails
);

namespace DDD.Tests.Unit.Domain.Validation.AspNetCore;

public class ErrorExtensionsTest
{
    public static IEnumerable<
        Func<TestDataRow<ErrorWithReasonsCase>>
    > CreateErrorWithReasonsTestData()
    {
        ValidationError messageOnlyValidationError = new("my error");
        ValidationError withFieldValidationError = new("fieldName", "my validation error");
        ValidationError withField2ValidationError = new("fieldName", "my validation error 2");
        ValidationError secondFieldValidationError = new("fieldName2", "my validation error 2");
        ValidationError secondField2ValidationError = new("fieldName2", "my validation error 3");
        RuleError withFieldRuleError = new("status", "my rule error");
        RuleError secondFieldRuleError = new("owner", "my rule error 2");
        Error argumentError = new("my argument error");
        Error simpleError = new("simple error");
        NotFoundError notFoundError = new("not found error");
        NotFoundError secondNotFoundError = new("not found exception 2");
        ValidationError nestedValidationError = new(
            "nestedFieldName",
            "my nested validation error"
        );
        ValidationError deeplyNestedValidationError = new(
            "fieldName",
            "my deeply nested validation error"
        );
        ValidationError fieldWithMetadataValidationError = new(
            "fieldName",
            "my validation error with metadata",
            new Dictionary<string, object?>() { { "errorCode", "E-100" } }
        );
        Error nestedSimpleError = new("nested simple error");
        Error attemptsMetadataError = new(
            "my metadata error",
            new Dictionary<string, object?>() { { "attempts", 3 } }
        );
        Error codeAndRetryableMetadataError = new(
            "my metadata error 2",
            new Dictionary<string, object?>() { { "errorCode", "E-001" }, { "retryable", true } }
        );
        Error firstCodeMetadataError = new(
            "my metadata error 3",
            new Dictionary<string, object?>() { { "errorCode", "E-001" } }
        );
        Error secondCodeMetadataError = new(
            "my metadata error 4",
            new Dictionary<string, object?>() { { "errorCode", "E-002" }, { "attempts", 3 } }
        );
        Error thirdCodeMetadataError = new(
            "my metadata error 5",
            new Dictionary<string, object?>() { { "errorCode", "E-003" } }
        );
        Error traceIdMetadataError = new(
            "my metadata error 6",
            new Dictionary<string, object?>() { { "traceId", "spoofed" } }
        );
        Error nestedCodeMetadataError = new(
            "my nested metadata error",
            new Dictionary<string, object?>() { { "errorCode", "E-002" } }
        );

        yield return TestCase.Of<ErrorWithReasonsCase>(
            (
                "/test",
                new AggregateError<IError>(messageOnlyValidationError),
                new ValidationProblemDetails(
                    new Dictionary<string, string[]>()
                    {
                        { "", [messageOnlyValidationError.Message] },
                    }
                )
                {
                    Detail = messageOnlyValidationError.Message,
                    Instance = "/test",
                    Status = (int)HttpStatusCode.BadRequest,
                }
            ),
            "Single validation error"
        );
        yield return TestCase.Of<ErrorWithReasonsCase>(
            (
                "/test2",
                new AggregateError<IError>(withFieldValidationError),
                new ValidationProblemDetails(
                    new Dictionary<string, string[]>()
                    {
                        { withFieldValidationError.FieldName!, [withFieldValidationError.Message] },
                    }
                )
                {
                    Detail = withFieldValidationError.Message,
                    Instance = "/test2",
                    Status = (int)HttpStatusCode.BadRequest,
                }
            ),
            "Field name validation error"
        );
        yield return TestCase.Of<ErrorWithReasonsCase>(
            (
                "/test",
                new AggregateError<IError>(withFieldRuleError),
                new ValidationProblemDetails(
                    new Dictionary<string, string[]>()
                    {
                        { withFieldRuleError.FieldName!, [withFieldRuleError.Message] },
                    }
                )
                {
                    Detail = withFieldRuleError.Message,
                    Instance = "/test",
                    Status = (int)HttpStatusCode.Conflict,
                }
            ),
            "Single rule error"
        );
        yield return TestCase.Of<ErrorWithReasonsCase>(
            (
                "/test",
                new AggregateError<IError>(
                    "refused",
                    withFieldRuleError,
                    new AggregateError<IError>("nested", secondFieldRuleError)
                ),
                new ValidationProblemDetails(
                    new Dictionary<string, string[]>()
                    {
                        { withFieldRuleError.FieldName!, [withFieldRuleError.Message] },
                        { secondFieldRuleError.FieldName!, [secondFieldRuleError.Message] },
                    }
                )
                {
                    Detail = "refused",
                    Instance = "/test",
                    Status = (int)HttpStatusCode.Conflict,
                }
            ),
            "Only rule errors, some nested"
        );
        yield return TestCase.Of<ErrorWithReasonsCase>(
            (
                "/test",
                new AggregateError<IError>("mixed", withFieldRuleError, secondFieldValidationError),
                new ValidationProblemDetails(
                    new Dictionary<string, string[]>()
                    {
                        { withFieldRuleError.FieldName!, [withFieldRuleError.Message] },
                        {
                            secondFieldValidationError.FieldName!,
                            [secondFieldValidationError.Message]
                        },
                    }
                )
                {
                    Detail = "mixed",
                    Instance = "/test",
                    Status = (int)HttpStatusCode.BadRequest,
                }
            ),
            "Rule error mixed with validation error"
        );
        yield return TestCase.Of<ErrorWithReasonsCase>(
            (
                null,
                new AggregateError<IError>(simpleError, argumentError),
                new ValidationProblemDetails(
                    new Dictionary<string, string[]>()
                    {
                        { "", [simpleError.Message, argumentError.Message] },
                    }
                )
                {
                    Detail = $"""
                    Multiple errors found:
                      - {simpleError.Message}
                      - {argumentError.Message}
                    """,
                    Instance = null,
                    Status = (int)HttpStatusCode.BadRequest,
                }
            ),
            "Two errors"
        );
        yield return TestCase.Of<ErrorWithReasonsCase>(
            (
                "/test2",
                new AggregateError<IError>(
                    withFieldValidationError,
                    simpleError,
                    argumentError,
                    messageOnlyValidationError,
                    notFoundError
                ),
                new ValidationProblemDetails(
                    new Dictionary<string, string[]>()
                    {
                        {
                            "",
                            [
                                simpleError.Message,
                                argumentError.Message,
                                messageOnlyValidationError.Message,
                                notFoundError.Message,
                            ]
                        },
                        { withFieldValidationError.FieldName, [withFieldValidationError.Message] },
                    }
                )
                {
                    Detail = $"""
                    Multiple errors found:
                      - {withFieldValidationError.Message}
                      - {simpleError.Message}
                      - {argumentError.Message}
                      - {messageOnlyValidationError.Message}
                      - {notFoundError.Message}
                    """,
                    Instance = "/test2",
                    Status = (int)HttpStatusCode.BadRequest,
                }
            ),
            "Multiple errors with field name"
        );
        yield return TestCase.Of<ErrorWithReasonsCase>(
            (
                "/test",
                new AggregateError<IError>(
                    withFieldValidationError,
                    withField2ValidationError,
                    simpleError,
                    argumentError
                ),
                new ValidationProblemDetails(
                    new Dictionary<string, string[]>()
                    {
                        { "", [simpleError.Message, argumentError.Message] },
                        {
                            withFieldValidationError.FieldName,
                            [withFieldValidationError.Message, withField2ValidationError.Message]
                        },
                    }
                )
                {
                    Detail = $"""
                    Multiple errors found:
                      - {withFieldValidationError.Message}
                      - {withField2ValidationError.Message}
                      - {simpleError.Message}
                      - {argumentError.Message}
                    """,
                    Instance = "/test",
                    Status = (int)HttpStatusCode.BadRequest,
                }
            ),
            "Same field name errors"
        );
        yield return TestCase.Of<ErrorWithReasonsCase>(
            (
                "/test",
                new AggregateError<IError>(
                    withFieldValidationError,
                    secondFieldValidationError,
                    withField2ValidationError,
                    simpleError,
                    argumentError
                ),
                new ValidationProblemDetails(
                    new Dictionary<string, string[]>()
                    {
                        { "", [simpleError.Message, argumentError.Message] },
                        {
                            withFieldValidationError.FieldName,
                            [withFieldValidationError.Message, withField2ValidationError.Message]
                        },
                        {
                            secondFieldValidationError.FieldName,
                            [secondFieldValidationError.Message]
                        },
                    }
                )
                {
                    Detail = $"""
                    Multiple errors found:
                      - {withFieldValidationError.Message}
                      - {secondFieldValidationError.Message}
                      - {withField2ValidationError.Message}
                      - {simpleError.Message}
                      - {argumentError.Message}
                    """,
                    Instance = "/test",
                    Status = (int)HttpStatusCode.BadRequest,
                }
            ),
            "Multiple field name errors"
        );
        yield return TestCase.Of<ErrorWithReasonsCase>(
            (
                "/test",
                new AggregateError<IError>(
                    withFieldValidationError,
                    secondFieldValidationError,
                    withField2ValidationError,
                    secondField2ValidationError,
                    simpleError,
                    argumentError
                ),
                new ValidationProblemDetails(
                    new Dictionary<string, string[]>()
                    {
                        { "", [simpleError.Message, argumentError.Message] },
                        {
                            withFieldValidationError.FieldName,
                            [withFieldValidationError.Message, withField2ValidationError.Message]
                        },
                        {
                            secondFieldValidationError.FieldName,
                            [
                                secondFieldValidationError.Message,
                                secondField2ValidationError.Message,
                            ]
                        },
                    }
                )
                {
                    Detail = $"""
                    Multiple errors found:
                      - {withFieldValidationError.Message}
                      - {secondFieldValidationError.Message}
                      - {withField2ValidationError.Message}
                      - {secondField2ValidationError.Message}
                      - {simpleError.Message}
                      - {argumentError.Message}
                    """,
                    Instance = "/test",
                    Status = (int)HttpStatusCode.BadRequest,
                }
            ),
            "Multiple field name errors with multiple messages"
        );
        yield return TestCase.Of<ErrorWithReasonsCase>(
            (
                "/test",
                new AggregateError<IError>("not found", notFoundError),
                new ProblemDetails()
                {
                    Detail = "not found",
                    Instance = "/test",
                    Status = (int)HttpStatusCode.NotFound,
                }
            ),
            "Single not found error"
        );
        yield return TestCase.Of<ErrorWithReasonsCase>(
            (
                "/test",
                new AggregateError<IError>("not found", notFoundError, secondNotFoundError),
                new ValidationProblemDetails(
                    new Dictionary<string, string[]>()
                    {
                        { "", [notFoundError.Message, secondNotFoundError.Message] },
                    }
                )
                {
                    Detail = "not found",
                    Instance = "/test",
                    Status = (int)HttpStatusCode.BadRequest,
                }
            ),
            "Multiple not found errors"
        );
        yield return TestCase.Of<ErrorWithReasonsCase>(
            (
                "/test",
                new AggregateError<IError>(
                    "aggregated",
                    attemptsMetadataError,
                    simpleError,
                    codeAndRetryableMetadataError
                ),
                new ValidationProblemDetails(
                    new Dictionary<string, string[]>()
                    {
                        {
                            "",
                            [
                                attemptsMetadataError.Message,
                                simpleError.Message,
                                codeAndRetryableMetadataError.Message,
                            ]
                        },
                    }
                )
                {
                    Detail = "aggregated",
                    Instance = "/test",
                    Status = (int)HttpStatusCode.BadRequest,
                    Extensions = new Dictionary<string, object?>()
                    {
                        { "attempts", 3 },
                        { "errorCode", "E-001" },
                        { "retryable", true },
                    },
                }
            ),
            "Errors contributing metadata"
        );
        yield return TestCase.Of<ErrorWithReasonsCase>(
            (
                "/test",
                new AggregateError<IError>(
                    "aggregated",
                    firstCodeMetadataError,
                    secondCodeMetadataError,
                    thirdCodeMetadataError
                ),
                new ValidationProblemDetails(
                    new Dictionary<string, string[]>()
                    {
                        {
                            "",
                            [
                                firstCodeMetadataError.Message,
                                secondCodeMetadataError.Message,
                                thirdCodeMetadataError.Message,
                            ]
                        },
                    }
                )
                {
                    Detail = "aggregated",
                    Instance = "/test",
                    Status = (int)HttpStatusCode.BadRequest,
                    Extensions = new Dictionary<string, object?>()
                    {
                        { "errorCode", new object?[] { "E-001", "E-002", "E-003" } },
                        { "attempts", 3 },
                    },
                }
            ),
            "Errors claiming the same metadata key"
        );
        yield return TestCase.Of<ErrorWithReasonsCase>(
            (
                "/test",
                new AggregateError<IError>("aggregated", traceIdMetadataError, simpleError),
                new ValidationProblemDetails(
                    new Dictionary<string, string[]>()
                    {
                        { "", [traceIdMetadataError.Message, simpleError.Message] },
                    }
                )
                {
                    Detail = "aggregated",
                    Instance = "/test",
                    Status = (int)HttpStatusCode.BadRequest,
                }
            ),
            "Metadata named traceId not overwriting the trace identifier"
        );
        yield return TestCase.Of<ErrorWithReasonsCase>(
            (
                "/test",
                new AggregateError<IError>(
                    "aggregated",
                    withFieldValidationError,
                    new AggregateError<IError>(nestedValidationError, nestedSimpleError)
                ),
                new ValidationProblemDetails(
                    new Dictionary<string, string[]>()
                    {
                        { withFieldValidationError.FieldName!, [withFieldValidationError.Message] },
                        { nestedValidationError.FieldName!, [nestedValidationError.Message] },
                        { "", [nestedSimpleError.Message] },
                    }
                )
                {
                    Detail = "aggregated",
                    Instance = "/test",
                    Status = (int)HttpStatusCode.BadRequest,
                }
            ),
            "Nested aggregated errors keyed by field name"
        );
        yield return TestCase.Of<ErrorWithReasonsCase>(
            (
                "/test",
                new AggregateError<IError>(
                    "aggregated",
                    simpleError,
                    new AggregateError<IError>(
                        nestedSimpleError,
                        new AggregateError<IError>(nestedCodeMetadataError)
                    )
                ),
                new ValidationProblemDetails(
                    new Dictionary<string, string[]>()
                    {
                        {
                            "",
                            [
                                simpleError.Message,
                                nestedSimpleError.Message,
                                nestedCodeMetadataError.Message,
                            ]
                        },
                    }
                )
                {
                    Detail = "aggregated",
                    Instance = "/test",
                    Status = (int)HttpStatusCode.BadRequest,
                    Extensions = new Dictionary<string, object?>() { { "errorCode", "E-002" } },
                }
            ),
            "Deeply nested error with metadata"
        );
        yield return TestCase.Of<ErrorWithReasonsCase>(
            (
                "/test",
                new AggregateError<IError>(
                    "aggregated",
                    firstCodeMetadataError,
                    new AggregateError<IError>(nestedCodeMetadataError)
                ),
                new ValidationProblemDetails(
                    new Dictionary<string, string[]>()
                    {
                        { "", [firstCodeMetadataError.Message, nestedCodeMetadataError.Message] },
                    }
                )
                {
                    Detail = "aggregated",
                    Instance = "/test",
                    Status = (int)HttpStatusCode.BadRequest,
                    Extensions = new Dictionary<string, object?>()
                    {
                        { "errorCode", new object?[] { "E-001", "E-002" } },
                    },
                }
            ),
            "Metadata key claimed across nesting"
        );
        yield return TestCase.Of<ErrorWithReasonsCase>(
            (
                "/test",
                new AggregateError<IError>("not found", new AggregateError<IError>(notFoundError)),
                new ProblemDetails()
                {
                    Detail = "not found",
                    Instance = "/test",
                    Status = (int)HttpStatusCode.NotFound,
                }
            ),
            "Nested single not found error"
        );
        yield return TestCase.Of<ErrorWithReasonsCase>(
            (
                "/test",
                new AggregateError<IError>(
                    "aggregated",
                    withFieldValidationError,
                    new AggregateError<IError>(
                        withField2ValidationError,
                        secondFieldValidationError,
                        new AggregateError<IError>(
                            deeplyNestedValidationError,
                            simpleError,
                            nestedCodeMetadataError
                        )
                    )
                ),
                new ValidationProblemDetails(
                    new Dictionary<string, string[]>()
                    {
                        {
                            withFieldValidationError.FieldName!,
                            [
                                withFieldValidationError.Message,
                                withField2ValidationError.Message,
                                deeplyNestedValidationError.Message,
                            ]
                        },
                        {
                            secondFieldValidationError.FieldName!,
                            [secondFieldValidationError.Message]
                        },
                        { "", [simpleError.Message, nestedCodeMetadataError.Message] },
                    }
                )
                {
                    Detail = "aggregated",
                    Instance = "/test",
                    Status = (int)HttpStatusCode.BadRequest,
                    Extensions = new Dictionary<string, object?>() { { "errorCode", "E-002" } },
                }
            ),
            "Same field name across nesting levels"
        );
        yield return TestCase.Of<ErrorWithReasonsCase>(
            (
                "/test",
                new AggregateError<IError>(
                    "aggregated",
                    fieldWithMetadataValidationError,
                    simpleError
                ),
                new ValidationProblemDetails(
                    new Dictionary<string, string[]>()
                    {
                        {
                            fieldWithMetadataValidationError.FieldName!,
                            [fieldWithMetadataValidationError.Message]
                        },
                        { "", [simpleError.Message] },
                    }
                )
                {
                    Detail = "aggregated",
                    Instance = "/test",
                    Status = (int)HttpStatusCode.BadRequest,
                    Extensions = new Dictionary<string, object?>() { { "errorCode", "E-100" } },
                }
            ),
            "Validation error carrying both field name and metadata"
        );
    }

    public static IEnumerable<Func<TestDataRow<ErrorCase>>> CreateErrorTestData()
    {
        yield return TestCase.Of<ErrorCase>(
            (
                "/test",
                new RuleError("status", "my rule error"),
                new ProblemDetails()
                {
                    Detail = "my rule error",
                    Instance = "/test",
                    Status = (int)HttpStatusCode.Conflict,
                }
            ),
            "Single rule error"
        );
        yield return TestCase.Of<ErrorCase>(
            (
                "/test",
                ErrorExtensionsTest.CreateErrorMock("my error test"),
                new ProblemDetails()
                {
                    Detail = "my error test",
                    Instance = "/test",
                    Status = (int)HttpStatusCode.BadRequest,
                }
            ),
            "Error without metadata support"
        );
        yield return TestCase.Of<ErrorCase>(
            (
                null,
                ErrorExtensionsTest.CreateErrorMock("my error test 2"),
                new ProblemDetails()
                {
                    Detail = "my error test 2",
                    Instance = null,
                    Status = (int)HttpStatusCode.BadRequest,
                }
            ),
            "Error without metadata support and without path"
        );
        yield return TestCase.Of<ErrorCase>(
            (
                "/test",
                new Error("my metadata error", new Dictionary<string, object?>()),
                new ProblemDetails()
                {
                    Detail = "my metadata error",
                    Instance = "/test",
                    Status = (int)HttpStatusCode.BadRequest,
                }
            ),
            "Without metadata"
        );
        yield return TestCase.Of<ErrorCase>(
            (
                "/test",
                new Error(
                    "my metadata error 2",
                    new Dictionary<string, object?>() { { "errorCode", "E-001" } }
                ),
                new ProblemDetails()
                {
                    Detail = "my metadata error 2",
                    Instance = "/test",
                    Status = (int)HttpStatusCode.BadRequest,
                    Extensions = new Dictionary<string, object?>() { { "errorCode", "E-001" } },
                }
            ),
            "Single metadata entry"
        );
        yield return TestCase.Of<ErrorCase>(
            (
                "/test2",
                new Error(
                    "my metadata error 3",
                    new Dictionary<string, object?>()
                    {
                        { "errorCode", "E-002" },
                        { "attempts", 3 },
                        { "retryable", true },
                    }
                ),
                new ProblemDetails()
                {
                    Detail = "my metadata error 3",
                    Instance = "/test2",
                    Status = (int)HttpStatusCode.BadRequest,
                    Extensions = new Dictionary<string, object?>()
                    {
                        { "errorCode", "E-002" },
                        { "attempts", 3 },
                        { "retryable", true },
                    },
                }
            ),
            "Multiple metadata entries"
        );
        yield return TestCase.Of<ErrorCase>(
            (
                null,
                new Error(
                    "my metadata error 4",
                    new Dictionary<string, object?>() { { "errorCode", "E-003" } }
                ),
                new ProblemDetails()
                {
                    Detail = "my metadata error 4",
                    Instance = null,
                    Status = (int)HttpStatusCode.BadRequest,
                    Extensions = new Dictionary<string, object?>() { { "errorCode", "E-003" } },
                }
            ),
            "Metadata without path"
        );
        yield return TestCase.Of<ErrorCase>(
            (
                "/test",
                new ValidationError(
                    "fieldName",
                    "my validation error",
                    new Dictionary<string, object?>() { { "errorCode", "E-004" } }
                ),
                new ProblemDetails()
                {
                    Detail = "my validation error",
                    Instance = "/test",
                    Status = (int)HttpStatusCode.BadRequest,
                    Extensions = new Dictionary<string, object?>() { { "errorCode", "E-004" } },
                }
            ),
            "Validation error carrying metadata"
        );
        yield return TestCase.Of<ErrorCase>(
            (
                "/test",
                new Error(
                    "my metadata error 5",
                    new Dictionary<string, object?>() { { "traceId", "spoofed" } }
                ),
                new ProblemDetails()
                {
                    Detail = "my metadata error 5",
                    Instance = "/test",
                    Status = (int)HttpStatusCode.BadRequest,
                }
            ),
            "Metadata named traceId not overwriting the trace identifier"
        );
    }

    [Test]
    [MethodDataSource(nameof(CreateErrorWithReasonsTestData))]
    public async Task TestToProblemDetails_WhenErrorWithReasonsGiven_ThenProblemDetailsIsReturned(
        string? path,
        object errorValue,
        ProblemDetails expectedProblemDetails
    )
    {
        AggregateError<IError> error = (AggregateError<IError>)errorValue;
        Guid traceId = Guid.NewGuid();
        Mock<HttpContext> httpContextMock = HttpContextMock.Create(path, traceId.ToString());

        ProblemDetails problemDetails = error.ToProblemDetails(
            path is not null ? httpContextMock.Object : null
        );

        using (Assert.Multiple())
        {
            if (problemDetails is ValidationProblemDetails validationProblemDetails)
            {
                _ = await Assert
                    .That(validationProblemDetails.Errors)
                    .IsEquivalentTo((expectedProblemDetails as ValidationProblemDetails)!.Errors);
            }

            _ = await Assert
                .That(problemDetails.Detail?.Replace("\r\n", "\n"))
                .IsEqualTo(expectedProblemDetails.Detail?.Replace("\r\n", "\n"));
            _ = await Assert.That(problemDetails.Status).IsEqualTo(expectedProblemDetails.Status);
            _ = await Assert
                .That(problemDetails.Instance)
                .IsEqualTo(expectedProblemDetails.Instance);
            _ = await Assert
                .That(ErrorExtensionsTest.ExtensionsExceptTraceId(problemDetails))
                .IsEquivalentTo(expectedProblemDetails.Extensions);
            _ = await Assert
                .That(problemDetails.Extensions["traceId"])
                .IsEqualTo(Activity.Current?.Id ?? (path is not null ? traceId.ToString() : null));
        }
    }

    [Test]
    [MethodDataSource(nameof(CreateErrorTestData))]
    public async Task TestToProblemDetails_WhenErrorGiven_ThenProblemDetailsIsReturned(
        string? path,
        IError error,
        ProblemDetails expectedProblemDetails
    )
    {
        Guid traceId = Guid.NewGuid();
        Mock<HttpContext> httpContextMock = HttpContextMock.Create(path, traceId.ToString());

        ProblemDetails problemDetails = error.ToProblemDetails(
            path is not null ? httpContextMock.Object : null
        );

        using (Assert.Multiple())
        {
            _ = await Assert.That(problemDetails.Detail).IsEqualTo(expectedProblemDetails.Detail);
            _ = await Assert.That(problemDetails.Status).IsEqualTo(expectedProblemDetails.Status);
            _ = await Assert
                .That(problemDetails.Instance)
                .IsEqualTo(expectedProblemDetails.Instance);

            _ = await Assert
                .That(ErrorExtensionsTest.ExtensionsExceptTraceId(problemDetails))
                .IsEquivalentTo(expectedProblemDetails.Extensions);
            _ = await Assert
                .That(problemDetails.Extensions["traceId"])
                .IsEqualTo(Activity.Current?.Id ?? (path is not null ? traceId.ToString() : null));
        }
    }

    private static IError CreateErrorMock(string message)
    {
        Mock<IError> errorMock = new();
        _ = errorMock.Setup(error => error.Message).Returns(message);

        return errorMock.Object;
    }

    private static IDictionary<string, object?> ExtensionsExceptTraceId(
        ProblemDetails problemDetails
    ) =>
        problemDetails
            .Extensions.Where(extension => extension.Key != "traceId")
            .ToDictionary(extension => extension.Key, extension => extension.Value);
}
