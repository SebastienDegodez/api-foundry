namespace Foundry.Application.Catalogue;

/// <summary>The answer the mock gave to the trial of an example (FR-105, EP-001-S08): its status, its media type and its body as text, as it is.</summary>
public sealed record MockAnswerViewModel(int Status, string MediaType, string Body);
