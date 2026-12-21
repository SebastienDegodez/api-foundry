namespace Foundry.Api.Shared;

/// <summary>
/// The operation a segment of an address names. An operation without operationId is named by its verb and path
/// (« GET /refunds »), its « / » escaped in the segment: the server leaves the « %2F » of a segment as it came, read back here.
/// </summary>
internal static class OperationSegment
{
    public static string Of(string segment) => segment.Replace("%2F", "/", StringComparison.OrdinalIgnoreCase);
}
