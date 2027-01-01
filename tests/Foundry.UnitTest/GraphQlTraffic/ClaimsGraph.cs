using Foundry.Domain.Design;

namespace Foundry.UnitTest.GraphQlTraffic;

/// <summary>The GraphQL schema of the scenarios, <c>claims-graph</c>, and its REST neighbour of the same name.</summary>
internal static class ClaimsGraph
{
    internal static ContractDocument Schema(string version = "1.0.0", string name = "claims-graph") => new(name + ".graphql", $$"""
        # microcksId: {{name}} : {{version}}
        type Query {
          claim(number: String): Claim
          claims(status: ClaimStatus): [Claim!]!
          openClaims: Int!
          motto(text: String): String
        }

        type Mutation {
          declareClaim(claim: ClaimInput!): Claim!
          claim(number: String): Claim
        }

        type Subscription {
          claimDecided(number: String): Claim
        }

        input ClaimInput {
          policyNumber: String!
          amount: Float
        }

        enum ClaimStatus { DECLARED DECIDED }

        type Claim {
          number: String!
          status: ClaimStatus!
          amount: Float
          policy: Policy
        }

        type Policy {
          number: String!
          holder: String
        }
        """);

    internal static ContractDocument Rest() => new("claims-graph.yaml", """
        openapi: 3.0.3
        info: {title: claims-graph, version: 2.0.0}
        paths:
          /claims/{number}:
            get:
              parameters: [{name: number, in: path, required: true, schema: {type: string}}]
              responses:
                "200":
                  description: a claim
                  content: {application/json: {schema: {type: object, properties: {number: {type: string}}}}}
        """);
}
