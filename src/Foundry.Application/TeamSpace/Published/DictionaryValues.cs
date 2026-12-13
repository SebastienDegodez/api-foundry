using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>Published record: one dictionary of the team space, its file name, the field it targets and its values as text, in file order (E1.1).</summary>
public sealed record DictionaryValues(string Name, string Field, ValueList<string> Values);
