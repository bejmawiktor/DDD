using DDD.Tests.Unit.Domain.Rules.TestDoubles;
using Utils.Functional;
using Utils.Rules;
using Utils.Validation;

namespace DDD.Tests.Unit.Domain.Rules;

internal class RuleOnlyAggregateRootTest
{
    [Test]
    public async Task TestOperation_WhenAllowedAmountGiven_ThenStateIsChanged()
    {
        RuleOnlyAggregateRootFake aggregateRoot = new(1, 10);

        aggregateRoot.Increase(20);

        _ = await Assert.That(aggregateRoot.Counter).IsEqualTo(30);
    }

    [Test]
    public async Task TestOperation_WhenAmountExceedingLimitGiven_ThenAggregateExceptionIsThrown()
    {
        RuleOnlyAggregateRootFake aggregateRoot = new(1, 40);

        AggregateException? exception = Assert.Throws<AggregateException>(() =>
            aggregateRoot.Increase(20)
        );

        using (Assert.Multiple())
        {
            _ = await Assert
                .That(exception?.InnerExceptions.Single().Message)
                .IsEqualTo(
                    RuleOnlyAggregateRootRulesEnforcerFake.ExceededCounterLimitError.Message
                );
            _ = await Assert.That(aggregateRoot.Counter).IsEqualTo(40);
        }
    }

    [Test]
    public async Task TestCheck_WhenAmountExceedingLimitGiven_ThenFailureResultIsReturned()
    {
        RuleOnlyAggregateRootFake aggregateRoot = new(1, 40);

        RuleResult<IError> result = new RuleOnlyAggregateRootRulesEnforcerFake(aggregateRoot).Check(
            new CounterIncreaseContextFake(20)
        );

        using (Assert.Multiple())
        {
            _ = await Assert.That(result.IsFailure).IsTrue();
            _ = await Assert
                .That(result.Error?.Errors.Single())
                .IsEqualTo(RuleOnlyAggregateRootRulesEnforcerFake.ExceededCounterLimitError);
            _ = await Assert.That(aggregateRoot.Counter).IsEqualTo(40);
        }
    }

    [Test]
    public async Task TestConstructing_WhenNullTargetGiven_ThenArgumentNullExceptionIsThrown()
    {
        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            new RuleOnlyAggregateRootRulesEnforcerFake(null!)
        );

        _ = await Assert.That(exception?.ParamName).IsEqualTo("target");
    }
}
