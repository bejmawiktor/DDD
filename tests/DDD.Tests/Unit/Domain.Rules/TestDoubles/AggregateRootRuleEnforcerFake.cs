using DDD.Domain.Model.Rules;
using Utils.Functional;
using Utils.Rules;
using Utils.Validation;

namespace DDD.Tests.Unit.Domain.Rules.TestDoubles;

internal class AggregateRootRuleEnforcerFake
    : DomainRuleEnforcer<AggregateRootRuleEnforcerFake, RuleEnforcedAggregateRootFake>,
        IRuleEnforcer<CreationContextFake>,
        IRuleEnforcer<TextFieldUpdateContextFake>
{
    public static ValidationError FrozenTextFieldError { get; } =
        new(
            nameof(RuleEnforcedAggregateRootFake.TextField),
            "Text field can't be changed once int field is ten."
        );

    private AggregateRootFieldsValidatorFake FieldsValidator { get; } = new();

    public ValidationResult<IError> Check(CreationContextFake context) =>
        this.FieldsValidator.Validate(source =>
        {
            source.TextField = context.TextField;
            source.IntField = context.IntField;
        });

    public ValidationResult<IError> Check(TextFieldUpdateContextFake context) =>
        ValidationResult<IError>.Combine(
            this.FieldsValidator.Validate(
                nameof(RuleEnforcedAggregateRootFake.TextField),
                source => source.TextField = context.TextField
            ),
            this.CheckTextFieldIsNotFrozen()
        );

    private ValidationResult<IError> CheckTextFieldIsNotFrozen() =>
        this.Target.IntField == 10
            ? ValidationResult<IError>.Failed(AggregateRootRuleEnforcerFake.FrozenTextFieldError)
            : ValidationResult<IError>.Successful();
}
