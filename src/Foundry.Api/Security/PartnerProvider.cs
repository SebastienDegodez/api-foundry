using Foundry.Domain.Catalogue;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Foundry.Api.Security;

/// <summary>
/// The identity provider of a partner company (FR-603): the company, the one channel Foundry reaches the provider by, and
/// what its discovery document announces, read on the first need then kept and refreshed. A document that names another issuer
/// than the one declared is refused: the provider of a partner speaks for its issuer alone, never for the internal one.
/// </summary>
internal sealed class PartnerProvider : IDisposable
{
    /// <summary>How long Foundry waits for the provider of a partner, and the most it reads of an answer.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private const long LargestAnswer = 1024 * 1024;

    public PartnerProvider(FederatedCompany company, HttpMessageHandler channel, bool plainHttp)
    {
        Company = company;
        Channel = new HttpClient(channel) { Timeout = Patience, MaxResponseContentBufferSize = LargestAnswer };
        Configuration = new ConfigurationManager<OpenIdConnectConfiguration>(
            company.Issuer.Value + "/.well-known/openid-configuration",
            new AnnouncedBy(company.Issuer, plainHttp),
            new HttpDocumentRetriever(Channel) { RequireHttps = !plainHttp });
    }

    public FederatedCompany Company { get; }

    /// <summary>
    /// The instant its issuer began to federate the company (<see cref="PartnerCompanies.BeginningOf"/>): no session nor token of
    /// before is of it; none for a company declared once whose issuer never changed.
    /// </summary>
    public DateTimeOffset? Since { get; init; }

    public HttpClient Channel { get; }

    public ConfigurationManager<OpenIdConnectConfiguration> Configuration { get; }

    public void Dispose() => Channel.Dispose();

    /// <summary>Reads the discovery document and the keys, and refuses them unless they are those of <paramref name="issuer"/>.</summary>
    private sealed class AnnouncedBy(PartnerIssuer issuer, bool plainHttp) : IConfigurationRetriever<OpenIdConnectConfiguration>
    {
        public async Task<OpenIdConnectConfiguration> GetConfigurationAsync(string address, IDocumentRetriever retriever, CancellationToken cancel)
        {
            var announced = await OpenIdConnectConfigurationRetriever.GetAsync(address, retriever, cancel);
            if (PartnerIssuer.Read(announced.Issuer) != issuer)
            {
                throw new InvalidOperationException($"{address} announces the issuer {announced.Issuer}, not {issuer.Value}");
            }

            string?[] endpoints = [announced.AuthorizationEndpoint, announced.TokenEndpoint, announced.PushedAuthorizationRequestEndpoint, announced.EndSessionEndpoint];
            return Array.TrueForAll(endpoints, IsReachable)
                ? announced
                : throw new InvalidOperationException($"{address} announces an endpoint that is not reached by https");
        }

        /// <summary>An endpoint the document does not name is not called.</summary>
        private bool IsReachable(string? endpoint) =>
            string.IsNullOrEmpty(endpoint)
            || (Uri.TryCreate(endpoint, UriKind.Absolute, out var target) && (target.Scheme == Uri.UriSchemeHttps || (plainHttp && target.Scheme == Uri.UriSchemeHttp)));
    }
}
