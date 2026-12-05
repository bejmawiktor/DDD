using DDD.Domain.Model.Rules;
using Utils.Functional;
using Utils.Rules;
using Utils.Validation;

namespace DDD.Tests.Unit.Domain.Rules.TestDoubles;

internal class RuleEnforcedAggregateRootFake
    : AggregateRoot<int, RuleEnforcedAggregateRootFake, AggregateRootRuleEnforcerFake>,
        IValidationTarget<RuleEnforcedAggregateRootFake, AggregateRootFieldsValidatorFake>
{
    private string textField;

    public string TextField
    {
        get => this.textField;
        set
        {
            this.RuleEnforcer.Ensure(new TextFieldUpdateContextFake(value));

            this.textField = value;
        }
    }

    public int IntField { get; }

    public RuleEnforcedAggregateRootFake(int id, string textField, int intField)
        : base(id)
    {
        this.RuleEnforcer.Ensure(new CreationContextFake(textField, intField));

        this.textField = textField;
        this.IntField = intField;
    }

    internal ValidationResult<IError> CheckTextFieldUpdate(string textField) =>
        this.RuleEnforcer.Check(new TextFieldUpdateContextFake(textField));
}
