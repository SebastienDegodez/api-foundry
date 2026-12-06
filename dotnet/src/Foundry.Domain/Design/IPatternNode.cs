using System.Text;

namespace Foundry.Domain.Design;

/// <summary>A part of a pattern, writing a text it matches.</summary>
internal interface IPatternNode
{
    void Write(StringBuilder text);
}
