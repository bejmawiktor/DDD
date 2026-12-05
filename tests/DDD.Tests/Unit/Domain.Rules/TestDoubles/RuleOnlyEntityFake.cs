using DDD.Domain.Model.Rules;
using Utils.Rules;

namespace DDD.Tests.Unit.Domain.Rules.TestDoubles;

internal class RuleOnlyEntityFake(int id, int counter)
    : Entity<int, RuleOnlyEntityFake, RuleOnlyEntityRulesEnforcerFake>(id)
{
    public int Counter { get; private set; } = counter;

    internal void Increase(int amount)
    {
        this.RulesEnforcer.Ensure(new CounterIncreaseContextFake(amount));

        this.Counter += amount;
    }
}
