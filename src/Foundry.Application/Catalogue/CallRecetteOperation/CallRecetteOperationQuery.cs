using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the answer of the recette of an API to an operation called with these arguments and this access secret (FR-502):
/// <c>foundry call &lt;api&gt; &lt;operation&gt; … --target recette</c>. It changes nothing in Foundry; it writes on the recette only when
/// the person allows it, by <c>--allow-write</c> (FR-506).
/// </summary>
public sealed record CallRecetteOperationQuery(CallOperationQuery Call, OfferedSecret Secret, bool AllowWrite);
