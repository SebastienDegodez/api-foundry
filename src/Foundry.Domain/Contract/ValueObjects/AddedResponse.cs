using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>A response a correction adds to an operation (E1.9): its status and its description, <c>400</c> « Bad request ».</summary>
public sealed record AddedResponse
{
    /// <summary>The reason given when a response lacks its status or its description.</summary>
    public const string NeedsStatusAndDescription = "response-needs-status-and-description";

    public AddedResponse(string status, string description)
    {
        Status = string.IsNullOrWhiteSpace(status) || string.IsNullOrWhiteSpace(description)
            ? throw new ArgumentException(NeedsStatusAndDescription, nameof(status))
            : status;
        Description = description;
    }

    /// <summary>The client error response an operation without any gains.</summary>
    public static AddedResponse BadRequest => new("400", "Bad request");

    public string Status { get; }

    public string Description { get; }
}
