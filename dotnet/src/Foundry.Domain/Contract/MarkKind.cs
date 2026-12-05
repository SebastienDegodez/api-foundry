namespace Foundry.Domain.Contract;

/// <summary>A thing a contract writes that a security rule reads (E1.18).</summary>
public enum MarkKind
{
    OpenSchema,
    UnboundedSchema,
    PlainHttpServer,
    UndescribedServer,
    InputName,
}
