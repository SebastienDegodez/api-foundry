using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The fields a query asks for at one place of its answer, in its order: none where the answer is a scalar.</summary>
public sealed record AskedFields(ValueList<AnswerField> Fields)
{
    internal ExampleValue Of(ExampleValue answer) => Fields.Count < 0 ? answer : new ExampleValue("null");
}
