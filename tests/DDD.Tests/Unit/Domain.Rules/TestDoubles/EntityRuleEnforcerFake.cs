using DDD.Domain.Model.Rules;
using Utils.Functional;
using Utils.Rules;
using Utils.Validation;

namespace DDD.Tests.Unit.Domain.Rules.TestDoubles;

internal class EntityRuleEnforcerFake
    : DomainRuleEnforcer<EntityRuleEnforcerFake, RuleEnforcedEntityFake>,
        IRuleEnforcer<EntityOperationContextFake>
{
    public const int AmountLimit = 100;

    public static ValidationError ExceededLimitError { get; } =
        new(nameof(RuleEnforcedEntityFake.Amount), "Amount can't exceed the limit.");

    private EntityFieldsValidatorFake FieldsValidator { get; } = new();

    public ValidationResult<IError> Check(EntityOperationContextFake context) =>
        ValidationResult<IError>.Combine(
            this.FieldsValidator.Validate(this.Target),
            this.CheckLimit(context.Amount)
        );

    private ValidationResult<IError> CheckLimit(int amount) =>
        this.Target.Amount + amount > EntityRuleEnforcerFake.AmountLimit
            ? ValidationResult<IError>.Failed(EntityRuleEnforcerFake.ExceededLimitError)
            : ValidationResult<IError>.Successful();
}
