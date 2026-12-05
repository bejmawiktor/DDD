using DDD.Domain.Model.Validation;

namespace DDD.Domain.Model.Rules;

/// <summary>
/// Aggregate root that carries a dedicated
/// <see cref="DomainRulesEnforcer{TRulesEnforcer, TTarget}"/> holding the rules of its
/// operations. Accessing <see cref="RulesEnforcer"/> points it at the current instance, so
/// a rule sees the aggregate's state alongside the operation's context.
/// </summary>
/// <remarks>
/// Use this one where the aggregate has no invariants of its own to check — only rules
/// about what its operations allow. Where it has both, derive from
/// <see cref="AggregateRoot{TIdentifier, TDeriviedAggregateRoot, TValidator, TRulesEnforcer}"/>
/// instead, which adds a validator beside the enforcer.
/// </remarks>
/// <typeparam name="TIdentifier">Type of the aggregate root identifier.</typeparam>
/// <typeparam name="TDeriviedAggregateRoot">
/// The concrete aggregate root type deriving from this class (curiously recurring generic
/// pattern).
/// </typeparam>
/// <typeparam name="TRulesEnforcer">
/// The rules enforcer type for this aggregate root. Must have a public parameterless
/// constructor.
/// </typeparam>
/// <param name="id">The identifier of the aggregate root. Cannot be <see langword="null"/>.</param>
public abstract class AggregateRoot<TIdentifier, TDeriviedAggregateRoot, TRulesEnforcer>(
    TIdentifier id
) : AggregateRoot<TIdentifier>(id)
    where TRulesEnforcer : DomainRulesEnforcer<TRulesEnforcer, TDeriviedAggregateRoot>, new()
    where TDeriviedAggregateRoot : AggregateRoot<
            TIdentifier,
            TDeriviedAggregateRoot,
            TRulesEnforcer
        >
    where TIdentifier : notnull, IEquatable<TIdentifier>
{
    /// <summary>
    /// Gets the rules enforcer for this aggregate root, pointed at the current instance on
    /// every access.
    /// </summary>
    protected TRulesEnforcer RulesEnforcer
    {
        get
        {
            field.Update((TDeriviedAggregateRoot)this);

            return field;
        }
    } = new();
}

/// <summary>
/// Aggregate root that carries both a
/// <see cref="DomainObjectValidator{TValidationSource, TValidationTarget}"/> for its own
/// invariants and a <see cref="DomainRulesEnforcer{TRulesEnforcer, TTarget}"/> for the rules
/// of its operations. The two answer different questions and are used apart: the validator
/// decides whether a state is valid, the enforcer whether an operation is allowed.
/// </summary>
/// <typeparam name="TIdentifier">Type of the aggregate root identifier.</typeparam>
/// <typeparam name="TDeriviedAggregateRoot">
/// The concrete aggregate root type deriving from this class (curiously recurring generic
/// pattern).
/// </typeparam>
/// <typeparam name="TValidator">
/// The validator type for this aggregate root. Must have a public parameterless
/// constructor.
/// </typeparam>
/// <typeparam name="TRulesEnforcer">
/// The rules enforcer type for this aggregate root. Must have a public parameterless
/// constructor.
/// </typeparam>
/// <param name="id">The identifier of the aggregate root. Cannot be <see langword="null"/>.</param>
public abstract class AggregateRoot<
    TIdentifier,
    TDeriviedAggregateRoot,
    TValidator,
    TRulesEnforcer
>(TIdentifier id)
    : DDD.Domain.Model.AggregateRoot<TIdentifier, TDeriviedAggregateRoot, TValidator>(id)
    where TValidator : DomainObjectValidator<TValidator, TDeriviedAggregateRoot>, new()
    where TRulesEnforcer : DomainRulesEnforcer<TRulesEnforcer, TDeriviedAggregateRoot>, new()
    where TDeriviedAggregateRoot : AggregateRoot<
            TIdentifier,
            TDeriviedAggregateRoot,
            TValidator,
            TRulesEnforcer
        >
    where TIdentifier : notnull, IEquatable<TIdentifier>
{
    /// <summary>
    /// Gets the rules enforcer for this aggregate root, pointed at the current instance on
    /// every access.
    /// </summary>
    protected TRulesEnforcer RulesEnforcer
    {
        get
        {
            field.Update((TDeriviedAggregateRoot)this);

            return field;
        }
    } = new();
}
