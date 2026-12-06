using System.Text;

namespace Foundry.Api.Proposals;

/// <summary>
/// An enumeration value as the Java API writes it: <see cref="Lower"/> its constant in lower case
/// (<c>AutomaticallyAccepted</c> is <c>automatically_accepted</c>), <see cref="Upper"/> its constant itself
/// (<c>BREAKING</c>).
/// </summary>
internal static class EnumText
{
    public static string Lower<T>(T value) where T : struct, Enum => Constant(value.ToString()).ToLowerInvariant();

    public static string Upper<T>(T value) where T : struct, Enum => Constant(value.ToString());

    /// <summary>The Java name in lower case, its underscores as hyphens: <c>PREVIOUS_SEGMENT</c> → <c>previous-segment</c>.</summary>
    public static string Kebab<T>(T value) where T : struct, Enum => Lower(value).Replace('_', '-');

    private static string Constant(string name)
    {
        var constant = new StringBuilder(name.Length + 4);
        for (var index = 0; index < name.Length; index++)
        {
            if (index > 0 && char.IsUpper(name[index]))
            {
                constant.Append('_');
            }

            constant.Append(char.ToUpperInvariant(name[index]));
        }

        return constant.ToString();
    }
}
