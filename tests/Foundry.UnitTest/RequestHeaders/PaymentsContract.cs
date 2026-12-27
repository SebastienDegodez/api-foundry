namespace Foundry.UnitTest.RequestHeaders;

/// <summary>
/// Payments 1.0, one operation per rule of request-headers.feature (#965): a required and an optional header, a header of the
/// path by reference, one without validation error, one no value resolves for, the headers OpenAPI and the security govern,
/// a header named as a query parameter, and an operation the token, the query and the body vary too.
/// </summary>
internal static class PaymentsContract
{
    public const string Name = "Payments 1.0";

    public const string Yaml = """
        openapi: 3.0.3
        info: {title: Payments, version: "1.0"}
        paths:
          /payments:
            post:
              parameters:
                - {name: Idempotency-Key, in: header, required: true, schema: {type: string, format: uuid}}
                - {name: X-Channel, in: header, schema: {type: string, enum: [web, mobile]}}
              responses:
                "201": {description: created}
                "400": {description: invalid}
          /payments/{paymentId}:
            parameters:
              - {name: paymentId, in: path, required: true, schema: {type: string}}
              - {$ref: '#/components/parameters/Tenant'}
            get:
              responses:
                "200": {description: ok}
                "404": {description: unknown}
                "422": {description: invalid}
          /balances:
            get:
              parameters: [{$ref: '#/components/parameters/Tenant'}]
              responses:
                "200": {description: ok}
          /refunds:
            get:
              parameters: [{name: X-Correlation, in: header, required: true, schema: {type: string}}]
              responses:
                "200": {description: ok}
                "400": {description: invalid}
          /accounts:
            get:
              security: [{bearer: []}, {key: []}]
              parameters:
                - {name: accept, in: header, required: true, schema: {type: string}, example: text/csv}
                - {name: Content-Type, in: header, required: true, schema: {type: string}, example: text/csv}
                - {name: AUTHORIZATION, in: header, required: true, schema: {type: string}, example: Bearer abc}
                - {name: x-api-key, in: header, required: true, schema: {type: string}, example: abc}
              responses:
                "200": {description: ok}
                "400": {description: invalid}
          /transfers:
            parameters: [{name: region-code, in: header, schema: {type: string}, example: XX}]
            get:
              parameters:
                - {name: region, in: query, required: true, schema: {type: string}, example: eu-query}
                - {name: region, in: header, required: true, schema: {type: string}, example: eu-header}
                - {name: Region-Code, in: header, schema: {type: string}, example: FR}
              responses:
                "200": {description: ok}
                "400": {description: invalid}
            post:
              parameters: [{name: Idempotency-Key, in: header, required: true, schema: {type: string, format: uuid}}]
              responses:
                "201": {description: created}
                "400": {description: invalid}
          /mandates:
            put:
              security: [{bearer: []}]
              parameters:
                - {name: Idempotency-Key, in: header, required: true, schema: {type: string, format: uuid}}
                - {name: dryRun, in: query, required: true, schema: {type: boolean}, example: false}
              requestBody:
                content:
                  application/json:
                    schema: {type: object, required: [reference], properties: {reference: {type: string, example: M-1}}}
              responses:
                "200": {description: ok}
                "400": {description: invalid}
                "401": {description: no token}
        components:
          parameters:
            Tenant: {name: X-Tenant, in: header, required: true, schema: {type: string}, example: acme-bank}
          securitySchemes:
            bearer: {type: http, scheme: bearer}
            key: {type: apiKey, in: header, name: X-API-Key}
        """;

    /// <summary>The examples file delivered before the generation sent headers: the nominal of three operations.</summary>
    public const string DeliveredExamples = """
        apiVersion: mocks.microcks.io/v1alpha1
        kind: APIExamples
        metadata: {name: Payments, version: "1.0"}
        operations:
          POST /transfers:
            nominal:
              request: {}
              response: {status: "201"}
          GET /payments/{paymentId}:
            nominal:
              request: {parameters: {paymentId: paymentId-1}}
              response: {status: "200"}
          PUT /mandates:
            nominal:
              request: {parameters: {dryRun: false}, body: {reference: M-1}}
              response: {status: "200"}

        """;
}
