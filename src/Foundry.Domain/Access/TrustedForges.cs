namespace Foundry.Domain.Access;

/// <summary>
/// The organisations of Azure DevOps whose pipelines Foundry trusts (EP-007): the decisions of the administrators of the instance, in the
/// order they were recorded. The last one about an identifier tells whether its organisation is trusted.
/// </summary>
public sealed class TrustedForges
{
    private readonly IReadOnlyList<ForgeTrustDecision> decisions;

    private TrustedForges(IEnumerable<ForgeTrustDecision> decisions)
    {
        this.decisions = [.. decisions];
    }

    /// <summary>What these decisions trust, in the order they were recorded.</summary>
    public static TrustedForges Of(IEnumerable<ForgeTrustDecision> decisions) => new(decisions);

    /// <summary>The declaration of each organisation trusted now, by name.</summary>
    public IReadOnlyList<ForgeTrustDecision> InForce() =>
    [
        .. decisions
            .GroupBy(decision => decision.Change.Organisation.Id)
            .Select(about => about.Last())
            .Where(last => last.Change.Step == ForgeTrustStep.Declaration)
            .OrderBy(last => last.Change.Organisation.Name.Value, StringComparer.OrdinalIgnoreCase),
    ];

    /// <summary>Every decision, the most recent first.</summary>
    public IReadOnlyList<ForgeTrustDecision> Journal() => [.. decisions.Reverse()];

    /// <summary>
    /// The decision that declares this organisation; refused with <see cref="ForgeOrganisationAlreadyDeclaredException"/> when its
    /// identifier is declared, whatever the name, and with <see cref="ForgeOrganisationNameTakenException"/> when its name is another one's.
    /// </summary>
    public ForgeTrustDecision Declare(ForgeOrganisation organisation, RoleTrace trace)
    {
        if (Declared(organisation.Id) is { } known)
        {
            throw new ForgeOrganisationAlreadyDeclaredException(known.Name);
        }

        RequireOwnName(organisation.Name);
        return new ForgeTrustDecision(new ForgeTrustChange(ForgeTrustStep.Declaration, organisation), trace);
    }

    /// <summary>The decision that withdraws the organisation of this identifier; refused with <see cref="ForgeOrganisationNotDeclaredException"/> when none is declared.</summary>
    public ForgeTrustDecision Withdraw(ForgeOrganisationId id, RoleTrace trace) =>
        new(new ForgeTrustChange(ForgeTrustStep.Withdrawal, Declared(id) ?? throw new ForgeOrganisationNotDeclaredException()), trace);

    private ForgeOrganisation? Declared(ForgeOrganisationId id) => Organisations().FirstOrDefault(organisation => organisation.Id == id);

    private void RequireOwnName(ForgeOrganisationName name)
    {
        if (Organisations().FirstOrDefault(organisation => organisation.Name.IsSameAs(name)) is { } holder)
        {
            throw new ForgeOrganisationNameTakenException(holder);
        }
    }

    private IEnumerable<ForgeOrganisation> Organisations() => InForce().Select(declaration => declaration.Change.Organisation);
}
