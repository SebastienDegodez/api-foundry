using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// One call read against the operation it matched (E2.9), in this order: its status, its path and query values, its
/// request body, then for a status the operation declares the names of its response headers and its response body. Only
/// what the call carries is judged (E2.10); a header, query or path value never leaves the comparison, only its name. A
/// query parameter the operation does not declare is the coverage's (E2.18).
/// </summary>
internal sealed class CallComparison
{
    internal const int MostNames = 64;

    private readonly OperationSpecification specification;
    private readonly OperationMatch match;

    internal CallComparison(OperationSpecification specification, OperationMatch match)
    {
        this.specification = specification;
        this.match = match;
    }

    /// <summary>What the call shows, at most one finding of each divergence.</summary>
    internal CallFindings Compare(ObservedCall call, CallTrail trail)
    {
        var findings = new CallFindings();
        string status = call.Status();
        var answering = specification.Responses.Answering(status);
        if (answering is null)
        {
            findings.Found(
                DivergenceKey.Named(status, DivergenceLocation.Status, string.Empty, DivergenceRule.StatusNotDeclared),
                FindingDetail.None());
        }

        ParameterValues(call.Request.Input.QueryParameters(), findings);
        Body(DivergencePlace.Request, specification.Request.Body, call.Request.Input.Body, findings);
        if (answering is null)
        {
            return findings;
        }

        findings.Judge(status);
        Headers(status, answering, trail.Headers, findings);
        Body(status, answering.Content()?.Body.Schema, call.Response.Body, findings);
        return findings;
    }

    /// <summary>Each path or query value outside its declared schema; its value withheld.</summary>
    private void ParameterValues(OrderedDictionary<string, ExampleValue> query, CallFindings findings)
    {
        foreach (string name in specification.Request.Parameters.Names())
        {
            ParameterValue(name, query, findings);
        }
    }

    private void ParameterValue(string name, OrderedDictionary<string, ExampleValue> query, CallFindings findings)
    {
        var schema = specification.Request.Parameters.Schema(name)!;
        var path = match.Values.Value(name) is { } text ? ExampleValue.OfText(text) : null;
        var location = path is null ? DivergenceLocation.Query : DivergenceLocation.Path;
        var value = path ?? query.GetValueOrDefault(name);
        if (value is null || FieldPartition.OutsideTextRule(schema, value) is not { } rule)
        {
            return;
        }

        findings.Found(
            DivergenceKey.Named(DivergencePlace.Request, location, name, rule),
            FindingDetail.Valued(new DeclaredField(false, schema), NamedValue.Withheld()));
    }

    private void Headers(string status, ResponseSpecification response, ValueList<string> names, CallFindings findings)
    {
        findings.Unnamed(Math.Max(0, names.Count - MostNames));
        var undeclared = names.Take(MostNames)
            .Where(name => !HttpHeaders.IsStandard(name))
            .Where(name => Listed(name, findings))
            .Where(name => !specification.Responses.DeclaresHeader(response, name));
        foreach (string name in undeclared)
        {
            findings.Found(
                DivergenceKey.Named(status, DivergenceLocation.Header, name, DivergenceRule.HeaderNotDeclared),
                FindingDetail.None());
        }
    }

    /// <summary>
    /// A body walked along its declared object schema, when it is a JSON object: a body of another media type reads as one
    /// JSON string (<see cref="ObservedBody"/>), never judged. What the walk finds is kept only when the whole body is read;
    /// a body Foundry does not read marks the call unread, and what the call shows besides its body is kept.
    /// </summary>
    private static void Body(string part, SchemaSpecification? schema, ObservedBody? observed, CallFindings findings)
    {
        if (schema is null || observed is null || !BodyComparison.DeclaresObject(schema))
        {
            return;
        }

        var read = new CallFindings();
        try
        {
            Walk(part, schema, observed, read);
        }
        catch (UnreadableBodyException)
        {
            findings.Unread();
            return;
        }

        findings.Keep(read);
    }

    private static void Walk(string part, SchemaSpecification schema, ObservedBody observed, CallFindings read)
    {
        if (ObservedObject.Read(observed.Value()) is { } body)
        {
            new BodyComparison(part, read).Walk(FieldPath.Root(), schema, body);
        }
    }

    private static bool Listed(string name, CallFindings findings)
    {
        if (ObservedName.Listable(name))
        {
            return true;
        }

        findings.Unnamed(1);
        return false;
    }
}
