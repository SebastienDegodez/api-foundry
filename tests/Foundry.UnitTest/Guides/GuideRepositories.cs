using System.Security.Cryptography;
using System.Text;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Guides;

/// <summary>The repositories of the teams in memory: the folder of the guides of each API an importer reads, one repository per API.</summary>
internal sealed class GuideRepositories : IGuideFoldersGateway
{
    private const string Owner = "acme/";

    private readonly Dictionary<ApiIdentity, GuideRepository> bound = [];

    public void Bind(ApiIdentity api) => bound.Add(api, new GuideRepository());

    public void Unbind(string api) => bound.Remove(bound.Keys.Single(one => one.Name.Value == api));

    public GuideRepository Of(string api) => bound.Single(one => one.Key.Name.Value == api).Value;

    public Task<IReadOnlyDictionary<ApiIdentity, RepositoryFolder>> FoldersAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<ApiIdentity, RepositoryFolder>>(bound.Keys.ToDictionary(api => api, api => new RepositoryFolder(new RepositoryName(Forge.GitHub, Owner + api.Name.Value), "guides", "main")));

    public Task<IReadOnlyList<RepositoryFile>> FilesInAsync(RepositoryFolder folder, CancellationToken cancellationToken) => Task.FromResult(In(folder).Files());

    public Task<RepositoryText?> TextOfAsync(RepositoryFolder folder, RepositoryFile file, CancellationToken cancellationToken) => Task.FromResult(In(folder).Read(file.Name));

    private GuideRepository In(RepositoryFolder folder) => Of(folder.Repository.Value[Owner.Length..]);
}

/// <summary>The files of the folder, the names read since, and whether the forge answers and tells the sizes.</summary>
internal sealed class GuideRepository
{
    private readonly Dictionary<string, RepositoryText> files = [];

    public bool TellsSizes { get; set; } = true;

    public bool Stopped { get; set; }

    /// <summary>How many texts it still gives before it stops.</summary>
    public int AnswersLeft { get; set; } = int.MaxValue;

    public List<string> Readings { get; } = [];

    public void Write(string file, string text, DateTimeOffset changedAt) => files[file] = new RepositoryText(text, changedAt);

    public void Withdraw(string file) => files.Remove(file);

    public string TextOf(string file) => files[file].Written;

    public IReadOnlyList<RepositoryFile> Files() => Stopped
        ? throw NoAnswer()
        : [.. files.Select(file => new RepositoryFile(file.Key, ContentOf(Encoding.UTF8.GetBytes(file.Value.Written))))];

    public RepositoryText? Read(string file)
    {
        if (AnswersLeft-- == 0)
        {
            throw NoAnswer();
        }

        Readings.Add(file);
        return files.GetValueOrDefault(file);
    }

    private static CatalogueRepositoryUnavailableException NoAnswer() => new(new InvalidOperationException("the repository does not answer"));

    private RepositoryContent ContentOf(byte[] bytes) => new(new BlobId(Convert.ToHexStringLower(SHA256.HashData(bytes))[..40]), TellsSizes ? bytes.Length : null);
}
