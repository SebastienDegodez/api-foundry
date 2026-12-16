namespace Foundry.Application.Catalogue;

/// <summary>The answer of the mock to a trial, as it is (FR-105, EP-001-S08): its status, whatever it is, its media type when it gives one, and its body as text, unchanged.</summary>
public sealed record MockAnswerViewModel(int Status, string? MediaType, string Body);
