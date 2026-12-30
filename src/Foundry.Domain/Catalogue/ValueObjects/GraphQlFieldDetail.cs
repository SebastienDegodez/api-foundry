using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>What completes a field of a GraphQL schema: the arguments it takes, none for an argument or a field of an input type, and what the schema says of it.</summary>
public sealed record GraphQlFieldDetail(ValueList<GraphQlField> Arguments, GraphQlMeaning Meaning);
