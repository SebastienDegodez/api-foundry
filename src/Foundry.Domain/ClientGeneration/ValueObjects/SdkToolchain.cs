namespace Foundry.Domain.ClientGeneration;

/// <summary>What an SDK repository generates its code with: its language, and the version of Kiota it pins in <c>.config/dotnet-tools.json</c> (EP-007).</summary>
public sealed record SdkToolchain(ClientLanguage Language, GeneratorVersion Generator);
