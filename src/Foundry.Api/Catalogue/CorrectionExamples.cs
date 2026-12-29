namespace Foundry.Api.Catalogue;

/// <summary>
/// For each criterion of the grid, a piece of an OpenAPI contract, of an AsyncAPI one for the grid of the events, written from its root, that earns all its points: what a
/// correction looks like, and where it goes. Every one is the same small API, so that an agent copies the shape and never the names.
/// That of the agent card is a whole card, the file beside the contract. Each is a file of its own, named after its criterion in <c>CorrectionExamples</c>, embedded in the assembly.
/// </summary>
internal static class CorrectionExamples
{
    /// <summary>The example of this criterion; none for one this Foundry does not know.</summary>
    internal static string? Of(string criterion)
    {
        using var embedded = typeof(CorrectionExamples).Assembly.GetManifestResourceStream($"correction-examples/{criterion}");
        if (embedded is null)
        {
            return null;
        }

        using var text = new StreamReader(embedded);
        return text.ReadToEnd().TrimEnd();
    }
}
