using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the answer of the recette of an API to an operation called with these arguments and this access secret (FR-502):
/// <c>foundry call &lt;api&gt; &lt;operation&gt; … --target recette</c>. It changes nothing in Foundry, and only reads on the recette.
/// </summary>
public sealed record CallRecetteOperationQuery(CallOperationQuery Call, RecetteSecret Secret);
