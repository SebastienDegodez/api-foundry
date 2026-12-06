using Xunit.Sdk;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>
/// Assertions with a diagnostic message: xunit's own comparison, the message put in front of what it reports.
/// </summary>
internal static class Expectations
{
    internal static void Equal<T>(T expected, T actual, string message)
    {
        try
        {
            Assert.Equal(expected, actual);
        }
        catch (XunitException failure)
        {
            throw new XunitException(message + Environment.NewLine + failure.Message, failure);
        }
    }
}
