namespace DDD.Domain.Model.Rules;

/// <summary>
/// Base class for an enforcer holding the rules of a domain object's operations. The
/// object keeps it pointed at itself through <see cref="Update"/>, so a rule reads the
/// current state from <see cref="Target"/> and the operation's own data from the context
/// it is given.
/// </summary>
/// <remarks>
/// An enforcer carries no rule engine of its own: it holds one validator per operation
/// and delegates to it, which is why the validators stay a private detail of the
/// enforcer and the object exposes only <c>RuleEnforcer</c>.
/// </remarks>
/// <typeparam name="TRuleEnforcer">
/// The concrete enforcer type deriving from this class (curiously recurring generic
/// pattern). Must have a public parameterless constructor.
/// </typeparam>
/// <typeparam name="TTarget">The domain object whose operations are enforced.</typeparam>
public abstract class DomainRuleEnforcer<TRuleEnforcer, TTarget>
    where TRuleEnforcer : DomainRuleEnforcer<TRuleEnforcer, TTarget>, new()
    where TTarget : IDomainObject
{
    /// <summary>
    /// Gets the domain object the rules are enforced on. It is current as of the moment
    /// the object's <c>RuleEnforcer</c> was read.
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
