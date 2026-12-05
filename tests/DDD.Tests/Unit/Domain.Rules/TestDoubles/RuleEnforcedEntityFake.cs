using DDD.Domain.Model.Rules;
using Utils.Functional;
using Utils.Rules;

namespace DDD.Tests.Unit.Domain.Rules.TestDoubles;

internal class RuleEnforcedEntityFake
    : Entity<int, RuleEnforcedEntityFake, EntityFieldsValidatorFake, EntityRulesEnforcerFake>
{
    public int Amount { get; private set; }

    public RuleEnforcedEntityFake(int id, int amount)
        : base(id)
    {
        this.Validator.Validate(amount).ThrowIfFailed();

        this.Amount = amount;
    }

    internal void Increase(int amount)
    {
        this.RulesEnforcer.Ensure(new EntityOperationContextFake(amount));

        this.Amount += amount;
    }
}
