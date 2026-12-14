namespace Foundry.Application.Proposal.Published;

/// <summary>
/// Published record: the scenario a submitted item comes from, its reference
/// (<c>features/pastry.feature#commander-un-millefeuille</c>) and the origin of its link (<c>tag</c>, <c>reference</c>,
/// <c>pattern</c>) (E1.3).
/// </summary>
public sealed record ScenarioDraft(string Reference, string Link);
