using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>A condition of a dispatch rule on the values of a request (#626).</summary>
public interface IDispatchCondition
{
    T Accept<T>(IDispatchConditionVisitor<T> visitor);
}

/// <summary>What a visitor of a dispatch rule makes of each kind of condition.</summary>
public interface IDispatchConditionVisitor<out T>
{
    T OneOf(OneOfCondition condition);

    T Missing(MissingCondition condition);

    T All(AllCondition condition);
}

/// <summary>The value is one of the known texts: the text of a JSON string, else the JSON of the scalar.</summary>
public sealed record OneOfCondition(IDispatchValue Value, KnownValues Known) : IDispatchCondition
{
    public T Accept<T>(IDispatchConditionVisitor<T> visitor) => visitor.OneOf(this);
}

/// <summary>The request does not send the value.</summary>
public sealed record MissingCondition(IDispatchValue Value) : IDispatchCondition
{
    public T Accept<T>(IDispatchConditionVisitor<T> visitor) => visitor.Missing(this);
}

/// <summary>Every one of the conditions holds.</summary>
public sealed record AllCondition(ValueList<IDispatchCondition> Conditions) : IDispatchCondition
{
    public T Accept<T>(IDispatchConditionVisitor<T> visitor) => visitor.All(this);
}

/// <summary>The texts a value is compared with, in the order the examples gave them.</summary>
public sealed record KnownValues(ValueList<string> Texts)
{
    public bool Holds(string? text) => text is not null && Texts.Contains(text);
}
