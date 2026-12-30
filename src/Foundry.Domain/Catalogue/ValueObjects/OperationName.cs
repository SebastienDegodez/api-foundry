using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// An operation of a comparison (FR-301): its verb and path (<c>POST /refunds</c>), as <c>diff.classifier v1</c> names
/// it, and its <c>operationId</c> (<c>refunds.create</c>) when a contract gives one; one side of a channel of an Events API.
/// </summary>
public sealed record OperationName(OperationKey Key, OperationId? Identifier)
{
    /// <summary>Its <c>operationId</c>, or its verb and path when it has none.</summary>
    public string Shown() => Identifier?.Text ?? Key.Value;

    /// <summary>Whether a person or a contract calls it so: by its key, or by one of its names.</summary>
    internal bool Is(string name) => Key.Value == name || Identifier?.Names(name) is true;

    /// <summary>Whether a call of it writes: every verb but <c>GET</c> and <c>HEAD</c>, a search the contract declares in <c>POST</c> included (FR-506).</summary>
    public bool Writes() => Verb() is not ("GET" or "HEAD");

    /// <summary>Its verb: <c>POST</c>.</summary>
    internal string Verb() => Key.Value.Split(' ', 2)[0];
}
