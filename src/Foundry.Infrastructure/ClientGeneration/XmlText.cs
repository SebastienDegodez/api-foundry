using System.Xml;
using System.Xml.Linq;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>An XML file read as a text whose characters are kept: where each node is written, so that it alone is replaced.</summary>
internal static class XmlText
{
    /// <summary>The root of this text; none when it is no XML.</summary>
    public static XElement? RootOf(string text)
    {
        try
        {
            // The standard settings refuse a DTD, so that nothing outside the text is read.
            using var reader = XmlReader.Create(new StringReader(text), new XmlReaderSettings());
            return XDocument.Load(reader, LoadOptions.SetLineInfo).Root;
        }
        catch (XmlException)
        {
            return null;
        }
    }

    /// <summary>The place of the content of this node, as the text writes it, without the spaces around.</summary>
    public static Range ContentOf(string text, XText node)
    {
        var start = OffsetOf(text, node);
        var written = text[start..text.IndexOf('<', start)];
        var from = start + written.Length - written.TrimStart().Length;
        return from..(from + written.Trim().Length);
    }

    /// <summary>The place of this node in the text it was read from.</summary>
    public static int OffsetOf(string text, IXmlLineInfo node)
    {
        var start = 0;
        for (var line = 1; line < node.LineNumber; line++)
        {
            var end = text.IndexOfAny(['\r', '\n'], start);
            start = end + (text.AsSpan(end).StartsWith("\r\n") ? 2 : 1);
        }

        return start + node.LinePosition - 1;
    }
}
