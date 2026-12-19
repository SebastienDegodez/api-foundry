using System.Globalization;
using System.Reflection;
using System.Text;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Messages;

/// <summary>
/// The words a person reads, in their language: the message files (<c>messages.properties</c>, English, and
/// <c>messages_fr.properties</c>, French) read as they are, embedded in this assembly. A text is a
/// <c>MessageFormat</c> pattern; <c>{n}</c>, <c>{n,choice,...}</c> and <c>''</c> are understood, the rest of the
/// format language is not used by the files.
/// </summary>
public sealed class MessageBundle
{
    private readonly IReadOnlyDictionary<string, string> texts;
    private readonly string grouping;

    private MessageBundle(IReadOnlyDictionary<string, string> texts, string grouping)
    {
        this.texts = texts;
        this.grouping = grouping;
    }

    private static readonly Lazy<MessageBundle> French = new(() => Load("i18n/messages_fr.properties", Language.French));
    private static readonly Lazy<MessageBundle> English = new(() => Load("i18n/messages.properties", Language.English));

    /// <summary>The bundle of this language, read once: a bundle never changes.</summary>
    public static MessageBundle For(Language language) => language == Language.French ? French.Value : English.Value;

    private static MessageBundle Load(string resource, Language language)
    {
        using var stream = typeof(MessageBundle).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException("Message file not embedded: " + resource);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return new MessageBundle(PropertiesFile.Read(reader.ReadToEnd()), language == Language.French ? "\u202f" : ",");
    }

    /// <summary>The bundle of the command line (<c>cli-messages</c>) in this language.</summary>
    public static MessageBundle ForCommandLine(Language language) =>
        Load(language == Language.French ? "i18n/cli-messages_fr.properties" : "i18n/cli-messages.properties", language);

    /// <summary>Every key of the bundle.</summary>
    public IEnumerable<string> Keys => texts.Keys;

    /// <summary>Whether the bundle has a text of this key.</summary>
    public bool Has(string key) => texts.ContainsKey(key);

    /// <summary>The text of this key as the file writes it, without reading it as a <c>MessageFormat</c> pattern (a usage help shows the text as is); the key itself when the bundle has none.</summary>
    public string Raw(string key) => texts.TryGetValue(key, out var text) ? text : key;

    /// <summary>The text of this key, or the fallback when the bundle has none.</summary>
    public string TextOr(string key, string fallback) => texts.ContainsKey(key) ? Text(key) : fallback;

    /// <summary>The text of this key with its arguments; <see cref="MissingMessageException"/> when the bundle has none.</summary>
    public string Required(string key, params object[] arguments) =>
        texts.TryGetValue(key, out var pattern) ? MessagePattern.Format(pattern, arguments, grouping) : throw new MissingMessageException(key);

    /// <summary>The text of this key with its arguments; the key itself when the bundle has none.</summary>
    public string Text(string key, params object[] arguments) =>
        texts.TryGetValue(key, out var pattern) ? MessagePattern.Format(pattern, arguments, grouping) : key;
}
