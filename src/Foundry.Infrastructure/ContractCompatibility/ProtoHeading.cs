namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// What one <c>.proto</c> file names, whatever the rest of it says: its package, the files it imports, the services and the types it declares
/// outside of any other one. A file <see cref="ProtoFileReader"/> refuses still tells so whose contract it changes.
/// </summary>
internal sealed record ProtoHeading(string Package, IReadOnlyList<string> Imports, IReadOnlyList<string> Services, IReadOnlyList<string> Types)
{
    /// <summary>What it declares: two files that declare the same name of the same package are two versions of one file.</summary>
    internal bool Replaces(ProtoHeading other) => Package == other.Package && Services.Concat(Types).Intersect(other.Services.Concat(other.Types), StringComparer.Ordinal).Any();

    internal static ProtoHeading Of(string text)
    {
        var tokens = new ProtoTokens(text);
        var (package, imports, services, types) = (string.Empty, new List<string>(), new List<string>(), new List<string>());
        List<ProtoToken> statement = [];
        var depth = 0;
        for (var token = tokens.Next(); token.Word is not ProtoWord.End; token = tokens.Next())
        {
            if (depth == 0 && (token.Is(';') || token.Is('{')))
            {
                package = Read(statement, imports, services, types) ?? package;
                statement.Clear();
            }
            else if (depth == 0 && statement.Count < 3)
            {
                statement.Add(token);
            }

            depth = Math.Max(0, depth + (token.Is('{') ? 1 : token.Is('}') ? -1 : 0));
            if (depth == 0 && token.Is('}'))
            {
                statement.Clear();
            }
        }

        return new ProtoHeading(package, imports, services, types);
    }

    /// <summary>Keeps what the start of a statement names; gives the package when it is what it names.</summary>
    private static string? Read(List<ProtoToken> statement, List<string> imports, List<string> services, List<string> types)
    {
        switch (statement)
        {
            case [{ Text: "package" }, { Word: ProtoWord.Name } package]:
                return package.Text;
            case [{ Text: "service" }, { Word: ProtoWord.Name } service]:
                services.Add(GrpcDeclaredTypes.Checked(service.Text));
                break;
            case [{ Text: "message" or "enum" }, { Word: ProtoWord.Name } type]:
                types.Add(type.Text);
                break;
            case [{ Text: "import" }, .., { Word: ProtoWord.Quoted } file]:
                imports.Add(file.Text);
                break;
        }

        return null;
    }
}
