using DDD.Domain.Model.Validation;
using Utils.Functional;
using Utils.Validation;

namespace DDD.Tests.Unit.Domain.Rules.TestDoubles;

internal class AggregateRootFieldsValidatorFake
    : DomainObjectValidator<AggregateRootFieldsValidatorFake, RuleEnforcedAggregateRootFake>
{
    public static ValidationError EmptyTextFieldError { get; } =
        new(nameof(RuleEnforcedAggregateRootFake.TextField), "Empty text field given.");

    public static ValidationError LessThanZeroIntFieldError { get; } =
        new(nameof(RuleEnforcedAggregateRootFake.IntField), "Int field can't be less than zero.");

    public string? TextField { get; set; }
    public int? IntField { get; set; }

    protected override AggregateRootFieldsValidatorFake ValidationSource => this;

    public AggregateRootFieldsValidatorFake()
    {
        _ = this
            .Configuration.WithValidation(
                nameof(RuleEnforcedAggregateRootFake.TextField),
                source =>
                    source.TextField == string.Empty
                        ? AggregateRootFieldsValidatorFake.EmptyTextFieldError
                        : null
            )
            .WithValidation(
                nameof(RuleEnforcedAggregateRootFake.IntField),
                source =>
                    source.IntField < 0
                        ? AggregateRootFieldsValidatorFake.LessThanZeroIntFieldError
                        : null
            );
    }

    public ValidationResult<IError> Validate(string textField, int intField)
    {
        this.TextField = textField;
        this.IntField = intField;

        return this.Validate();
    }

    protected override void UpdateSource(RuleEnforcedAggregateRootFake validationTarget)
    {
        this.TextField = validationTarget.TextField;
        this.IntField = validationTarget.IntField;
    }
}
