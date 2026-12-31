using Foundry.Domain.Design;

namespace Foundry.UnitTest.GraphQlExamples;

/// <summary>The GraphQL schema of the scenarios, <c>films-graph</c>: an argument, an enumeration, an input type, a rule, a union, an interface and a type that holds itself.</summary>
internal static class FilmsGraph
{
    internal const string Heading = "# microcksId: films-graph : 1.0.0";

    /// <summary>The schema, with the fields and the types given besides.</summary>
    internal static ContractDocument Schema(string queries = "", string mutations = "", string types = "", string heading = Heading) => new("films-graph.graphql", $$"""
        {{heading}}
        type Query {
          "Un film, par son identifiant"
          film(id: ID!): Film
          films(genre: Genre!, first: Int = 10): [Film!]!
          rated(stars: Int! @constraint(min: 1, max: 5)): Rated
          search(text: String): [SearchResult!]!
          node(id: ID!): Node
          {{queries}}
        }

        type Mutation {
          addReview(filmId: ID!, review: ReviewInput!): Review
          {{mutations}}
        }

        interface Node {
          id: ID!
        }

        type Film implements Node {
          id: ID!
          title: String!
          genre: Genre
          director: Director
          similar: [Film!]
        }

        type Director implements Node {
          id: ID!
          name: String
        }

        type Rated {
          name: String
          stars: Int!
        }

        type Review {
          stars: Int!
          comment: String
        }

        input ReviewInput {
          stars: Int!
          comment: String = "sans commentaire"
        }

        enum Genre { DRAMA COMEDY SCIFI }

        union SearchResult = Film | Director
        {{types}}
        """);
}
