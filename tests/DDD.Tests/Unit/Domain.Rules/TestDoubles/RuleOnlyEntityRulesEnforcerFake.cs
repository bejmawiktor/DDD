using DDD.Domain.Model.Rules;
using Utils.Functional;
using Utils.Rules;
using Utils.Validation;

namespace DDD.Tests.Unit.Domain.Rules.TestDoubles;

internal class RuleOnlyEntityRulesEnforcerFake
    : DomainRulesEnforcer<RuleOnlyEntityRulesEnforcerFake, RuleOnlyEntityFake>,
        IRuleEnforcer<CounterIncreaseContextFake>
{
    public const int CounterLimit = 30;

    public static ValidationError ExceededCounterLimitError { get; } =
        new(nameof(RuleOnlyEntityFake.Counter), "Counter can't exceed the limit.");

    public RuleOnlyEntityRulesEnforcerFake() { }

    public RuleOnlyEntityRulesEnforcerFake(RuleOnlyEntityFake entity)
        : base(entity) { }

    public RuleResult<IError> Check(CounterIncreaseContextFake context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return this.Target.Counter + context.Amount > RuleOnlyEntityRulesEnforcerFake.CounterLimit
            ? RuleResult<IError>.Failed(RuleOnlyEntityRulesEnforcerFake.ExceededCounterLimitError)
            : RuleResult<IError>.Successful();
    }
}
