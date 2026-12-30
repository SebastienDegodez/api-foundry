using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>The channels Contract governance publishes, translated field by field into the catalogue's own records.</summary>
internal static class PublishedChannels
{
    internal static CatalogueChannels Of(ContractChannels described) =>
        new(true, [.. described.Channels.Select(Channel)], [.. described.Servers.Select(Server)]);

    private static CatalogueChannel Channel(DescribedChannel channel) =>
        new(channel.Operation, Direction(channel.Direction), channel.Address, [.. channel.Parameters.Select(PublishedContractTexts.Field)], [.. channel.Messages.Select(Message)])
        {
            Description = channel.Description,
            Purpose = channel.Purpose,
            Servers = channel.Servers,
            Unresolved = channel.Unresolved,
            Access = Access(channel.Access),
            TooLarge = !channel.Readable,
        };

    private static string? Direction(ChannelDirection direction) => direction switch
    {
        ChannelDirection.Sends => "sends",
        ChannelDirection.Receives => "receives",
        _ => null,
    };

    private static CatalogueMessage Message(DescribedMessage message) => new(message.Name, Content(message.Payload))
    {
        Title = message.Title,
        Description = message.Description,
        ContentType = message.ContentType,
        Headers = message.Headers is { } headers ? Content(headers) : null,
        ExampleNames = message.ExampleNames.Count == 0 ? null : message.ExampleNames,
    };

    private static CatalogueContent Content(DescribedContent content) =>
        new(content.Readable, content.Type is { } type ? PublishedContractTexts.Type(type) : null, [.. content.Fields.Select(PublishedContractTexts.Field)]) { Format = content.Format };

    private static CatalogueServer Server(DescribedServer server) => new(server.Name, server.Address, server.Protocol)
    {
        Unresolved = server.Unresolved,
        Description = server.Description,
        Access = Access(server.Access),
    };

    private static CatalogueAccess? Access(DescribedAccess? access) => access is null ? null : new(access.Security, access.Optional);
}
