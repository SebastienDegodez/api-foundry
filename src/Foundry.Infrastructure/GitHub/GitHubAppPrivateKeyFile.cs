namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// The GitHub App private key file mounted from an existing Kubernetes Secret (PRD §11 Déploiement). Only its presence is
/// checked: its content is never read here, so it can never be shown. Port of the Java <c>githubapp.GitHubAppPrivateKeyFile</c>.
/// </summary>
public sealed class GitHubAppPrivateKeyFile(string path)
{
    /// <summary>Whether the file exists, can be read and is not empty.</summary>
    public bool Readable()
    {
        try
        {
            var file = new FileInfo(path);
            if (!file.Exists || file.Attributes.HasFlag(FileAttributes.Directory) || file.Length == 0)
            {
                return false;
            }
            using var stream = file.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            return true;
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }
}
