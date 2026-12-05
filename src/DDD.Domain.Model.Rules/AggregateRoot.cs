namespace DDD.Domain.Model.Rules;

/// <summary>
/// Aggregate root that carries a dedicated
/// <see cref="DomainRuleEnforcer{TRuleEnforcer, TTarget}"/> holding the rules of its
/// operations. Accessing <see cref="RuleEnforcer"/> points it at the current instance, so
/// a rule sees the aggregate's state alongside the operation's context.
/// </summary>
/// <typeparam name="TIdentifier">Type of the aggregate root identifier.</typeparam>
/// <typeparam name="TDeriviedAggregateRoot">
/// The concrete aggregate root type deriving from this class (curiously recurring generic
/// pattern).
/// </typeparam>
/// <typeparam name="TRuleEnforcer">
/// The rule enforcer type for this aggregate root. Must have a public parameterless
/// constructor.
/// </typeparam>
/// <param name="id">The identifier of the aggregate root. Cannot be <see langword="null"/>.</param>
public abstract class AggregateRoot<TIdentifier, TDeriviedAggregateRoot, TRuleEnforcer>(
    TIdentifier id
) : AggregateRoot<TIdentifier>(id)
    where TRuleEnforcer : DomainRuleEnforcer<TRuleEnforcer, TDeriviedAggregateRoot>, new()
    where TDeriviedAggregateRoot : AggregateRoot<TIdentifier, TDeriviedAggregateRoot, TRuleEnforcer>
    where TIdentifier : notnull, IEquatable<TIdentifier>
{
    /// <summary>
    /// Gets the rule enforcer for this aggregate root, pointed at the current instance on
    /// every access.
    /// </summary>
    protected TRuleEnforcer RuleEnforcer
    {
        get
        {
            field.Update((TDeriviedAggregateRoot)this);

            return field;
        }
    } = new();
}
