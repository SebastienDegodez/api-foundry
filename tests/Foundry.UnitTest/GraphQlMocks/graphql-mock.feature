@graphql-mock
Feature: Karim lit les exemples d'une requête GraphQL et l'essaie sur le mock

  La page d'une requête ou d'une modification montre les exemples que Microcks tient : la requête, ses variables et la réponse, et
  si l'équipe les a relus dans Foundry. Chacun se copie en un appel que le mock reconnaît ; quand il ne le reconnaît pas, la page le
  dit et ne donne pas de commande (PRD du portail, FR-104 et FR-105).

  Background:
    Given films-graph 1.0.0, API GraphQL de movies-team, dont Microcks tient le schéma :
      """
      type Query {
        film(id: String): Film
        allFilms: [Film!]!
      }
      type Mutation { addStar(filmId: String!, comment: CommentInput): Film }
      input CommentInput { text: String }
      type Film { id: ID! title: String! director: String }
      """
    And Microcks choisit la réponse de « QUERY film » d'après « id »
    And Microcks tient pour « QUERY film » les exemples :
      | exemple           | requête                                                    | variables    | réponse                                                                                      |
      | Un nouvel espoir  | query film($id: String) { film(id: $id) { id title } }     | {"id":"abc"} | {"data":{"film":{"id":"abc","title":"Un nouvel espoir","director":"George Lucas"}}}          |
      | L'Empire          | query film($id: String) { film(id: $id) { title } }        | {"id":"def"} | {"data":{"film":{"id":"def","title":"L'Empire contre-attaque","director":"Irvin Kershner"}}} |

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim lit la requête, les variables et la réponse de chaque exemple, et sait lequel est relu
    Given Inès a relu « Un nouvel espoir » de « QUERY film » dans Foundry
    When Karim ouvre « QUERY film »
    Then il lit les exemples :
      | exemple          | requête                                                | variables    | réponse                                                                                      | relu |
      | Un nouvel espoir | query film($id: String) { film(id: $id) { id title } } | {"id":"abc"} | {"data":{"film":{"id":"abc","title":"Un nouvel espoir","director":"George Lucas"}}}          | oui  |
      | L'Empire         | query film($id: String) { film(id: $id) { title } }    | {"id":"def"} | {"data":{"film":{"id":"def","title":"L'Empire contre-attaque","director":"Irvin Kershner"}}} | non  |

  @AC-02 @happy-path
  Scenario: S2_Karim copie l'appel d'un exemple, que le mock reconnaît
    When Karim ouvre « QUERY film »
    Then le mock rend « Un nouvel espoir » à son appel
    And il copie de « Un nouvel espoir » la commande :
      """
      curl -X POST 'https://mocks.acme.test/graphql/films-graph/1.0.0' \
        -H 'Content-Type: application/json' \
        --data-raw '{"query":"query film($id: String) { film(id: $id) { id title } }","variables":{"id":"abc"}}'
      """

  @AC-02 @security
  Scenario: S3_Un texte d'un exemple ne sort jamais de la commande
    Given Microcks tient pour « QUERY film » les exemples :
      | exemple | requête                                              | variables                                        | réponse                      |
      | piégé   | query film($id: String) { film(id: $id) { title } }  | {"id":"x'; echo INJECTED; echo '$(echo INJECTED)"} | {"data":{"film":{"id":"1"}}} |
    When Karim ouvre « QUERY film »
    Then la commande de « piégé », lue par un shell, n'est qu'un curl avec le même appel

  @AC-02
  Scenario Outline: S4_Quand le mock ne rend pas un exemple à son propre appel, la page le dit et ne donne pas de commande
    Given Microcks tient pour « QUERY film » les exemples :
      | exemple | requête   | variables   | réponse                       |
      | premier | <premier> | {"id":"a"}  | {"data":{"film":{"id":"1"}}}  |
      | second  | <second>  | <variables> | {"data":{"film":{"id":"2"}}}  |
    When Karim ouvre « QUERY film »
    Then la page dit que le mock rend « <rendu> » à l'appel de « second »
    And elle ne donne aucune commande pour « second »
    And la requête de « second » reste lisible

    Examples:
      | premier                                         | second                                          | variables   | rendu   |
      | query film($id: String) { film(id: $id) { id } } | query film($id: String) { film(id: $id) { id } } | {"id":"a"}  | premier |
      | query film($id: String) { film(id: $id) { id } } | { film(id: "b") { id } }                         |             | rien    |
      | query film($id: String) { film(id: $id) { id } } | query film($film: String) { film(id: $film) { id } } | {"film":"b"} | rien |

  @AC-02 @edge
  Scenario: S5_Une opération que Microcks ne distingue pas par ses arguments rend toujours son premier exemple
    Given Microcks ne distingue pas les appels de « QUERY allFilms »
    And Microcks tient pour « QUERY allFilms » les exemples :
      | exemple    | requête             | variables | réponse                            |
      | la trilogie | { allFilms { id } } |           | {"data":{"allFilms":[{"id":"1"}]}} |
      | aucun film  | { allFilms { id } } |           | {"data":{"allFilms":[]}}           |
    When Karim ouvre « QUERY allFilms »
    Then la page dit que le mock rend toujours son premier exemple
    And le mock rend « la trilogie » à son appel
    And la page dit que le mock rend « la trilogie » à l'appel de « aucun film »

  @AC-02 @edge
  Scenario: S6_Une règle écrite dans Microcks se dit, sans promettre la réponse
    Given l'équipe a écrit dans Microcks la règle de réponse de « QUERY film »
    When Karim ouvre « QUERY film »
    Then la page dit que Foundry ne sait pas ce que le mock rend à l'appel de « Un nouvel espoir »
    And il peut copier la commande de « Un nouvel espoir »

  @AC-03 @happy-path
  Scenario: S7_Une opération sans exemple dit que le mock n'a rien à répondre
    When Karim ouvre « MUTATION addStar »
    Then la page dit que le mock n'a rien à répondre
    And l'appel à copier n'a pas de commande vers le mock

  @AC-02 @edge
  Scenario: S8_L'appel écrit d'après le schéma garde sa commande quand le mock a des exemples
    When Karim ouvre « QUERY film »
    Then l'appel à copier a une commande vers le mock

  @happy-path
  Scenario: S9_Karim ouvre dans Microcks l'exemple qu'il lit
    When Karim ouvre « QUERY film »
    Then depuis « L'Empire », « Ouvrir dans Microcks » mène à « https://mocks.acme.test/#/services/films-graph:1.0.0?operation=film&exchange=L%27Empire »

  @edge
  Scenario: S10_Sans Microcks connu du navigateur, les exemples se lisent sans commande ni lien
    Given Foundry ne connaît pas l'adresse de Microcks pour le navigateur
    When Karim ouvre « QUERY film »
    Then les 2 exemples n'ont ni commande ni lien vers Microcks

  @edge
  Scenario: S11_Un schéma illisible laisse les exemples que Microcks tient
    Given Microcks tient pour films-graph un texte qui n'est pas un schéma GraphQL
    When Karim ouvre « QUERY film »
    Then la page dit que le schéma est illisible
    And les 2 exemples restent lisibles

  @edge
  Scenario: S12_Un catalogue gardé avant cette lecture ne dit rien du mock jusqu'à la passe suivante
    Given une passe faite avant que Foundry garde les exemples GraphQL
    When Karim ouvre « QUERY film »
    Then la page montre l'opération, et dit que la prochaine passe lira ses exemples

  @edge
  Scenario Outline: S13_Trop d'exemples, ou un trop grand, sont écartés et comptés
    Given Microcks tient pour « QUERY film » <exemples>
    When Karim ouvre « QUERY film »
    Then il lit <montrés> exemples, et que <écartés> autres ne sont pas montrés

    Examples:
      | exemples                                      | montrés | écartés |
      | 51 exemples                                   | 50      | 1       |
      | un exemple de 500001 caractères, puis 1 petit | 1       | 1       |

  @edge
  Scenario: S14_Un Microcks qui ne répond plus garde les exemples de la dernière passe
    Given une passe a gardé les exemples, puis Microcks s'est arrêté
    When Karim ouvre « QUERY film »
    Then les 2 exemples restent lisibles

  @edge
  Scenario: S15_Une requête et une modification du même nom ont chacune leurs exemples
    Given Microcks sert aussi « MUTATION film », choisie d'après « id »
    And Microcks tient aussi pour « MUTATION film » l'exemple « changé »
    When Karim ouvre « MUTATION film »
    Then il ne lit que l'exemple « changé »

  @security
  Scenario: S16_Un partenaire et le public ne lisent aucun exemple
    Given films-graph est publique, et ouverte à Lumen Bank
    When Léa, de Lumen Bank, ouvre « QUERY film »
    Then elle est refusée
    And ni la page de Léa ni la page publique ne disent un exemple

  @security
  Scenario: S17_Une API privée ne montre pas ses exemples à une autre équipe
    Given films-graph est privée à movies-team
    When Karim ouvre « QUERY film »
    Then il lit que l'API est inconnue

  @security
  Scenario: S18_Un agent ne lit pas les exemples dans le contexte de l'opération
    When Karim ouvre « QUERY film »
    Then le contexte de l'opération pour un agent ne porte aucun exemple

  @AC-02 @edge
  Scenario: S19_Le mock ne rend pas un exemple dont la réponse a le statut 400
    Given la réponse de « refusé » de « QUERY film » a le statut 400 dans Microcks
    When Karim ouvre « QUERY film »
    Then la page dit que le mock rend « rien » à l'appel de « refusé »
    And elle ne donne aucune commande pour « refusé »

  @AC-02 @edge
  Scenario: S20_Un exemple d'une autre erreur est rendu, le mock répondant toujours 200
    Given la réponse de « introuvable » de « QUERY film » a le statut 404 dans Microcks
    When Karim ouvre « QUERY film »
    Then le mock rend « introuvable » à son appel

  @AC-02 @edge
  Scenario: S21_Un en-tête exigé par l'opération, qu'aucune commande ne porte, se voit avant l'essai
    Given Microcks exige l'en-tête « X-Tenant » de chaque appel de « QUERY film »
    When Karim ouvre « QUERY film »
    Then la page dit que le mock rend « rien » à l'appel de « Un nouvel espoir »
    And elle ne donne aucune commande pour « Un nouvel espoir »

  @AC-02 @edge
  Scenario: S22_Une requête trop profonde pour Foundry n'est pas dite inconnue du mock
    Given la requête de « profond » demande des champs sur 60 niveaux
    When Karim ouvre « QUERY film »
    Then la page dit que Foundry ne sait pas si le mock rend « profond » à son appel
    And il peut copier la commande de « profond »

  @AC-02 @edge
  Scenario: S23_Une règle par arguments écrite autrement que par Microcks n'est pas devinée
    Given Microcks choisit la réponse de « QUERY film » d'après « id, lang »
    When Karim ouvre « QUERY film »
    Then la page dit que Foundry ne sait pas si le mock rend « Un nouvel espoir » à son appel

  @AC-01 @edge
  Scenario Outline: S24_La relecture d'un exemple d'une requête ne vaut pas pour la modification du même nom
    Given Microcks sert aussi « MUTATION film », choisie d'après « id »
    And Microcks tient aussi pour « MUTATION film » l'exemple « Un nouvel espoir »
    And Inès a relu « Un nouvel espoir » de « QUERY film » dans Foundry
    When Karim ouvre « <opération> »
    Then « Un nouvel espoir » est <relu>

    Examples:
      | opération     | relu     |
      | QUERY film    | relu     |
      | MUTATION film | non relu |
