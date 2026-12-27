namespace Foundry.Api.Catalogue;

/// <summary>
/// For each criterion of the grid, a piece of an OpenAPI contract, written from its root, that earns all its points: what a
/// correction looks like, and where it goes. Every one is the same small API, so that an agent copies the shape and never the names.
/// </summary>
internal static class CorrectionExamples
{
    private static readonly Dictionary<string, string> Examples = new(StringComparer.Ordinal)
    {
        ["permitted-values"] = """
            components:
              schemas:
                Claim:
                  type: object
                  properties:
                    status: { type: string, enum: [open, closed] }
                    policyId: { type: string, pattern: "^P-[0-9]{6}$" }
                    declaredOn: { type: string, format: date }
                    comment: { type: string, maxLength: 500 }
            """,
        ["described-fields"] = """
            components:
              schemas:
                Claim:
                  type: object
                  properties:
                    policyId:
                      type: string
                      description: Number of the policy the claim is made on, as printed on the policy.
            """,
        ["described-operations"] = """
            paths:
              /claims:
                post:
                  summary: Declare a claim on a policy
                  responses: { '201': { description: Claim declared } }
            """,
        ["conforming-examples"] = """
            paths:
              /claims:
                get:
                  responses:
                    '200':
                      description: The claims
                      content:
                        application/json:
                          schema:
                            type: array
                            items: { type: object, required: [policyId], properties: { policyId: { type: string } } }
                          example: [{ policyId: P-000042 }]
            """,
        ["unique-identifiers"] = """
            paths:
              /claims:
                post:
                  operationId: declareClaim
                  responses: { '201': { description: Claim declared } }
            """,
        ["presentation"] = """
            info:
              title: Claims API
              version: '1.0'
              description: Declare a claim on a policy and follow it until it is settled.
            """,
        ["described-success"] = """
            paths:
              /claims/{claimId}:
                parameters:
                  - { name: claimId, in: path, required: true, schema: { type: string } }
                get:
                  responses:
                    '200':
                      description: The claim
                      content:
                        application/json:
                          schema: { $ref: '#/components/schemas/Claim' }
            components:
              schemas:
                Claim: { type: object, properties: { claimId: { type: string } } }
            """,
        ["complete-address"] = """
            servers:
              - url: https://api.example.com/claims/v1
            """,
        ["methods-as-defined"] = """
            # A GET takes parameters in place of a body; a search too large for them is a POST.
            paths:
              /claims:
                get:
                  parameters:
                    - { name: status, in: query, schema: { type: string } }
                  responses: { '200': { description: The claims } }
            """,
        ["paths-without-verb"] = """
            # In place of POST /createClaim.
            paths:
              /claims:
                post:
                  responses: { '201': { description: Claim declared } }
            """,
        ["declared-errors"] = """
            paths:
              /claims/{claimId}:
                get:
                  parameters:
                    - { name: claimId, in: path, required: true, schema: { type: string } }
                  security: [{ bearer: [] }]
                  responses:
                    '200': { description: The claim }
                    '401': { description: No valid token }
                    '404': { description: No claim of this number }
            components:
              securitySchemes:
                bearer: { type: http, scheme: bearer }
            """,
        ["stable-errors"] = """
            paths:
              /claims:
                post:
                  responses:
                    '201': { description: Claim declared }
                    '400':
                      description: The claim is refused
                      content:
                        application/problem+json:
                          schema: { $ref: '#/components/schemas/Problem' }
            components:
              schemas:
                Problem:
                  type: object
                  properties:
                    type: { type: string }
                    title: { type: string }
                    status: { type: integer }
                    detail: { type: string }
            """,
        ["idempotent-creations"] = """
            paths:
              /claims:
                post:
                  parameters:
                    - name: Idempotency-Key
                      in: header
                      required: true
                      description: The same key sent twice declares the claim once.
                      schema: { type: string, format: uuid }
                  responses: { '201': { description: Claim declared } }
            """,
        ["call-limit"] = """
            paths:
              /claims:
                post:
                  responses:
                    '201': { description: Claim declared }
                    '429': { description: Too many calls }
            """,
        ["followed-work"] = """
            paths:
              /claims:
                post:
                  responses:
                    '202':
                      description: Claim received, its study goes on
                      headers:
                        Location: { description: Where to follow the study, schema: { type: string, format: uri } }
            """,
        ["declared-access"] = """
            # An operation open to everyone says it with security: [].
            security: [{ bearer: [] }]
            paths:
              /claims:
                get:
                  responses: { '200': { description: The claims } }
            components:
              securitySchemes:
                bearer: { type: http, scheme: bearer }
            """,
        ["safe-access"] = """
            # In place of a password or implicit flow, or of a key in the query.
            components:
              securitySchemes:
                oauth:
                  type: oauth2
                  flows:
                    authorizationCode:
                      authorizationUrl: https://login.example.com/authorize
                      tokenUrl: https://login.example.com/token
                      scopes: { 'claims:read': Read the claims }
            """,
        ["precise-rights"] = """
            paths:
              /claims:
                get:
                  security: [{ oauth: ['claims:read'] }]
                  responses: { '200': { description: The claims } }
            components:
              securitySchemes:
                oauth:
                  type: oauth2
                  flows:
                    clientCredentials:
                      tokenUrl: https://login.example.com/token
                      scopes: { 'claims:read': Read the claims }
            """,
        ["encrypted-calls"] = """
            servers:
              - url: https://api.example.com/claims/v1
            """,
        ["announced-end"] = """
            paths:
              /claims:
                get:
                  deprecated: true
                  responses:
                    '200':
                      description: The claims
                      headers:
                        Deprecation: { description: Since when it is deprecated, schema: { type: string } }
                        Sunset: { description: When it stops answering, schema: { type: string } }
            """,
        ["paged-lists"] = """
            paths:
              /claims:
                get:
                  parameters:
                    - { name: page, in: query, schema: { type: integer, minimum: 1 } }
                    - { name: limit, in: query, schema: { type: integer, maximum: 100 } }
                  responses:
                    '200':
                      description: A page of the claims
                      content:
                        application/json:
                          schema: { type: array, items: { type: object } }
            """,
        ["dry-run"] = """
            paths:
              /claims:
                post:
                  parameters:
                    - { name: dryRun, in: query, description: Check the claim without declaring it, schema: { type: boolean } }
                  responses: { '201': { description: Claim declared } }
            """,
        ["acting-for-a-person"] = """
            components:
              securitySchemes:
                oauth:
                  type: oauth2
                  flows:
                    authorizationCode:
                      authorizationUrl: https://login.example.com/authorize
                      tokenUrl: https://login.example.com/token
                      scopes: { 'claims:read': Read the claims }
            """,
        ["protected-changes"] = """
            paths:
              /claims/{claimId}:
                parameters:
                  - { name: claimId, in: path, required: true, schema: { type: string } }
                get:
                  responses:
                    '200':
                      description: The claim
                      headers:
                        ETag: { description: The state of the claim, schema: { type: string } }
                put:
                  parameters:
                    - { name: If-Match, in: header, description: The state that was read, schema: { type: string } }
                  responses: { '200': { description: Claim changed } }
            """,
        ["retry-delay"] = """
            paths:
              /claims:
                post:
                  responses:
                    '429':
                      description: Too many calls
                      headers:
                        Retry-After: { description: Seconds to wait, schema: { type: integer } }
            """,
        ["events"] = """
            # From OpenAPI 3.1; before, callbacks on the operation.
            openapi: 3.1.0
            webhooks:
              claimSettled:
                post:
                  responses: { '204': { description: Received } }
            """,
        ["linked-operations"] = """
            paths:
              /claims:
                post:
                  responses:
                    '201':
                      description: Claim declared
                      content:
                        application/json:
                          schema: { type: object, properties: { claimId: { type: string } } }
                      links:
                        follow: { operationId: readClaim, parameters: { claimId: '$response.body#/claimId' } }
              /claims/{claimId}:
                parameters:
                  - { name: claimId, in: path, required: true, schema: { type: string } }
                get:
                  operationId: readClaim
                  responses: { '200': { description: The claim } }
            """,
        ["call-pace"] = """
            paths:
              /claims:
                get:
                  responses:
                    '200':
                      description: The claims
                      headers:
                        RateLimit: { description: Calls left and when they come back, schema: { type: string } }
            """,
        ["contact"] = """
            info:
              title: Claims API
              version: '1.0'
              contact: { name: Claims team, email: claims@example.com }
            """,
        ["consistent-names"] = """
            # Every name joins its words the same way: policyId, never policy_id beside it.
            components:
              schemas:
                Claim:
                  type: object
                  properties:
                    policyId: { type: string }
                    declaredOn: { type: string }
            """,
        ["grouped-operations"] = """
            paths:
              /claims:
                post:
                  tags: [claims]
                  responses: { '201': { description: Claim declared } }
            """,
        ["described-servers"] = """
            servers:
              - url: https://api.example.com/claims/v1
                description: Production
              - url: https://trial.example.com/claims/v1
                description: Trials with made-up data
            """,
        ["explained-access"] = """
            components:
              securitySchemes:
                bearer: { type: http, scheme: bearer, description: Ask the claims team for access; the token lasts one hour. }
            """,
        ["guide"] = """
            externalDocs:
              url: https://docs.example.com/claims
              description: Declare your first claim
            """,
        ["terms-of-use"] = """
            info:
              title: Claims API
              version: '1.0'
              termsOfService: https://example.com/terms
            """,
    };

    /// <summary>The example of this criterion; none for one this Foundry does not know.</summary>
    internal static string? Of(string criterion) => Examples.GetValueOrDefault(criterion);
}
