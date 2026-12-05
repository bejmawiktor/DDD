using DDD.Domain.Model.Rules;
using Utils.Functional;
using Utils.Rules;
using Utils.Validation;

namespace DDD.Tests.Unit.Domain.Rules.TestDoubles;

internal class RuleOnlyAggregateRootRulesEnforcerFake
    : DomainRulesEnforcer<RuleOnlyAggregateRootRulesEnforcerFake, RuleOnlyAggregateRootFake>,
        IRuleEnforcer<CounterIncreaseContextFake>
{
    public const int CounterLimit = 50;

    public static ValidationError ExceededCounterLimitError { get; } =
        new(nameof(RuleOnlyAggregateRootFake.Counter), "Counter can't exceed the limit.");

    public RuleOnlyAggregateRootRulesEnforcerFake() { }

    public RuleOnlyAggregateRootRulesEnforcerFake(RuleOnlyAggregateRootFake aggregateRoot)
        : base(aggregateRoot) { }

    public RuleResult<IError> Check(CounterIncreaseContextFake context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return
            this.Target.Counter + context.Amount
            > RuleOnlyAggregateRootRulesEnforcerFake.CounterLimit
            ? RuleResult<IError>.Failed(
                RuleOnlyAggregateRootRulesEnforcerFake.ExceededCounterLimitError
            )
            : RuleResult<IError>.Successful();
    }
}
