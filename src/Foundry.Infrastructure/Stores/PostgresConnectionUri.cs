using System.Globalization;
using Npgsql;

namespace Foundry.Infrastructure.Stores;

/// <summary>
/// The connection URI of the PostgreSQL database of the state, read from the file of
/// <c>foundry.storage.postgresql.connection-path</c> (the Secret the chart mounts read-only) and turned into the settings of
/// Npgsql. The Secret holds a libpq URI, <c>postgresql://user:password@host:5432/database?sslmode=require</c>, the form
/// managed services give and the one Atlas reads in the schema Job; Npgsql takes no URI, so Foundry converts it here.
/// <c>Persist Security Info</c> stays off: no connection gives its password back. A refusal names the setting and the part
/// of the URI it refuses, never the content of the file.
/// </summary>
internal static class PostgresConnectionUri
{
    private const string Form = "postgresql://user:password@host:5432/database?sslmode=require";

    /// <summary>The Npgsql connection string of the URI the file holds.</summary>
    /// <exception cref="InvalidOperationException">The file is missing, empty, or holds no PostgreSQL URI Foundry reads.</exception>
    public static string Read(string path)
    {
        var text = Text(path);
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || uri.Scheme is not ("postgresql" or "postgres") || uri.IdnHost.Length == 0)
        {
            throw Refused("holds no PostgreSQL connection URI");
        }

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.IdnHost,
            PersistSecurityInfo = false,
        };
        Credentials(builder, uri.UserInfo);
        if (!uri.IsDefaultPort && uri.Port > 0)
        {
            builder.Port = uri.Port;
        }

        if (Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')) is { Length: > 0 } database)
        {
            builder.Database = database;
        }

        foreach (var parameter in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            Apply(builder, parameter);
        }

        return builder.ConnectionString;
    }

    private static string Text(string path)
    {
        string text;
        try
        {
            text = File.ReadAllText(path).Trim();
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException or ArgumentException)
        {
            throw Refused("names no readable file");
        }

        return text.Length > 0 ? text : throw Refused("names an empty file");
    }

    private static void Credentials(NpgsqlConnectionStringBuilder builder, string userInfo)
    {
        if (userInfo.Length == 0)
        {
            return;
        }

        var colon = userInfo.IndexOf(':', StringComparison.Ordinal);
        builder.Username = Uri.UnescapeDataString(colon < 0 ? userInfo : userInfo[..colon]);
        if (colon >= 0)
        {
            builder.Password = Uri.UnescapeDataString(userInfo[(colon + 1)..]);
        }
    }

    /// <summary>One parameter of the query of the URI, among the libpq ones Foundry reads; any other is refused by its name.</summary>
    private static void Apply(NpgsqlConnectionStringBuilder builder, string parameter)
    {
        var equals = parameter.IndexOf('=', StringComparison.Ordinal);
        var name = Uri.UnescapeDataString(equals < 0 ? parameter : parameter[..equals]);
        var value = equals < 0 ? "" : Uri.UnescapeDataString(parameter[(equals + 1)..]);
        switch (name)
        {
            case "sslmode":
                builder.SslMode = SslModeOf(value);
                break;
            case "connect_timeout" when int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds):
                builder.Timeout = seconds;
                break;
            case "application_name":
                builder.ApplicationName = value;
                break;
            default:
                throw Refused("holds the parameter " + name + " Foundry does not read (sslmode, connect_timeout, application_name)");
        }
    }

    private static SslMode SslModeOf(string value) => value switch
    {
        "disable" => SslMode.Disable,
        "allow" => SslMode.Allow,
        "prefer" => SslMode.Prefer,
        "require" => SslMode.Require,
        "verify-ca" => SslMode.VerifyCA,
        "verify-full" => SslMode.VerifyFull,
        _ => throw Refused("holds an sslmode libpq does not know (disable, allow, prefer, require, verify-ca, verify-full)"),
    };

    // Stryker disable once String : exception message; the test reads the setting it names, never the content of the file
    private static InvalidOperationException Refused(string reason) =>
        new($"The file of {StateStorageModule.PostgresqlConnectionPath} {reason}: it holds the connection URI of the database, {Form}");
}
