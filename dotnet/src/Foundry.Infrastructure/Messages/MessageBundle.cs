using System.Globalization;
using System.Reflection;
using System.Text;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Messages;

/// <summary>
/// The words a person reads, in their language: the Java message files (<c>messages.properties</c>, English, and
/// <c>messages_fr.properties</c>, French) read as they are, embedded in this assembly, so that both sides of the
/// migration use the same keys. A text is a <c>java.text.MessageFormat</c> pattern; <c>{n}</c>, <c>{n,choice,...}</c>
/// and <c>''</c> are understood, the rest of the format language is not used by the files.
/// </summary>
public sealed class MessageBundle
{
    private readonly IReadOnlyDictionary<string, string> texts;

    private MessageBundle(IReadOnlyDictionary<string, string> texts)
    {
        this.texts = texts;
    }

    /// <summary>The bundle of this language.</summary>
    public static MessageBundle For(Language language)
    {
        return Load(language == Language.French ? "i18n/messages_fr.properties" : "i18n/messages.properties");
    }

    private static MessageBundle Load(string resource)
    {
        using var stream = typeof(MessageBundle).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException("Message file not embedded: " + resource);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return new MessageBundle(PropertiesFile.Read(reader.ReadToEnd()));
    }

    /// <summary>The bundle of the command line (<c>cli-messages</c>) in this language.</summary>
    public static MessageBundle ForCommandLine(Language language) =>
        Load(language == Language.French ? "i18n/cli-messages_fr.properties" : "i18n/cli-messages.properties");

    /// <summary>Every key of the bundle.</summary>
    public IEnumerable<string> Keys => texts.Keys;

    /// <summary>The text of this key as the file writes it, without reading it as a <c>MessageFormat</c> pattern (a usage help shows the text as is); the key itself when the bundle has none.</summary>
    public string Raw(string key) => texts.TryGetValue(key, out var text) ? text : key;

    /// <summary>The text of this key with its arguments; the key itself when the bundle has none.</summary>
    public string Text(string key, params object[] arguments) =>
        texts.TryGetValue(key, out var pattern) ? MessagePattern.Format(pattern, arguments) : key;
}
