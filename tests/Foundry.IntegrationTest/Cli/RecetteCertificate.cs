using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Foundry.IntegrationTest.Cli;

/// <summary>The certificate of a recette on <c>localhost</c>, that only a process told of <see cref="File"/> trusts.</summary>
internal sealed class RecetteCertificate : IDisposable
{
    public RecetteCertificate()
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName("localhost");
        request.CertificateExtensions.Add(names.Build());
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        using var issued = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        Served = X509CertificateLoader.LoadPkcs12(issued.Export(X509ContentType.Pfx), null);
        File = Path.GetTempFileName();
        System.IO.File.WriteAllText(File, issued.ExportCertificatePem());
    }

    /// <summary>The certificate and its key, for the server.</summary>
    public X509Certificate2 Served { get; }

    /// <summary>The certificate to trust, in PEM.</summary>
    public string File { get; }

    public void Dispose()
    {
        Served.Dispose();
        System.IO.File.Delete(File);
    }
}
