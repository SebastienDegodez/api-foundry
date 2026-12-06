namespace Foundry.Domain.Design;

/// <summary>
/// How an existing contract is updated to its traffic (E2.13): its documented operations only, the default, or the
/// observed operations it does not document added too.
/// </summary>
public enum ContractUpdateMode
{
    DocumentedOnly,
    AddNew,
}

/// <summary>The written form of a <see cref="ContractUpdateMode"/>.</summary>
public static class ContractUpdateModeExtensions
{
    /// <summary>The mode as written: <c>documented-only</c>.</summary>
    public static string Identifier(this ContractUpdateMode mode) => DesignCodes.Kebab(mode.ToString());

    /// <summary>Whether the operations the contract does not document are added.</summary>
    public static bool AddsOperations(this ContractUpdateMode mode) => mode == ContractUpdateMode.AddNew;
    /// <summary>The mode written so, none for any other text.</summary>
    public static ContractUpdateMode? Named(string identifier) =>
        Enum.GetValues<ContractUpdateMode>().Where(mode => mode.Identifier() == identifier).Select(mode => (ContractUpdateMode?)mode).FirstOrDefault();
}
