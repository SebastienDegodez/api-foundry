namespace Foundry.Infrastructure.Security;

/// <summary>
/// The keys of the browser session in the folder of the decisions every replica shares (file mode): one file
/// <c>.browser-session/keys/&lt;name&gt;.xml</c> per key, written beside it then moved in place, so that a replica never
/// reads half a key; a name already kept is never rewritten.
/// </summary>
internal sealed class FileBrowserSessionKeys(string decisionsDirectory) : IBrowserSessionKeyStore
{
    private readonly string folder = Path.Combine(decisionsDirectory, ".browser-session", "keys");

    public IReadOnlyList<string> All() => Directory.Exists(folder)
        ? [.. Directory.GetFiles(folder, "*.xml").Order(StringComparer.Ordinal).Select(File.ReadAllText)]
        : [];

    public void Keep(string name, string xml)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(xml);
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, Path.GetFileName(name) + ".xml");
        if (File.Exists(file))
        {
            return;
        }

        var written = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        File.WriteAllText(written, xml);
        try
        {
            File.Move(written, file, overwrite: false);
        }
        catch (IOException) when (File.Exists(file))
        {
            // Another replica kept the same name meanwhile: its key stays.
            File.Delete(written);
        }
    }
}
