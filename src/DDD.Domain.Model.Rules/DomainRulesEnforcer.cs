namespace DDD.Domain.Model.Rules;

/// <summary>
/// Base class for an enforcer holding the rules of a domain object's operations. A rule
/// reads the current state from <see cref="Target"/> and the operation's own data from the
/// context it is given.
/// </summary>
/// <remarks>
/// Inside the domain object the enforcer is reached through its protected
/// <c>RulesEnforcer</c>, which points it at the object on every access. Outside it, for
/// example in an application service asking whether an operation is allowed before
/// performing it, construct the enforcer for the object through
/// <see cref="DomainRulesEnforcer{TRulesEnforcer, TTarget}(TTarget)"/>.
/// </remarks>
/// <typeparam name="TRulesEnforcer">
/// The concrete enforcer type deriving from this class (curiously recurring generic
/// pattern). Must have a public parameterless constructor.
/// </typeparam>
/// <typeparam name="TTarget">The domain object whose operations are enforced.</typeparam>
public abstract class DomainRulesEnforcer<TRulesEnforcer, TTarget>
    where TRulesEnforcer : DomainRulesEnforcer<TRulesEnforcer, TTarget>, new()
    where TTarget : IDomainObject
{
    /// <summary>
    /// Initializes an enforcer that is not pointed at any object yet. The domain object
    /// points it at itself whenever its <c>RulesEnforcer</c> is read.
    /// </summary>
    protected DomainRulesEnforcer() { }

    /// <summary>
    /// Initializes an enforcer pointed at the given domain object.
    /// </summary>
    /// <param name="target">The domain object to enforce the rules on.</param>
    /// <exception cref="ArgumentNullException"><paramref name="target"/> is <see langword="null"/>.</exception>
    protected DomainRulesEnforcer(TTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);

        this.Target = target;
    }

    /// <summary>
    /// Gets the domain object the rules are enforced on.
    /// </summary>
    /// <remarks>
    /// While the object is still being constructed its members are not assigned yet, so
    /// rules of a creation operation must read the context they are given rather than
    /// this target.
    /// </remarks>
    protected TTarget Target { get; private set; } = default!;

    /// <summary>
    /// Points the enforcer at the domain object instance to enforce. Called by the domain
    /// object whenever its enforcer is accessed.
    /// </summary>
    /// <param name="target">The domain object to enforce the rules on.</param>
    internal void Update(TTarget target) => this.Target = target;
}
