using DDD.Tests.Unit.Domain.Rules.TestDoubles;

namespace DDD.Tests.Unit.Domain.Rules;

internal class EntityTest
{
    [Test]
    public async Task TestOperation_WhenAllowedAmountGiven_ThenStateIsChanged()
    {
        RuleEnforcedEntityFake entity = new(1, 10);

        entity.Increase(20);

        _ = await Assert.That(entity.Amount).IsEqualTo(30);
    }

    [Test]
    public async Task TestOperation_WhenAmountExceedingLimitGiven_ThenAggregateExceptionIsThrown()
    {
        RuleEnforcedEntityFake entity = new(1, 90);

        AggregateException? exception = Assert.Throws<AggregateException>(() =>
            entity.Increase(20)
        );

        using (Assert.Multiple())
        {
            _ = await Assert
                .That(exception?.InnerExceptions.Single().Message)
                .IsEqualTo(EntityRulesEnforcerFake.ExceededLimitError.Message);
            _ = await Assert.That(entity.Amount).IsEqualTo(90);
        }
    }

    [Test]
    public async Task TestOperation_WhenPerformedTwice_ThenCurrentStateIsSeenByRules()
    {
        RuleEnforcedEntityFake entity = new(1, 0);

        entity.Increase(60);

        AggregateException? exception = Assert.Throws<AggregateException>(() =>
            entity.Increase(60)
        );

        using (Assert.Multiple())
        {
            _ = await Assert
                .That(exception?.InnerExceptions.Single().Message)
                .IsEqualTo(EntityRulesEnforcerFake.ExceededLimitError.Message);
            _ = await Assert.That(entity.Amount).IsEqualTo(60);
        }
    }

    [Test]
    public async Task TestConstructing_WhenNegativeAmountGiven_ThenAggregateExceptionIsThrown()
    {
        AggregateException? exception = Assert.Throws<AggregateException>(() =>
            new RuleEnforcedEntityFake(1, -1)
        );

        _ = await Assert
            .That(exception?.InnerExceptions.Single().Message)
            .IsEqualTo(EntityFieldsValidatorFake.NegativeAmountError.Message);
    }
}
