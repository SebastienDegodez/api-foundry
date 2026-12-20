using System.Globalization;
using System.Security.Cryptography;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.AuthenticatedEncryption;
using Microsoft.AspNetCore.DataProtection.AuthenticatedEncryption.ConfigurationModel;
using Microsoft.AspNetCore.DataProtection.Repositories;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// The key that protects the browser session when it comes from the configuration (outside PostgreSQL): one key built
/// from the bytes of the file of <c>foundry.bff.cookie-key-file</c> (<c>FOUNDRY_BFF_COOKIE_KEY_FILE</c>, base64, mounted
/// from a Secret), its identifier drawn from them, so that every replica given the same file builds the same key. Nothing
/// is written: a new key is a new file, which signs everyone out.
/// </summary>
internal sealed class ConfiguredKeyRing : IXmlRepository
{
    /// <summary>The setting naming the file of the key.</summary>
    public const string Setting = "foundry.bff.cookie-key-file";

    private const string EnvironmentName = "FOUNDRY_BFF_COOKIE_KEY_FILE";

    /// <summary>The fewest bytes a key holds: 256 bits.</summary>
    private const int FewestBytes = 32;

    private static readonly DateTimeOffset Created = new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Expires = new(2100, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly XElement key;

    private ConfiguredKeyRing(byte[] secret)
    {
        var descriptor = new AuthenticatedEncryptorDescriptor(new AuthenticatedEncryptorConfiguration(), new Secret(secret)).ExportToXml();
        key = new XElement("key",
            new XAttribute("id", new Guid(SHA256.HashData(secret).AsSpan(0, 16)).ToString()),
            new XAttribute("version", 1),
            new XElement("creationDate", Created.ToString("O", CultureInfo.InvariantCulture)),
            new XElement("activationDate", Created.ToString("O", CultureInfo.InvariantCulture)),
            new XElement("expirationDate", Expires.ToString("O", CultureInfo.InvariantCulture)),
            new XElement("descriptor",
                new XAttribute("deserializerType", descriptor.DeserializerType.AssemblyQualifiedName!),
                descriptor.SerializedDescriptorElement));
    }

    /// <summary>The key of the file the setting names.</summary>
    /// <exception cref="ArgumentException">No file, an unreadable one, or fewer than 32 bytes: names the setting.</exception>
    public static ConfiguredKeyRing Read(string? file)
    {
        if (string.IsNullOrWhiteSpace(file))
        {
            // Stryker disable once String : exception message; the test reads the setting it starts with
            throw new ArgumentException(EnvironmentName + ": outside storage.mode postgresql, the key of the session cookie comes from this file (base64, mounted from a Secret, the same for every replica)", nameof(file));
        }

        byte[] secret;
        try
        {
            secret = Convert.FromBase64String(File.ReadAllText(file).Trim());
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException or FormatException)
        {
            // Stryker disable once String : exception message; the test reads the setting it starts with
            throw new ArgumentException(EnvironmentName + ": the key of the session cookie cannot be read as base64 from " + file, nameof(file), unreadable);
        }

        if (secret.Length < FewestBytes)
        {
            // Stryker disable once String : exception message; the test reads the setting it starts with
            throw new ArgumentException(EnvironmentName + ": the key of the session cookie holds " + secret.Length + " bytes, at least 32 are needed", nameof(file));
        }

        return new ConfiguredKeyRing(secret);
    }

    public IReadOnlyCollection<XElement> GetAllElements() => [new XElement(key)];

    /// <summary>Never called: automatic key generation is off when the key comes from the configuration.</summary>
    public void StoreElement(XElement element, string friendlyName) =>
        // Stryker disable once String : exception message
        throw new InvalidOperationException("The key of the session cookie comes from " + EnvironmentName + ": Foundry writes no key");
}
