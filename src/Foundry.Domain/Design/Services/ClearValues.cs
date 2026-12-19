using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Whether a call of the traffic shows, in clear, a value that may be personal data or a secret (§11 Données, NFR-02):
/// a value of its request or response body, or of a parameter of its request, not masked by its sender, that is shaped
/// as personal data (<see cref="PersonalValues"/>) and is not synthetic, shaped as a secret (<see cref="SecretShapes"/>),
/// or given to a field named as a credential (<c>password</c>, <c>card.cvv</c>); or a body Foundry cannot read whole.
/// The sender masks what it must; what it left in clear with such a shape never leaves Test design in a traffic sample.
/// </summary>
internal static class ClearValues
{
    internal static bool ShownIn(Example call)
    {
        var request = call.Request();
        var bodies = new[] { request.Body?.Json, call.Response().Payload?.Body?.Json }
            .OfType<string>().Where(body => body.Length > 0).ToList();
        if (bodies.Any(body => body.Length > BodyReader.Longest))
        {
            return true;
        }

        var values = bodies.SelectMany(BodyScalars.Of).ToList();
        request.Parameters.ForEach((name, value) =>
        {
            if (TrafficValue.Named(name, value.Text()) is { } named)
            {
                values.Add(named);
            }
        });
        return values.Any(Sensitive) || bodies.Any(SecretShapes.Shown);
    }

    private static bool Sensitive(TrafficValue value) =>
        !MaskedText.Masks(ExampleValue.OfText(value.Value))
        && (new CredentialName(value.Field).IsCredential()
            || SecretShapes.Shown(value.Value)
            || (PersonalValues.Holds(value.Value) && !SyntheticValues.Holds(value.Value)));
}
