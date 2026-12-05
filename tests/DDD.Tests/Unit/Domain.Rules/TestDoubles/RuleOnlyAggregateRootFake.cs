using DDD.Domain.Model.Rules;
using Utils.Functional;
using Utils.Rules;
using Utils.Validation;

namespace DDD.Tests.Unit.Domain.Rules.TestDoubles;

internal class RuleOnlyAggregateRootFake(int id, int counter)
    : AggregateRoot<int, RuleOnlyAggregateRootFake, RuleOnlyAggregateRootRulesEnforcerFake>(id)
{
    public int Counter { get; private set; } = counter;

    internal void Increase(int amount)
    {
        this.RulesEnforcer.Ensure(new CounterIncreaseContextFake(amount));

        this.Counter += amount;
    }
}
