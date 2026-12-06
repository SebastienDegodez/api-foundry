using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>The checks of E1.10 a verdict holds, one line each, as the delivery preview prints them; a check the command line has no words for is named by its code.</summary>
internal sealed class CheckLines(MessageBundle messages, TextWriter output)
{
    public void Print(JsonTree verdict) =>
        verdict.Path("checks").Elements().ToList().ForEach(check => output.Write(
            messages.Text("check.line", messages.TextOr("check." + check.Path("check").AsText(), check.Path("check").AsText()), messages.Required("outcome." + PlainText.LowerCaseRoot(check.Path("outcome").AsText()))) + "\n"));
}
