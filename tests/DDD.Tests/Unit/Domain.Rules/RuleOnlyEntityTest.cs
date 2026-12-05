using DDD.Tests.Unit.Domain.Rules.TestDoubles;
using Utils.Functional;
using Utils.Rules;

namespace DDD.Tests.Unit.Domain.Rules;

internal class RuleOnlyEntityTest
{
    [Test]
    public async Task TestOperation_WhenAllowedAmountGiven_ThenStateIsChanged()
    {
        RuleOnlyEntityFake entity = new(1, 10);

        entity.Increase(10);

        _ = await Assert.That(entity.Counter).IsEqualTo(20);
    }

    [Test]
    public async Task TestOperation_WhenAmountExceedingLimitGiven_ThenAggregateExceptionIsThrown()
    {
        RuleOnlyEntityFake entity = new(1, 25);

        AggregateException? exception = Assert.Throws<AggregateException>(() =>
            entity.Increase(10)
        );

        using (Assert.Multiple())
        {
            _ = await Assert
                .That(exception?.InnerExceptions.Single().Message)
                .IsEqualTo(RuleOnlyEntityRulesEnforcerFake.ExceededCounterLimitError.Message);
            _ = await Assert.That(entity.Counter).IsEqualTo(25);
        }
    }

    [Test]
    public async Task TestCheck_WhenCreatedForEntityAfterOperation_ThenCurrentStateIsSeen()
    {
        RuleOnlyEntityFake entity = new(1, 0);

        entity.Increase(20);

        RuleResult<IError> result = new RuleOnlyEntityRulesEnforcerFake(entity).Check(
            new CounterIncreaseContextFake(20)
        );

        using (Assert.Multiple())
        {
            _ = await Assert.That(result.IsFailure).IsTrue();
            _ = await Assert
                .That(result.Error?.Errors.Single())
                .IsEqualTo(RuleOnlyEntityRulesEnforcerFake.ExceededCounterLimitError);
        }
    }
}
