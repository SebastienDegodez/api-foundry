namespace Foundry.Application.TeamSpace.Published;

/// <summary>Published record: one entry of a team space's memory journal (E4.2), the field and the value as text, whether it was discarded for good (else confirmed) and the proposal a confirmation was made in (empty for a discard).</summary>
public sealed record RememberedValue(string Field, string Value, bool Discarded, string Proposal);
