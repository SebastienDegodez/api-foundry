using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Foundry.MigrationFixes;

/// <summary>Where a guide changes a call: a member of the object it sends, or a parameter of its query.</summary>
internal enum GuidedPlace
{
    Body,
    Query,
}

/// <summary>
/// What a migration guide does to its example call, read on the syntax trees of the call before and after: one member of the
/// object sent, or one parameter of the query, added or removed. A guide that changes anything else, or more, describes no
/// transformation Foundry knows how to make.
/// </summary>
internal sealed class GuideTransformation
{
    /// <summary>How many steps deep the tree of a call is read: more than any contract nests, and few enough for the stack of a compiler that reads it.</summary>
    private const int Deepest = 100;

    private const string BodyKey = "body";
    private const string QueryKey = "query";
    private const string Step = "/";
    private const string Parameters = "QueryParameters";

    private GuideTransformation(GuidedPlace place, string member, bool adds)
    {
        Place = place;
        Member = member;
        Adds = adds;
    }

    public GuidedPlace Place { get; }

    /// <summary>The member, as the client names it.</summary>
    public string Member { get; }

    /// <summary>Whether the call after has it, and the call before has not.</summary>
    public bool Adds { get; }

    /// <summary>The transformation between these two calls; none when they do not read as calls, or differ otherwise.</summary>
    public static GuideTransformation? Between(string before, string after)
    {
        if (Parts(before) is not { } old || Parts(after) is not { } made || old.Any(part => made.TryGetValue(part.Key, out var other) && other != part.Value))
        {
            return null;
        }
        var (removed, added) = (old.Keys.Except(made.Keys).ToList(), made.Keys.Except(old.Keys).ToList());
        return (removed.Count, added.Count) switch
        {
            (0, > 0) => Of(added, adds: true),
            ( > 0, 0) => Of(removed, adds: false),
            _ => null,
        };
    }

    /// <summary>The transformation of these parts of the call: the one the others are in.</summary>
    private static GuideTransformation? Of(List<string> parts, bool adds)
    {
        var top = parts.OrderBy(part => part.Length).First();
        var steps = top.Split(Step[0]);
        if (steps.Length < 2 || parts.Exists(part => part != top && !part.StartsWith(top + Step, StringComparison.Ordinal)))
        {
            return null;
        }
        return steps[0] switch
        {
            BodyKey => new GuideTransformation(GuidedPlace.Body, steps[steps.Length - 1], adds),
            QueryKey => new GuideTransformation(GuidedPlace.Query, steps[steps.Length - 1], adds),
            _ => null,
        };
    }

    /// <summary>
    /// What a call is made of: the method it calls, each member of the object it sends (<c>body/Billing/City</c>), each parameter
    /// of its query (<c>query/Since</c>), its other arguments; none when it is not one awaited call.
    /// </summary>
    private static Dictionary<string, string>? Parts(string code)
    {
        var statement = SyntaxFactory.ParseStatement(code);
        if (statement.ContainsDiagnostics || statement.FullSpan.Length != code.Length || IsDeeper(statement)
            || statement is not ExpressionStatementSyntax { Expression: AwaitExpressionSyntax { Expression: InvocationExpressionSyntax call } })
        {
            return null;
        }
        var parts = new Dictionary<string, string> { ["call"] = Written(call.Expression) };
        foreach (var argument in call.ArgumentList.Arguments)
        {
            if (!Read(argument, parts))
            {
                return null;
            }
        }
        return parts;
    }

    /// <summary>Whether the tree is deeper than what is read, found level by level: walking down a tree of any depth takes a stack of that depth.</summary>
    private static bool IsDeeper(SyntaxNode root)
    {
        List<SyntaxNode> level = [root];
        for (var depth = 0; depth < Deepest && level.Count > 0; depth++)
        {
            level = [.. level.SelectMany(node => node.ChildNodes())];
        }
        return level.Count > 0;
    }

    private static bool Read(ArgumentSyntax argument, Dictionary<string, string> parts) => argument.Expression switch
    {
        BaseObjectCreationExpressionSyntax sent => ReadObject(sent, BodyKey, parts),
        LambdaExpressionSyntax { Block: { } block } => block.Statements.All(statement => ReadParameter(statement, parts)),
        var other => Add(parts, "argument", Written(other)),
    };

    private static bool ReadObject(BaseObjectCreationExpressionSyntax sent, string key, Dictionary<string, string> parts) =>
        Add(parts, key, "{}") && (sent.Initializer?.Expressions ?? []).All(entry => entry is AssignmentExpressionSyntax { Left: IdentifierNameSyntax name } assigned
            ? ReadMember(assigned.Right, key + Step + name.Identifier.ValueText, parts)
            : Add(parts, key + Step + "[" + Written(entry) + "]", string.Empty));

    private static bool ReadMember(ExpressionSyntax value, string key, Dictionary<string, string> parts) =>
        value is BaseObjectCreationExpressionSyntax { ArgumentList.Arguments.Count: 0 } inner ? ReadObject(inner, key, parts) : Add(parts, key, Written(value));

    private static bool ReadParameter(StatementSyntax statement, Dictionary<string, string> parts) =>
        statement is ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax { Left: MemberAccessExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: Parameters } } parameter } assigned }
        && Add(parts, QueryKey + Step + parameter.Name.Identifier.ValueText, Written(assigned.Right));

    /// <summary>Adds this part; not twice: a call that gives one thing twice is not read.</summary>
    private static bool Add(Dictionary<string, string> parts, string key, string value)
    {
        if (parts.ContainsKey(key))
        {
            return key.Contains(Step + "[");
        }
        parts.Add(key, value);
        return true;
    }

    private static string Written(SyntaxNode node) => node.NormalizeWhitespace().ToFullString();
}
