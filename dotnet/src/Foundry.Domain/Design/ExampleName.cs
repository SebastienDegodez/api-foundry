namespace Foundry.Domain.Design;

/// <summary>
/// The name of an example within its operation, prefixed by what produced it: <c>nominal</c>, <c>declared-error-404</c>,
/// <c>negative-format-customer.email</c>, or <c>&lt;algorithm&gt; &lt;field&gt; &lt;case&gt;</c> such as
/// <c>boundary.values price 0.00</c>; it also carries the technique in the APIExamples file.
/// </summary>
public sealed record ExampleName(string Value)
{
    internal static ExampleName Of(ExampleLabel label) => new(label.Prefix());

    /// <summary>The label's prefix and a suffix: <c>declared-error-404</c>.</summary>
    internal static ExampleName Of(ExampleLabel label, string suffix) => new(label.Prefix() + "-" + suffix);

    internal static ExampleName Of(ExampleLabel label, FieldPath field, string caseName) =>
        new(label.Prefix() + " " + field.Text() + " " + caseName);
}
