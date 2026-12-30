using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The page of a method of a gRPC service as the last pass kept it: what Foundry could read of it, and its detail, none unless it is read.
/// </summary>
public sealed record GrpcMethodViewModel(ApiIdentity Api, string Method, GrpcReading Reading, GrpcMethodDetailViewModel? Detail)
{
    /// <summary>The address of the method in the console of Microcks; none when Foundry knows none.</summary>
    public string? MicrocksUrl { get; init; }

    /// <summary>Its examples and what its mock answers; none when the last pass kept nothing of them.</summary>
    public GrpcMockViewModel? Mock { get; init; }

    /// <summary>Where the mock answers; none when the administrator did not give it, for Microcks tells it nobody.</summary>
    public GrpcMockAddressViewModel? MockAddress { get; init; }

    /// <summary>The same page with this mock: the call written from the contract keeps its command unless the mock has nothing to answer.</summary>
    internal GrpcMethodViewModel With(GrpcMockViewModel? mock) => this with
    {
        Mock = mock,
        Detail = Detail is { Call: { } call } && mock?.Answers() is false ? Detail with { Call = call with { Command = null } } : Detail,
    };

    internal static GrpcMethodViewModel Of(ApiIdentity api, string name, CatalogueGrpc? kept, GrpcMockAddress? mock)
    {
        if (GrpcReadings.Of(kept) is not GrpcReading.Read and var unread)
        {
            return new(api, name, unread, null);
        }

        if (kept!.Method(name) is not { } method)
        {
            return new(api, name, GrpcReading.Undescribed, null);
        }

        var types = new GrpcTypesInPage(new GrpcServiceName(api.Name.Value), kept.Types());
        var page = GrpcPage.Of(types.Types, method.Exchange);
        return page.Fits(types.Types)
            ? new(api, name, GrpcReading.Read, GrpcMethodDetailViewModel.Of(types, method, page, mock) with { MissingFiles = kept.MissingFiles ?? [] })
            : new(api, name, GrpcReading.TooLarge, null);
    }
}

/// <summary>The types of a contract, and the service whose page names them.</summary>
internal sealed record GrpcTypesInPage(GrpcServiceName Service, GrpcTypes Types);

/// <summary>
/// What a method of a gRPC service is: what its contract says of it, the messages that go each way, the enumerations their fields name, what
/// the mock does of its streams, and the call to copy, none when an example of its message cannot be written.
/// </summary>
public sealed record GrpcMethodDetailViewModel(
    string? Description, bool Deprecated, GrpcFlowViewModel Sent, GrpcFlowViewModel Received, GrpcServing Mock, GrpcCallViewModel? Call)
{
    public IReadOnlyList<GrpcEnumerationViewModel> Enumerations { get; init; } = [];

    /// <summary>The files the contract imports that Microcks does not hold: the types they give cannot be described.</summary>
    public IReadOnlyList<string> MissingFiles { get; init; } = [];

    internal static GrpcMethodDetailViewModel Of(GrpcTypesInPage types, GrpcMethod method, GrpcPage page, GrpcMockAddress? mock) => new(
        method.Naming.Words.Description,
        method.Naming.Words.Deprecated,
        GrpcFlowViewModel.Of(types, method.Exchange.Sent, page.Sent),
        GrpcFlowViewModel.Of(types, method.Exchange.Received, page.Received),
        method.Exchange.Serving(),
        GrpcCall.Of(types.Types, types.Service, method) is { } call ? new GrpcCallViewModel(call.Message(), call.CommandTo(mock)) : null)
    {
        Enumerations = [.. page.Enumerations(types.Types).Select(enumeration => GrpcEnumerationViewModel.Of(types.Service, enumeration))],
    };
}

/// <summary>The call of a method: the example of its message as JSON, and the <c>grpcurl</c> command that sends it to the mock, none when the mock has nothing to answer.</summary>
public sealed record GrpcCallViewModel(string Message, string? Command);

/// <summary>What Foundry knows of the type of a field.</summary>
public enum GrpcTypeKind
{
    /// <summary>A scalar (<c>string</c>).</summary>
    Scalar,

    /// <summary>A message of the contract.</summary>
    Message,

    /// <summary>An enumeration of the contract.</summary>
    Enumeration,

    /// <summary>A type Google gives every contract (<c>google.protobuf.Timestamp</c>).</summary>
    WellKnown,

    /// <summary>A type of a file Microcks does not hold.</summary>
    Missing,
}

/// <summary>
/// What goes one way: the type of its message as the file of the service writes it, what Foundry knows of it, whether the messages come in a
/// stream, each message to read, that of the method first, and how many Foundry left out.
/// </summary>
public sealed record GrpcFlowViewModel(string Type, GrpcTypeKind Kind, bool Streamed, IReadOnlyList<GrpcMessageViewModel> Messages, int LeftOut)
{
    internal static GrpcFlowViewModel Of(GrpcTypesInPage types, GrpcFlow flow, GrpcMessages messages) => new(
        types.Service.Shown(flow.Type), KindOf(types.Types, flow.Type), flow.Streamed, [.. messages.Shown.Select(message => GrpcMessageViewModel.Of(types, message))], messages.LeftOut);

    internal static GrpcTypeKind KindOf(GrpcTypes types, string type) => type switch
    {
        _ when GrpcScalar.Is(type) => GrpcTypeKind.Scalar,
        _ when GrpcWellKnown.Is(type) => GrpcTypeKind.WellKnown,
        _ when types.Enumeration(type) is not null => GrpcTypeKind.Enumeration,
        _ when types.Knows(type) => GrpcTypeKind.Message,
        _ => GrpcTypeKind.Missing,
    };
}

/// <summary>A message: its name, what the contract says of it, its fields, how many Foundry left out, and the numbers and the names it keeps for none.</summary>
public sealed record GrpcMessageViewModel(
    string Name, string? Description, bool Deprecated, IReadOnlyList<GrpcFieldViewModel> Fields, int LeftOut, IReadOnlyList<string> Reserved)
{
    internal static GrpcMessageViewModel Of(GrpcTypesInPage types, GrpcMessage message) => new(
        types.Service.Shown(message.Name()),
        message.Naming.Words.Description,
        message.Naming.Words.Deprecated,
        [.. message.Members.Shown().Select(field => GrpcFieldViewModel.Of(types, field))],
        message.Members.LeftOut(),
        message.Members.Reserved);
}

/// <summary>
/// A field: its number, its name, its type as the file of the service writes it, what Foundry knows of this type, how many times the message
/// gives it, the type of the keys of a map, the exclusive choice it is part of, and what the contract says of it.
/// </summary>
public sealed record GrpcFieldViewModel(int Number, string Name, string Type, GrpcTypeKind Kind, GrpcLabel Label, string? Key, string? Choice, string? Description, bool Deprecated)
{
    internal static GrpcFieldViewModel Of(GrpcTypesInPage types, GrpcField field)
    {
        var occurrence = field.Occurrence();
        return new(
            field.Slot.Number,
            field.Naming.Name,
            types.Service.Shown(field.Type()),
            GrpcFlowViewModel.KindOf(types.Types, field.Type()),
            occurrence.Label,
            occurrence.Label == GrpcLabel.Map ? occurrence.Of : null,
            occurrence.Choice(),
            field.Naming.Words.Description,
            field.Naming.Words.Deprecated);
    }
}

/// <summary>An enumeration a field names: its name, what the contract says of it, and its values.</summary>
public sealed record GrpcEnumerationViewModel(string Name, string? Description, bool Deprecated, IReadOnlyList<GrpcValueViewModel> Values)
{
    internal static GrpcEnumerationViewModel Of(GrpcServiceName service, GrpcEnumeration enumeration) => new(
        service.Shown(enumeration.Name()),
        enumeration.Naming.Words.Description,
        enumeration.Naming.Words.Deprecated,
        [.. enumeration.Values.Select(value => new GrpcValueViewModel(value.Number, value.Naming.Name, value.Naming.Words.Description, value.Naming.Words.Deprecated))]);
}

/// <summary>A value of an enumeration: its number, its name, and what the contract says of it.</summary>
public sealed record GrpcValueViewModel(int Number, string Name, string? Description, bool Deprecated);
