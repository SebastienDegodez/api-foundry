namespace Foundry.Domain.Design;

/// <summary>
/// <c>DoubleStream.sum()</c> of the JDK: a compensated (Kahan) sum, the low-order bits kept apart and subtracted at the
/// end, so that a sum Java writes as exactly <c>4.0</c> is not <c>3.9999999999999996</c> here.
/// </summary>
internal static class JavaDoubleSum
{
    internal static double Of(IEnumerable<double> values)
    {
        double sum = 0;
        double compensation = 0;
        double simple = 0;
        foreach (var value in values)
        {
            var corrected = value - compensation;
            var velvel = sum + corrected;
            compensation = (velvel - sum) - corrected;
            sum = velvel;
            simple += value;
        }

        var total = sum - compensation;
        return double.IsNaN(total) && double.IsInfinity(simple) ? simple : total;
    }
}
