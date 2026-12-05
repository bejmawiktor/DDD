using DDD.Domain.Model.Rules;
using Utils.Rules;
using Utils.Validation;

namespace DDD.Tests.Unit.Domain.Rules.TestDoubles;

internal class RuleEnforcedEntityFake(int id, int amount)
    : Entity<int, RuleEnforcedEntityFake, EntityRuleEnforcerFake>(id),
        IValidationTarget<RuleEnforcedEntityFake, EntityFieldsValidatorFake>
{
    public int Amount { get; private set; } = amount;

    internal void Increase(int amount)
    {
        this.RuleEnforcer.Ensure(new EntityOperationContextFake(amount));

        this.Amount += amount;
    }
}
