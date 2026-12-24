using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Command: an administrator of the instance withdraws a declared partner company, by a traced decision (FR-603): the company as
/// they read it, the identifier given by the entry point and their name.
/// </summary>
public sealed record WithdrawPartnerCompanyCommand(PartnerDeclarationId Id, PartnerCompanyRead Read, PartnerDecider By);
