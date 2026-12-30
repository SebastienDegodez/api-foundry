using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// A place of a contract <c>diff.classifier v1</c> did not compare, and why: a content in a language it does not read (<c>format</c>,
/// <c>Avro</c>), a part another file holds (<c>elsewhere</c>), a channel without direction (<c>unsaid</c>).
/// </summary>
public sealed record UncomparedPlace(OperationKey Operation, ChangeSite Site);
