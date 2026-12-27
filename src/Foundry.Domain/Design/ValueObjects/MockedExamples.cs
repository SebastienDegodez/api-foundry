using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The examples of an operation the mock holds, and those left out of it: the negatives of the headers the examples in place do
/// not send, kept out of the files and of the rule, since the mock would serve them to a request that sends the header (#965).
/// </summary>
public sealed record MockedExamples(ValueList<Example> Held, ValueList<Example> LeftOut);
