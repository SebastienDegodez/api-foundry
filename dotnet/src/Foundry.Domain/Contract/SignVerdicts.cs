namespace Foundry.Domain.Contract;

/// <summary>The verdict of <c>diff.classifier v1</c> for a fact that is removed and for one that is added, in one flow (E1.14).</summary>
public sealed record SignVerdicts(ChangeVerdict Removed, ChangeVerdict Added)
{
    public ChangeVerdict Of(ChangeSign sign) => sign == ChangeSign.Removed ? Removed : Added;
}
