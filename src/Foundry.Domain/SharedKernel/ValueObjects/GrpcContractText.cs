namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The contract of a gRPC service as one text: the full name of the service (<c>acme.payments.v1.RefundService</c>), then its <c>.proto</c>
/// files, that of the service first. A contract of several files is so read, compared and identified as that of another API, which is one
/// file. Shared kernel: the catalogue writes it from what Microcks holds, Contract governance reads it. What sets the files apart is a
/// character no <c>.proto</c> file may hold.
/// </summary>
public sealed record GrpcContractText(string Service, ValueList<string> Files)
{
    private const char Apart = '\u001E';

    /// <summary>A package of so many names at most is no version: Microcks then takes the whole of it for the version.</summary>
    private const int NamesWithoutVersion = 2;

    /// <summary>The package of the service, empty when it has none.</summary>
    public string Package => Service[..Math.Max(Service.LastIndexOf('.'), 0)];

    /// <summary>The version of the service, as Microcks numbers it: the last name of its package (<c>v1</c>), the whole package when it is short.</summary>
    public string Version => Package.Count(character => character == '.') < NamesWithoutVersion ? Package : Package[(Package.LastIndexOf('.') + 1)..];

    public string Text() => Apart + Service + Apart + string.Join(Apart, Files);

    /// <summary>The contract this text writes; none when it is that of another kind of API.</summary>
    public static GrpcContractText? Of(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.StartsWith(Apart) && text.Split(Apart) is ["", var service, .. var files] ? new GrpcContractText(service, [.. files]) : null;
    }
}
