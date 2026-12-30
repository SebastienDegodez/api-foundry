namespace Foundry.Domain.Design;

/// <summary>
/// A dispatch rule as Microcks reads it: declarative for a single criterion, a script otherwise. Microcks writes the function around the script
/// of a REST operation, not around the one of a gRPC method, which is then a whole function (<paramref name="IsFunction"/>).
/// </summary>
public sealed record WrittenRule(DispatchRule Rule, bool IsFunction)
{
    public MicrocksDispatcher Dispatcher() => DeclarativeEmitter.Emit(Rule) ?? Script(JsEmitter.Emit(Rule));

    private MicrocksDispatcher Script(MicrocksDispatcher body) => IsFunction ? body with { Rules = "function process() {\n" + body.Rules + "\n}" } : body;
}
