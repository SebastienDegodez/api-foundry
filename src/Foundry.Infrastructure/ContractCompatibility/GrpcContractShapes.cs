using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.OpenApi;
using Foundry.Toolkit.Settings;
using Microsoft.Extensions.Configuration;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// Reads the shape of the contract of a gRPC service (anti-corruption layer) in the text of its <c>.proto</c> files
/// (<see cref="GrpcContractText"/>), never in the descriptor Microcks keeps: a pull request holds no descriptor, and two versions read
/// two ways would not be compared alike. The files a contract imports from Google are known without them. A service the
/// files no longer declare has no method left. A contract without a file
/// is one whose files nothing tells (<see cref="GrpcProposedContract"/>): it is refused. A contract that is too long, or whose shape would hold more facts than that of another one may, is refused as too large.
/// </summary>
internal sealed class GrpcContractShapes(long factLimit) : IContractShapes
{
    private const string Google = "google.protobuf";

    public GrpcContractShapes()
        : this(YamlContractShapes.FactLimit)
    {
    }

    /// <summary>The reader of the host, within the fact limit of the OpenAPI contracts.</summary>
    internal static GrpcContractShapes From(IConfiguration configuration) =>
        new(FoundrySettings.LargeNumber(configuration, YamlContractShapes.FactLimitSetting, YamlContractShapes.FactLimit));

    public ContractShape Shape(string content)
    {
        var contract = Read(content);
        if (content.Length > ReadingLimits.Characters)
        {
            throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);
        }

        if (contract.Files is [""])
        {
            throw new ContractNotReadableException();
        }

        IReadOnlyList<ProtoFile> files = [.. contract.Files.Select(ProtoFileReader.Of).Where(file => file.Package != Google)];
        var service = files.Where(file => file.Package == contract.Package).SelectMany(file => file.Services).FirstOrDefault(declared => declared.Name == contract.Service[(contract.Service.LastIndexOf('.') + 1)..]);
        var sheet = new ShapeSheet(ShapeBudget.OfEvents(content, factLimit));
        return new ContractShape(new ContractVersion(contract.Version), new ShapeFacts(service is null ? [] : new GrpcContractWalk(contract.Package, GrpcFileTypes.Of(files), sheet).Facts(service)));
    }

    /// <summary>The full name of the service and its version, known whatever its files say.</summary>
    public ContractNames Names(string content)
    {
        var contract = Read(content);
        return new ContractNames(contract.Service, []) { OfGrpc = true, Version = contract.Version };
    }

    private static GrpcContractText Read(string content) => GrpcContractText.Of(content) ?? throw new ContractNotReadableException();
}
