using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>What the text of a query asks (E2.3): the operation it calls, the variable that gives each argument, and the fields of its answer.</summary>
public sealed record AskedGraphQl(AskedCall Call, AskedFields Fields);

/// <summary>The operation a query calls, and its arguments.</summary>
public sealed record AskedCall(OperationKey Operation, ValueList<AskedArgument> Arguments);

/// <summary>An argument and the variable the query takes its value from.</summary>
public sealed record AskedArgument(string Name, string Variable);

/// <summary>A field a query asks for, and those asked within it: none for a scalar.</summary>
public sealed record AnswerField(string Name, AskedFields Within);

/// <summary>A call of GraphQL observed in traffic: what its query asks, and the exchange that carried it.</summary>
public sealed record ObservedGraphQl(AskedGraphQl Asked, GraphQlRequest Request);
