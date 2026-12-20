using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Command: a person of the owner team of an API opens it to a named partner company, or closes it again, by a traced
/// decision (FR-601, P6.1, Q1); the teams of the person read by the use case, their name and the identifier given by the
/// entry point.
/// </summary>
public sealed record DecidePartnerOpeningCommand(PartnerDecisionId Id, PartnerMove Move, PartnerDecider By);
