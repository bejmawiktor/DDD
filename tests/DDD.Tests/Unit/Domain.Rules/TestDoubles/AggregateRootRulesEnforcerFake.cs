using DDD.Domain.Model.Rules;
using Utils.Functional;
using Utils.Rules;
using Utils.Validation;

namespace DDD.Tests.Unit.Domain.Rules.TestDoubles;

internal class AggregateRootRulesEnforcerFake
    : DomainRulesEnforcer<AggregateRootRulesEnforcerFake, RuleEnforcedAggregateRootFake>,
        IRuleEnforcer<TextFieldUpdateContextFake>
{
    public static ValidationError FrozenTextFieldError { get; } =
        new(
            nameof(RuleEnforcedAggregateRootFake.TextField),
            "Text field can't be changed once int field is ten."
        );

    public AggregateRootRulesEnforcerFake() { }

    public AggregateRootRulesEnforcerFake(RuleEnforcedAggregateRootFake aggregateRoot)
        : base(aggregateRoot) { }

    public RuleResult<IError> Check(TextFieldUpdateContextFake context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return this.Target.IntField == 10
            ? RuleResult<IError>.Failed(AggregateRootRulesEnforcerFake.FrozenTextFieldError)
            : RuleResult<IError>.Successful();
    }
}
