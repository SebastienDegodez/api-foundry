namespace Foundry.Domain.Design;

/// <summary>
/// A value of a request a dispatch rule reads (#626): a value of its body, a path or query parameter, a header. Each
/// visitor of the rule (the emitters, the evaluator, the describer) says what it makes of each kind.
/// </summary>
public interface IDispatchValue
{
    T Accept<T>(IDispatchValueVisitor<T> visitor);
}

/// <summary>What a visitor of a dispatch rule makes of each kind of request value.</summary>
public interface IDispatchValueVisitor<out T>
{
    T Body(BodyValue value);

    T Path(PathValue value);

    T Query(QueryValue value);

    T Header(HeaderValue value);
}

/// <summary>The value of the request body at a JSON pointer: <c>/amount</c>, or the whole body for the empty pointer.</summary>
public sealed record BodyValue(string Location) : IDispatchValue
{
    public T Accept<T>(IDispatchValueVisitor<T> visitor) => visitor.Body(this);
}

/// <summary>The value of a path parameter: <c>contractId</c> in <c>/contracts/{contractId}</c>.</summary>
public sealed record PathValue(string Name) : IDispatchValue
{
    public T Accept<T>(IDispatchValueVisitor<T> visitor) => visitor.Path(this);
}

/// <summary>The value of a query parameter.</summary>
public sealed record QueryValue(string Name) : IDispatchValue
{
    public T Accept<T>(IDispatchValueVisitor<T> visitor) => visitor.Query(this);
}

/// <summary>The value of a header, its name in any case.</summary>
public sealed record HeaderValue(string Name) : IDispatchValue
{
    public T Accept<T>(IDispatchValueVisitor<T> visitor) => visitor.Header(this);
}
