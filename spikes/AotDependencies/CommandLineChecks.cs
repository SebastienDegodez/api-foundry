using System.CommandLine;

namespace AotDependencies;

internal static class CommandLineChecks
{
    public static Task Parse()
    {
        var contract = new Option<string>("--contract");
        var check = new Command("check") { contract };
        var rootCommand = new RootCommand("foundry") { check };
        var result = rootCommand.Parse(["check", "--contract", "openapi.yaml"]);
        Assert.That(result.Errors.Count == 0, "parse errors");
        Assert.That(result.CommandResult.Command.Name == "check", "wrong command");
        Assert.That(result.GetValue(contract) == "openapi.yaml", "wrong option value");
        return Task.CompletedTask;
    }
}
