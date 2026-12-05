namespace DDD.Domain.Model.Rules;

/// <summary>
/// Entity that carries a dedicated
/// <see cref="DomainRuleEnforcer{TRuleEnforcer, TTarget}"/> holding the rules of its
/// operations. Accessing <see cref="RuleEnforcer"/> points it at the current instance, so
/// a rule sees the entity's state alongside the operation's context.
/// </summary>
/// <typeparam name="TIdentifier">Type of the entity identifier.</typeparam>
/// <typeparam name="TDeriviedEntity">
/// The concrete entity type deriving from this class (curiously recurring generic
/// pattern).
/// </typeparam>
/// <typeparam name="TRuleEnforcer">
/// The rule enforcer type for this entity. Must have a public parameterless constructor.
/// </typeparam>
/// <param name="id">The identifier of the entity. Cannot be <see langword="null"/>.</param>
public abstract class Entity<TIdentifier, TDeriviedEntity, TRuleEnforcer>(TIdentifier id)
    : Entity<TIdentifier>(id)
    where TRuleEnforcer : DomainRuleEnforcer<TRuleEnforcer, TDeriviedEntity>, new()
    where TDeriviedEntity : Entity<TIdentifier, TDeriviedEntity, TRuleEnforcer>
    where TIdentifier : notnull, IEquatable<TIdentifier>
{
    /// <summary>
    /// Gets the rule enforcer for this entity, pointed at the current instance on every
    /// access.
    /// </summary>
    protected TRuleEnforcer RuleEnforcer
    {
        get
        {
            field.Update((TDeriviedEntity)this);

            return field;
        }
    } = new();
}
