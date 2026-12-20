namespace Foundry.Infrastructure.Security;

/// <summary>
/// Where the keys that protect the browser session are kept (the session cookie and the sign-in it starts), in the storage
/// every replica shares, so that the cookie one replica gives opens every other one and outlives a restart. Synchronous:
/// the key ring of ASP.NET Core reads and writes its keys synchronously. Each key is an XML document under a name, kept
/// once and never rewritten.
/// </summary>
internal interface IBrowserSessionKeyStore
{
    /// <summary>Every key kept, as XML.</summary>
    IReadOnlyList<string> All();

    /// <summary>Keeps a key under its name; a name already kept keeps its first key.</summary>
    void Keep(string name, string xml);
}
