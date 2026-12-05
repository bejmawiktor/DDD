using DDD.Domain.Model.Validation;
using Utils.Functional;
using Utils.Validation;

namespace DDD.Tests.Unit.Domain.Rules.TestDoubles;

internal class EntityFieldsValidatorFake
    : DomainObjectValidator<EntityFieldsValidatorFake, RuleEnforcedEntityFake>
{
    public static ValidationError NegativeAmountError { get; } =
        new(nameof(RuleEnforcedEntityFake.Amount), "Amount can't be negative.");

    public int? Amount { get; set; }

    protected override EntityFieldsValidatorFake ValidationSource => this;

    public EntityFieldsValidatorFake() =>
        _ = this.Configuration.WithValidation(
            nameof(RuleEnforcedEntityFake.Amount),
            source => source.Amount < 0 ? EntityFieldsValidatorFake.NegativeAmountError : null
        );

    public ValidationResult<IError> Validate(int amount)
    {
        this.Amount = amount;

        return this.Validate();
    }

    protected override void UpdateSource(RuleEnforcedEntityFake validationTarget) =>
        this.Amount = validationTarget.Amount;
}
