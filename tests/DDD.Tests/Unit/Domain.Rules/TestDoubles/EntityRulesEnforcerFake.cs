using DDD.Domain.Model.Rules;
using Utils.Functional;
using Utils.Rules;
using Utils.Validation;

namespace DDD.Tests.Unit.Domain.Rules.TestDoubles;

internal class EntityRulesEnforcerFake
    : DomainRulesEnforcer<EntityRulesEnforcerFake, RuleEnforcedEntityFake>,
        IRuleEnforcer<EntityOperationContextFake>
{
    public const int AmountLimit = 100;

    public static ValidationError ExceededLimitError { get; } =
        new(nameof(RuleEnforcedEntityFake.Amount), "Amount can't exceed the limit.");

    public EntityRulesEnforcerFake() { }

    public EntityRulesEnforcerFake(RuleEnforcedEntityFake entity)
        : base(entity) { }

    public RuleResult<IError> Check(EntityOperationContextFake context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return this.Target.Amount + context.Amount > EntityRulesEnforcerFake.AmountLimit
            ? RuleResult<IError>.Failed(EntityRulesEnforcerFake.ExceededLimitError)
            : RuleResult<IError>.Successful();
    }
}
