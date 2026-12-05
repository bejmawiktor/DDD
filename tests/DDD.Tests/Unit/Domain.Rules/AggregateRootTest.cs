using DDD.Tests.Unit.Domain.Rules.TestDoubles;
using Utils.Functional;
using Utils.Rules;
using Utils.Validation;

namespace DDD.Tests.Unit.Domain.Rules;

internal class AggregateRootTest
{
    [Test]
    public async Task TestConstructing_WhenCorrectDataGiven_ThenNoExceptionIsThrown()
    {
        RuleEnforcedAggregateRootFake aggregateRoot = new(1, "example text", 5);

        using (Assert.Multiple())
        {
            _ = await Assert.That(aggregateRoot.TextField).IsEqualTo("example text");
            _ = await Assert.That(aggregateRoot.IntField).IsEqualTo(5);
        }
    }

    [Test]
    public async Task TestConstructing_WhenIncorrectDataGiven_ThenAggregateExceptionIsThrown()
    {
        AggregateException? exception = Assert.Throws<AggregateException>(() =>
            new RuleEnforcedAggregateRootFake(1, "", -1)
        );

        _ = await Assert
            .That(exception?.Flatten().InnerExceptions.Select(exception => exception.ToString()))
            .IsEquivalentTo(
                new AggregateException(
                    AggregateRootFieldsValidatorFake.EmptyTextFieldError.ToException(),
                    AggregateRootFieldsValidatorFake.LessThanZeroIntFieldError.ToException()
                )
                    .Flatten()
                    .InnerExceptions.Select(exception => exception.ToString())
            );
    }

    [Test]
    public async Task TestUpdating_WhenCorrectDataGiven_ThenValueIsAssigned()
    {
        RuleEnforcedAggregateRootFake aggregateRoot = new(1, "example text", 5)
        {
            TextField = "second text",
        };

        _ = await Assert.That(aggregateRoot.TextField).IsEqualTo("second text");
    }

    [Test]
    public async Task TestUpdating_WhenIncorrectDataGiven_ThenAggregateExceptionIsThrown()
    {
        RuleEnforcedAggregateRootFake aggregateRoot = new(1, "example text", 5);

        AggregateException? exception = Assert.Throws<AggregateException>(() =>
            aggregateRoot.TextField = ""
        );

        _ = await Assert
            .That(exception?.InnerExceptions.Single().Message)
            .IsEqualTo(AggregateRootFieldsValidatorFake.EmptyTextFieldError.Message);
    }

    [Test]
    public async Task TestUpdating_WhenForbiddenByCurrentStateGiven_ThenAggregateExceptionIsThrown()
    {
        RuleEnforcedAggregateRootFake aggregateRoot = new(1, "example text", 10);

        AggregateException? exception = Assert.Throws<AggregateException>(() =>
            aggregateRoot.TextField = "second text"
        );

        using (Assert.Multiple())
        {
            _ = await Assert
                .That(exception?.InnerExceptions.Single().Message)
                .IsEqualTo(AggregateRootRulesEnforcerFake.FrozenTextFieldError.Message);
            _ = await Assert.That(aggregateRoot.TextField).IsEqualTo("example text");
        }
    }

    [Test]
    public async Task TestCheck_WhenForbiddenByCurrentStateGiven_ThenFailureResultIsReturned()
    {
        RuleEnforcedAggregateRootFake aggregateRoot = new(1, "example text", 10);

        RuleResult<IError> result = aggregateRoot.CheckTextFieldUpdate("second text");

        using (Assert.Multiple())
        {
            _ = await Assert.That(result.IsFailure).IsTrue();
            _ = await Assert
                .That(result.Error?.Errors.Single())
                .IsEqualTo(AggregateRootRulesEnforcerFake.FrozenTextFieldError);
        }
    }

    [Test]
    public async Task TestCheck_WhenAllowedOperationGiven_ThenSuccessfulResultIsReturned()
    {
        RuleEnforcedAggregateRootFake aggregateRoot = new(1, "example text", 5);

        RuleResult<IError> result = aggregateRoot.CheckTextFieldUpdate("second text");

        using (Assert.Multiple())
        {
            _ = await Assert.That(result.IsSuccess).IsTrue();
            _ = await Assert.That(aggregateRoot.TextField).IsEqualTo("example text");
        }
    }

    [Test]
    public async Task TestCheck_WhenCreatedForAggregateRoot_ThenRuleSeesItsState()
    {
        RuleEnforcedAggregateRootFake aggregateRoot = new(1, "text", 10);

        RuleResult<IError> result = new AggregateRootRulesEnforcerFake(aggregateRoot).Check(
            new TextFieldUpdateContextFake("other")
        );

        _ = await Assert
            .That(result.Error?.Errors.Single())
            .IsEqualTo(AggregateRootRulesEnforcerFake.FrozenTextFieldError);
    }
}
