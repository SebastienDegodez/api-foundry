using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Command: an administrator of the instance changes a declared partner company, its name, the address of its portal, its issuer
/// or its administrator, by a traced decision (FR-603): the company as they read it, what its form now holds, the identifier
/// given by the entry point and their name.
/// </summary>
public sealed record ChangePartnerCompanyCommand(PartnerDeclarationId Id, PartnerCompanyRead Read, PartnerCompanyForm Form, PartnerDecider By);

/// <summary>
/// A partner company as an administrator read it before deciding: its slug, and the last decision made about it then
/// (<see cref="PartnerCompanyViewModel.Revision"/>). A decision made since refuses theirs.
/// </summary>
public sealed record PartnerCompanyRead(string Company, string? Revision);

/// <summary>What the form of a partner company holds: its name, the address of its portal, and how its people sign in.</summary>
public sealed record PartnerCompanyForm(string? Name, PortalAddress Address, PartnerFederation Federation);
