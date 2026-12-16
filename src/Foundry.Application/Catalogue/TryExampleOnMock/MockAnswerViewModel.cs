namespace Foundry.Application.Catalogue;

/// <summary>
/// The answer of the mock to a trial, as the page shows it (FR-105, EP-001-S08): its status, its media type (none when the
/// mock gives none) and its body as text, as the mock sent them, whatever the status; Foundry makes none of it up.
/// </summary>
public sealed record MockAnswerViewModel(int Status, string? MediaType, string Body);
