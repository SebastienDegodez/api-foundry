namespace Foundry.Domain.Design;

/// <summary>What an example exchanges: its request and its response.</summary>
public sealed record ExampleExchange(ExampleRequest Request, ExampleResponse Response)
{
    /// <summary>The characters of its parameters, its headers and its bodies.</summary>
    internal long Characters() => Request.Parameters.Characters() + (Request.Body?.Json.Length ?? 0) + (Response.Payload?.Body?.Json.Length ?? 0);
}
