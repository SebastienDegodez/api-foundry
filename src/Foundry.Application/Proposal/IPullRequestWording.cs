using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port of the words of a pull request description in a language (E1.21): the entry point owns the message files, the
/// core lays the description out.
/// </summary>
public interface IPullRequestWording
{
    /// <summary>« Examples for API Pastry 2.0 ».</summary>
    string Title(Language language, string api);

    /// <summary>« 4 examples for API Pastry 2.0. »</summary>
    string Summary(Language language, int examples, string api);

    /// <summary>« Files ».</summary>
    string FilesHeading(Language language);

    /// <summary>« replaces the file of the same name the repository may already hold », after the name of a file of dispatchers.</summary>
    string Replacing(Language language);

    /// <summary>« Breaking (1) ».</summary>
    string GroupHeading(Language language, Severity severity, int changes);

    /// <summary>« Cut to fit GitHub: the review page shows every change. »</summary>
    string Truncated(Language language);
}
