using DDD.Domain.Model.Validation;

namespace DDD.Domain.Model.Rules;

/// <summary>
/// Entity that carries a dedicated
/// <see cref="DomainRulesEnforcer{TRulesEnforcer, TTarget}"/> holding the rules of its
/// operations. Accessing <see cref="RulesEnforcer"/> points it at the current instance, so
/// a rule sees the entity's state alongside the operation's context.
/// </summary>
/// <remarks>
/// Use this one where the entity has no invariants of its own to check — only rules about
/// what its operations allow. Where it has both, derive from
/// <see cref="Entity{TIdentifier, TDeriviedEntity, TValidator, TRulesEnforcer}"/> instead,
/// which adds a validator beside the enforcer.
/// </remarks>
/// <typeparam name="TIdentifier">Type of the entity identifier.</typeparam>
/// <typeparam name="TDeriviedEntity">
/// The concrete entity type deriving from this class (curiously recurring generic
/// pattern).
/// </typeparam>
/// <typeparam name="TRulesEnforcer">
/// The rules enforcer type for this entity. Must have a public parameterless constructor.
/// </typeparam>
/// <param name="id">The identifier of the entity. Cannot be <see langword="null"/>.</param>
public abstract class Entity<TIdentifier, TDeriviedEntity, TRulesEnforcer>(TIdentifier id)
    : Entity<TIdentifier>(id)
    where TRulesEnforcer : DomainRulesEnforcer<TRulesEnforcer, TDeriviedEntity>, new()
    where TDeriviedEntity : Entity<TIdentifier, TDeriviedEntity, TRulesEnforcer>
    where TIdentifier : notnull, IEquatable<TIdentifier>
{
    /// <summary>
    /// Gets the rules enforcer for this entity, pointed at the current instance on every
    /// access.
    /// </summary>
    protected TRulesEnforcer RulesEnforcer
    {
        get
        {
            field.Update((TDeriviedEntity)this);

            return field;
        }
    } = new();
}

/// <summary>
/// Entity that carries both a
/// <see cref="DomainObjectValidator{TValidationSource, TValidationTarget}"/> for its own
/// invariants and a <see cref="DomainRulesEnforcer{TRulesEnforcer, TTarget}"/> for the rules
/// of its operations. The two answer different questions and are used apart: the validator
/// decides whether a state is valid, the enforcer whether an operation is allowed.
/// </summary>
/// <typeparam name="TIdentifier">Type of the entity identifier.</typeparam>
/// <typeparam name="TDeriviedEntity">
/// The concrete entity type deriving from this class (curiously recurring generic
/// pattern).
/// </typeparam>
/// <typeparam name="TValidator">
/// The validator type for this entity. Must have a public parameterless constructor.
/// </typeparam>
/// <typeparam name="TRulesEnforcer">
/// The rules enforcer type for this entity. Must have a public parameterless constructor.
/// </typeparam>
/// <param name="id">The identifier of the entity. Cannot be <see langword="null"/>.</param>
public abstract class Entity<TIdentifier, TDeriviedEntity, TValidator, TRulesEnforcer>(
    TIdentifier id
) : DDD.Domain.Model.Entity<TIdentifier, TDeriviedEntity, TValidator>(id)
    where TValidator : DomainObjectValidator<TValidator, TDeriviedEntity>, new()
    where TRulesEnforcer : DomainRulesEnforcer<TRulesEnforcer, TDeriviedEntity>, new()
    where TDeriviedEntity : Entity<TIdentifier, TDeriviedEntity, TValidator, TRulesEnforcer>
    where TIdentifier : notnull, IEquatable<TIdentifier>
{
    /// <summary>
    /// Gets the rules enforcer for this entity, pointed at the current instance on every
    /// access.
    /// </summary>
    protected TRulesEnforcer RulesEnforcer
    {
        get
        {
            field.Update((TDeriviedEntity)this);

            return field;
        }
    } = new();
}
