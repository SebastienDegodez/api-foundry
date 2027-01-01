using Foundry.Application.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>Adapter of <see cref="IUncommentedContracts"/>.</summary>
internal sealed class YamlUncommentedContracts : IUncommentedContracts
{
    public string WithoutComments(string content) => content;
}
