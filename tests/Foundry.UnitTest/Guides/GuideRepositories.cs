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

    public Task<IReadOnlyDictionary<ApiIdentity, GuideFolder>> FoldersAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<ApiIdentity, GuideFolder>>(bound.Keys.ToDictionary(api => api, api => new GuideFolder(new RepositoryName(Forge.GitHub, Owner + api.Name.Value), "guides", "main")));

    public Task<IReadOnlyList<GuideFile>> FilesInAsync(GuideFolder folder, CancellationToken cancellationToken) => Task.FromResult(In(folder).Files());

    public Task<GuideText?> TextOfAsync(GuideFolder folder, GuideFile file, CancellationToken cancellationToken) => Task.FromResult(In(folder).Read(file.Name));

    private GuideRepository In(GuideFolder folder) => Of(folder.Repository.Value[Owner.Length..]);
}

/// <summary>The files of the folder, the names read since, and whether the forge answers and tells the sizes.</summary>
internal sealed class GuideRepository
{
    private readonly Dictionary<string, GuideText> files = [];

    public bool TellsSizes { get; set; } = true;

    public bool Stopped { get; set; }

    public List<string> Readings { get; } = [];

    public void Write(string file, string text, DateTimeOffset changedAt) => files[file] = new GuideText(text, changedAt);

    public void Withdraw(string file) => files.Remove(file);

    public string TextOf(string file) => files[file].Written;

    public IReadOnlyList<GuideFile> Files() => Stopped
        ? throw new CatalogueRepositoryUnavailableException(new InvalidOperationException("the repository does not answer"))
        : [.. files.Select(file => new GuideFile(file.Key, ContentOf(Encoding.UTF8.GetBytes(file.Value.Written))))];

    public GuideText? Read(string file)
    {
        Readings.Add(file);
        return files.GetValueOrDefault(file);
    }

    private GuideContent ContentOf(byte[] bytes) => new(new BlobId(Convert.ToHexStringLower(SHA256.HashData(bytes))[..40]), TellsSizes ? bytes.Length : null);
}
