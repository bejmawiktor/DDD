using DDD.Domain.Model.Rules;
using Utils.Functional;
using Utils.Rules;
using Utils.Validation;

namespace DDD.Tests.Unit.Domain.Rules.TestDoubles;

internal class RuleEnforcedAggregateRootFake
    : AggregateRoot<
        int,
        RuleEnforcedAggregateRootFake,
        AggregateRootFieldsValidatorFake,
        AggregateRootRulesEnforcerFake
    >
{
    private string textField;

    public string TextField
    {
        get => this.textField;
        set
        {
            this.Validator.Ensure(
                nameof(RuleEnforcedAggregateRootFake.TextField),
                source => source.TextField = value
            );
            this.RulesEnforcer.Ensure(new TextFieldUpdateContextFake(value));

            this.textField = value;
        }
    }

    public int IntField { get; }

    public RuleEnforcedAggregateRootFake(int id, string textField, int intField)
        : base(id)
    {
        this.Validator.Validate(textField, intField).ThrowIfFailed();

        this.textField = textField;
        this.IntField = intField;
    }

    internal RuleResult<IError> CheckTextFieldUpdate(string textField) =>
        this.RulesEnforcer.Check(new TextFieldUpdateContextFake(textField));
}
