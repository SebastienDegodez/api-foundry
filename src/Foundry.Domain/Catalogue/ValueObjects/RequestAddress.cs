namespace Foundry.Domain.Catalogue;

/// <summary>
/// Where the request of an example goes under the mock of its API (FR-105, EP-001-S08): its path, resolved with the path
/// parameters of the example (<c>/payments/pay_31Fz9c/capture</c>), and its query string, without <c>?</c>, empty when it has none.
/// </summary>
public sealed record RequestAddress(string Path, string Query);
