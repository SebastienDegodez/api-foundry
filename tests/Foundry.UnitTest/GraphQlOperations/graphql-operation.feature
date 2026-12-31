@graphql-operation
Feature: Karim ouvre une requête ou une modification d'une API GraphQL et lit ce qu'il envoie et ce qu'il reçoit

  La page d'une API GraphQL range ses requêtes et ses modifications dans deux groupes. Celle d'une opération dit ses arguments,
  les champs de son résultat, avec leur type et s'ils peuvent être vides, et donne un appel à copier. Un type qui revient sur
  lui-même s'arrête à son nom. Ce que Foundry ne sait pas lire se dit, sans champ inventé (PRD du portail, FR-101 et FR-103).

  Background:
    Given films-graph 1.0.0, API GraphQL de movies-team, dont Microcks tient le schéma :
      """
      # microcksId: films-graph : 1.0.0
      type Query {
        "Tous les films du catalogue"
        allFilms(first: Int = 10): [Film!]!
        "Un film, par son identifiant"
        film("L'identifiant du film" id: String): Film
        search(text: String!, kind: [Kind!]): [SearchResult!]!
        node(id: ID!): Node
      }
      type Mutation {
        "Ajoute un avis à un film"
        addReview(filmId: String!, review: ReviewInput!): Review
      }
      type Subscription {
        reviewAdded(filmId: String): Review
      }
      enum Kind { FILM DIRECTOR SERIES @deprecated(reason: "plus de séries") }
      interface Node { id: ID! }
      "Un film de cinéma"
      type Film implements Node {
        id: ID!
        "Le titre à l'affiche"
        title: String!
        rating: Float @deprecated(reason: "lisez reviews")
        kind: Kind
        director: Director
        reviews(first: Int = 5): [Review!]
      }
      type Director implements Node { id: ID! name: String films: [Film!]! }
      type Review { stars: Int! comment: String }
      input ReviewInput {
        "De une à cinq étoiles"
        stars: Int!
        comment: String = "sans commentaire"
        tags: [String!]
      }
      union SearchResult = Film | Director
      """

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Les requêtes et les modifications sont dans deux groupes, avec leur description
    When Karim ouvre la page de films-graph
    Then il lit les requêtes :
      | opération | description                  |
      | allFilms  | Tous les films du catalogue  |
      | film      | Un film, par son identifiant |
      | search    |                              |
      | node      |                              |
    And il lit les modifications :
      | opération | description              |
      | addReview | Ajoute un avis à un film |

  @AC-01 @edge
  Scenario: S2_Les abonnements sont nommés à part, et Microcks ne les simule pas
    When Karim ouvre la page de films-graph
    Then il lit que l'abonnement reviewAdded n'est pas simulé par Microcks

  @AC-02 @happy-path
  Scenario: S3_Karim lit les arguments d'une requête, puis les champs de son résultat
    When Karim ouvre la requête film
    Then l'opération dit « Un film, par son identifiant »
    And il envoie :
      | nom | type   | vide possible | défaut | sens                   |
      | id  | String | oui           |        | L'identifiant du film  |
    And il reçoit un résultat « Film », qui peut être vide
    And le type Film, « Un film de cinéma », a les champs :
      | nom             | type      | vide possible | sens                 | déprécié      |
      | id              | ID!       | non           |                      |               |
      | title           | String!   | non           | Le titre à l'affiche |               |
      | rating          | Float     | oui           |                      | lisez reviews |
      | kind            | Kind      | oui           |                      |               |
      | director        | Director  | oui           |                      |               |
      | director.id     | ID!       | non           |                      |               |
      | director.name   | String    | oui           |                      |               |
      | director.films  | [Film!]!  | non           |                      |               |
      | reviews         | [Review!] | oui           |                      |               |
      | reviews[].stars   | Int!      | non           |                      |               |
      | reviews[].comment | String    | oui           |                      |               |

  @AC-02 @edge
  Scenario: S4_Un champ dit ses valeurs, et les arguments qu'il prend lui-même
    When Karim ouvre la requête film
    Then le champ kind du type Film vaut l'un de « FILM, DIRECTOR, SERIES », dont SERIES est déprécié
    And le champ reviews du type Film prend les arguments « first: Int = 5 »

  @AC-02 @happy-path
  Scenario: S5_Les champs d'un type d'entrée se lisent comme le corps d'une requête REST
    When Karim ouvre la modification addReview
    Then il envoie :
      | nom            | type         | vide possible | défaut             | sens                  |
      | filmId         | String!      | non           |                    |                       |
      | review         | ReviewInput! | non           |                    |                       |
      | review.stars   | Int!         | non           |                    | De une à cinq étoiles |
      | review.comment | String       | oui           | "sans commentaire" |                       |
      | review.tags    | [String!]    | oui           |                    |                       |

  @AC-03 @happy-path
  Scenario: S6_Un type qui se contient s'arrête à la boucle, par son nom
    When Karim ouvre la requête film
    Then le champ director.films du type Film donne le type Film, sans ses champs

  @AC-03 @happy-path
  Scenario: S7_Karim choisit le type à lire d'une union
    When Karim ouvre la requête search
    Then il reçoit une liste « [SearchResult!]! », jamais vide
    And il choisit parmi les types « Film, Director »

  @AC-03
  Scenario: S8_Karim lit une interface, puis chacun des types qui la portent
    When Karim ouvre la requête node
    Then il choisit parmi les types « Node, Film, Director »

  @AC-04 @happy-path
  Scenario: S9_Karim copie une requête valide, avec ses variables
    When Karim ouvre la requête film
    Then il copie la requête :
      """
      query film($id: String) {
        film(id: $id) {
          id
          title
          kind
          director {
            id
            name
          }
          reviews {
            stars
            comment
          }
        }
      }
      """
    And il copie les variables :
      """
      {
        "id": "string"
      }
      """

  @AC-04
  Scenario: S10_L'appel d'une modification porte ce que le schéma exige et ses valeurs par défaut
    When Karim ouvre la modification addReview
    Then il copie la requête :
      """
      mutation addReview($filmId: String!, $review: ReviewInput!) {
        addReview(filmId: $filmId, review: $review) {
          stars
          comment
        }
      }
      """
    And il copie les variables :
      """
      {
        "filmId": "string",
        "review": {
          "stars": 1,
          "comment": "sans commentaire",
          "tags": [
            "string"
          ]
        }
      }
      """

  @AC-04
  Scenario: S11_L'appel d'une union demande les champs de chacun de ses types
    When Karim ouvre la requête search
    Then il copie la requête :
      """
      query search($text: String!, $kind: [Kind!]) {
        search(text: $text, kind: $kind) {
          __typename
          ...FilmFields
          ...DirectorFields
        }
      }

      fragment FilmFields on Film {
        id
        title
        kind
      }

      fragment DirectorFields on Director {
        id
        name
      }
      """

  @AC-04 @happy-path
  Scenario: S12_Le même appel se copie en curl, à l'adresse du mock
    When Karim ouvre la requête film
    Then il copie la commande :
      """
      curl -X POST 'https://mocks.acme.test/graphql/films-graph/1.0.0' \
        -H 'Content-Type: application/json' \
        --data-raw '{"query":"query film($id: String) {\n  film(id: $id) {\n    id\n    title\n    kind\n    director {\n      id\n      name\n    }\n    reviews {\n      stars\n      comment\n    }\n  }\n}","variables":{"id":"string"}}'
      """
    And la page de films-graph donne l'adresse « https://mocks.acme.test/graphql/films-graph/1.0.0 », sans essai

  @AC-04 @security
  Scenario: S13_Un texte du schéma ne sort jamais de la commande
    Given films-graph 1.0.0, API GraphQL de movies-team, dont Microcks tient le schéma :
      """
      type Query { film(id: String = "x'; echo INJECTED; echo '$(echo INJECTED)`echo INJECTED`"): String }
      """
    When Karim ouvre la requête film
    Then la commande, lue par un shell, n'est qu'un curl avec le même appel

  @AC-05 @happy-path
  Scenario: S14_Karim télécharge le schéma GraphQL
    When Karim télécharge le contrat de films-graph
    Then il reçoit « films-graph-1.0.0.graphql », identique au schéma que Microcks tient
    And la page de films-graph propose de le télécharger

  @AC-06
  Scenario Outline: S15_Un schéma illisible se dit, sans champ
    Given <schéma>
    When Karim ouvre la requête film
    Then la page dit que le schéma est illisible, sans argument, champ ni appel
    And films-graph garde ses requêtes et ses modifications, sans description

    Examples:
      | schéma                                                                     |
      | Microcks tient pour films-graph un texte qui n'est pas un schéma GraphQL   |
      | Microcks sert films-graph sans tenir son schéma                            |

  @AC-06 @edge
  Scenario: S16_Une opération que Microcks sert et que le schéma ne décrit pas se dit
    Given Microcks sert aussi la requête ancienne pour films-graph
    When Karim ouvre la requête ancienne
    Then la page dit que le schéma ne décrit pas cette opération

  @edge
  Scenario: S17_Un catalogue gardé avant cette lecture le dit jusqu'à la passe suivante
    Given une passe faite avant que Foundry garde les schémas GraphQL
    When Karim ouvre la requête film
    Then la page dit que la prochaine passe lira l'opération

  @edge
  Scenario: S18_Une opération que la version en vigueur n'a pas est introuvable
    When Karim ouvre la requête inconnue
    Then il lit que l'opération est introuvable, et celles que l'API sert

  @edge
  Scenario: S19_Un Microcks qui ne répond plus garde ce que la dernière passe a lu
    Given Microcks ne répond plus après une passe
    When Karim ouvre la requête film
    Then l'opération dit « Un film, par son identifiant »

  @security
  Scenario: S20_Une API GraphQL privée reste inconnue d'une autre équipe
    Given films-graph est privée à movies-team
    When Karim ouvre la requête film
    Then il reçoit la même réponse que pour une API qui n'existe pas

  @security
  Scenario: S21_Une API sans propriétaire ne montre pas ses opérations
    Given films-graph n'a pas de propriétaire
    When Karim ouvre la requête film
    Then il lit qu'aucune équipe ne possède l'API

  @security
  Scenario: S22_Un partenaire et le public ne lisent rien du schéma
    Given films-graph est publique, et ouverte à Lumen Bank
    When Léa, de Lumen Bank, ouvre la requête film
    Then elle est refusée
    And ni la page de Léa ni la page publique ne disent un argument, un champ ou une description du schéma

  @edge
  Scenario: S23_Le contexte pour un agent renvoie au schéma, sans dire que l'opération n'a pas de champ
    When Karim ouvre la requête film
    Then le contexte de cette opération renvoie au schéma à télécharger

  @AC-05 @AC-06 @edge
  Scenario Outline: S24_Un schéma dont Microcks ne sert aucune opération le dit, et se télécharge
    Given le schéma de films-graph <schéma>
    When Karim ouvre la page de films-graph
    Then la page dit que Microcks ne sert aucune opération de ce schéma
    And il lit que l'abonnement reviewAdded n'est pas simulé par Microcks
    And la page de films-graph propose de le télécharger

    Examples:
      | schéma                              |
      | ne déclare que des abonnements      |
      | renomme ses types racines           |

  @AC-02
  Scenario: S25_Un champ dit le sens de ses valeurs, et celui d'un type de valeur que le schéma déclare
    Given films-graph 1.0.0, API GraphQL de movies-team, dont Microcks tient le schéma :
      """
      type Query { film(id: String): Film }
      type Film { kind: Kind released: Date }
      "Le genre du film"
      enum Kind { "Un long métrage" FILM SERIES }
      "Une date, AAAA-MM-JJ"
      scalar Date
      """
    When Karim ouvre la requête film
    Then le champ kind du type Film dit que son type est « Le genre du film »
    And ses valeurs ont le sens :
      | valeur | sens            |
      | FILM   | Un long métrage |
      | SERIES |                 |
    And le champ released du type Film dit que son type est « Une date, AAAA-MM-JJ »

  @AC-04 @edge
  Scenario: S26_Un argument trop imbriqué ne donne pas d'appel, et la page se lit
    Given la requête film de films-graph prend un argument imbriqué sur 64 niveaux
    When Karim ouvre la requête film
    Then l'opération dit « Un film, par son identifiant »
    And la page ne donne pas d'appel à copier

  @AC-04
  Scenario: S27_L'exemple laisse de côté les champs dépréciés que le schéma n'exige pas
    Given films-graph 1.0.0, API GraphQL de movies-team, dont Microcks tient le schéma :
      """
      type Query { film(filter: Filter): String }
      input Filter { title: String name: String @deprecated(reason: "lisez title") }
      """
    When Karim ouvre la requête film
    Then il copie les variables :
      """
      {
        "filter": {
          "title": "string"
        }
      }
      """
