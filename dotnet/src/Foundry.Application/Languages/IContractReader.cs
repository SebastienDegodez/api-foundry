namespace Foundry.Application.Languages;

/// <summary>Port: reads a contract by its name.</summary>
public interface IContractReader
{
    ContractOutline Read(string contractName);
}
