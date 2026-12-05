namespace Foundry.Domain.Contract;

/// <summary>What a declared response says of its body, never the body itself (E1.9).</summary>
public enum ResponseBody
{
    None,
    WithoutExample,
    WithExample,
}
