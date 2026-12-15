namespace Foundry.Infrastructure.Ai;

/// <summary>The settings of <see cref="OpenAiCompatibleEngine"/>.</summary>
/// <param name="Url">The base URL of the endpoint (<c>foundry.ai.openai.url</c>).</param>
/// <param name="Model">The model asked (<c>foundry.ai.openai.model</c>).</param>
/// <param name="KeyFile">The file holding the key, if the endpoint needs one (<c>foundry.ai.openai.key-path</c>).</param>
/// <param name="Timeout">How long a call, its body included, may take.</param>
/// <param name="ConcurrentCalls">How many calls run at once, at least one.</param>
internal sealed record OpenAiEngineOptions(Uri Url, string? Model, string? KeyFile, TimeSpan Timeout, int ConcurrentCalls);
