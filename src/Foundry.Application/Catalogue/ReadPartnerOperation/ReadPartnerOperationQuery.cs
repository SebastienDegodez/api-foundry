namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the page of an operation of an API at the « Portail partenaires » (FR-607, FR-104, NFR-07), by the name of the API
/// and that of the operation as the address names them.
/// </summary>
public sealed record ReadPartnerOperationQuery(string Api, string Operation);
