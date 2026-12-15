using Foundry.Infrastructure.Stores;
using Npgsql;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// The connection URI of the PostgreSQL database of the state (#618, AC-03, design Q2), read from the file the chart mounts
/// from the connection Secret and turned into the settings of Npgsql: a libpq URI, the form managed services give and Atlas
/// reads, without ever giving the password back. A file Foundry cannot read is refused naming the setting, never its content.
/// </summary>
public sealed class PostgresConnectionUriTests : IDisposable
{
    private const string Password = "malik-connection-secret-618";

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-postgresql-uri-").FullName;

    [Theory]
    [InlineData("postgresql://malik:" + Password + "@db.example:6543/foundry?sslmode=require", "db.example", 6543, "foundry", SslMode.Require, Password)]
    [InlineData("postgres://malik:" + Password + "@10.0.0.7/foundry_state?sslmode=verify-full&connect_timeout=5", "10.0.0.7", 5432, "foundry_state", SslMode.VerifyFull, Password)]
    [InlineData("postgresql://malik:malik-connection%2Fsecret%40618@[::1]/foundry", "::1", 5432, "foundry", SslMode.Prefer, "malik-connection/secret@618")]
    public void The_URI_of_the_secret_file_becomes_the_settings_of_Npgsql_without_persisting_its_password(
        string uri, string host, int port, string database, SslMode sslMode, string password)
    {
        var settings = new NpgsqlConnectionStringBuilder(PostgresConnectionUri.Read(Written(uri)));

        Assert.Equal((host, port, database, "malik", sslMode, false), (settings.Host, settings.Port, settings.Database, settings.Username, settings.SslMode,
            settings.PersistSecurityInfo));
        Assert.Equal(password, settings.Password);
    }

    [Theory]
    [InlineData(null, "names no readable file")]
    [InlineData("", "names an empty file")]
    [InlineData("Host=db.example;Password=" + Password, "holds no PostgreSQL connection URI")]
    [InlineData("postgresql://malik:" + Password + "@db.example/foundry?pooling=false", "parameter pooling")]
    [InlineData("postgresql://malik:" + Password + "@db.example/foundry?sslmode=" + Password, "sslmode")]
    public void A_file_without_a_URI_Foundry_reads_is_refused_naming_the_setting_never_its_content(string? content, string reason)
    {
        var path = content is null ? Path.Combine(folder, "missing") : Written(content);

        var refused = Assert.Throws<InvalidOperationException>(() => PostgresConnectionUri.Read(path));

        Assert.Contains("foundry.storage.postgresql.connection-path", refused.Message, StringComparison.Ordinal);
        Assert.Contains(reason, refused.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(Password, refused.Message, StringComparison.Ordinal);
    }

    public void Dispose() => Directory.Delete(folder, recursive: true);

    private string Written(string content)
    {
        var path = Path.Combine(folder, "connection-uri-" + Guid.NewGuid().ToString("N"));
        File.WriteAllText(path, content + "\n");
        return path;
    }
}
