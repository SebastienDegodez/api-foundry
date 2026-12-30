namespace Foundry.Application.Design.Published;

/// <summary>Published language: how Microcks serves an imported API (FR-101), as its service type tells.</summary>
public enum PublishedApiProtocol
{
    Rest,
    Events,
    GraphQl,
    Grpc,
}
