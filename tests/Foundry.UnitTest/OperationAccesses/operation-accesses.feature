@operation-accesses
Feature: Karim lit l'authentification qu'une opération demande

  La page d'une opération dit quel accès l'ouvre, en mots, avant le premier appel : un choix se lit avec « ou », des accès
  demandés ensemble avec « et ». L'agent lit la même phrase que la page. Aucun secret n'est demandé ni montré (PRD du
  portail, P1.3 et NFR-P04).

  Background:
    Given acme-rates 1.2.0, de rates-team, dont le contrat est :
      """
      openapi: 3.0.3
      info: {title: acme-rates, version: 1.2.0}
      security: [{jeton: []}]
      paths:
        /refunds: {post: {operationId: refunds.create, responses: {'201': {description: Créé}}}}
        /rates: {get: {operationId: rates.list, security: [{cle: []}, {jeton: []}], responses: {'200': {description: Les taux}}}}
        /health: {get: {operationId: health.read, security: [], responses: {'200': {description: En vie}}}}
        /rates/public: {get: {operationId: rates.public, security: [{}, {jeton: []}], responses: {'200': {description: Les taux}}}}
        /rates/open: {get: {operationId: rates.open, security: [{}], responses: {'200': {description: Les taux}}}}
        /rates/partner: {get: {operationId: rates.partner, security: [{cle: [], compte: [admin]}, {connexion: []}], responses: {'200': {description: Les taux}}}}
        /rates/legacy: {get: {operationId: rates.legacy, security: [{identifiants: []}, {adresse: []}, {cookie: []}, {empreinte: []}, {certificat: []}, {ancien: []}], responses: {'200': {description: Les taux}}}}
      components:
        securitySchemes:
          jeton: {type: http, scheme: bearer}
          identifiants: {type: http, scheme: Basic}
          empreinte: {type: http, scheme: digest}
          cle: {type: apiKey, in: header, name: X-Api-Key}
          adresse: {type: apiKey, in: query, name: api_key}
          cookie: {type: apiKey, in: cookie, name: session}
          compte: {type: oauth2, flows: {}}
          connexion: {type: openIdConnect, openIdConnectUrl: 'https://id.acme.example'}
          certificat: {type: mutualTLS}
      """

  @AC-01 @AC-02 @AC-03 @AC-04 @walking-skeleton @happy-path
  Scenario Outline: S1_Karim et son agent lisent la même authentification
    When Karim ouvre la page de <opération>
    Then son agent lit l'authentification « <authentification> »

    Examples:
      | opération      | authentification                                                                                       |
      | refunds.create | Jeton porteur (en-tête Authorization)                                                                  |
      | rates.list     | Clé dans l'en-tête X-Api-Key ou Jeton porteur (en-tête Authorization)                                  |
      | rates.public   | Jeton porteur (en-tête Authorization) ou aucune                                                        |
      | rates.partner  | Clé dans l'en-tête X-Api-Key et OAuth 2 ou OpenID Connect                                              |
      | rates.legacy   | Identifiant et mot de passe ou Clé dans l'adresse (api_key) ou Clé dans un cookie (session) ou Authentification HTTP digest ou Certificat client ou ancien, non défini dans le contrat |

  @AC-03
  Scenario Outline: S2_Une opération sans authentification le dit
    When Karim ouvre la page de <opération>
    Then son agent lit « Aucune authentification »
    And son agent ne lit rien de ce que le mock vérifie

    Examples:
      | opération   |
      | health.read |
      | rates.open  |

  @AC-01
  Scenario: S3_Le mock ne vérifie pas l'authentification, et le dit à côté de son adresse
    When Karim ouvre la page de refunds.create
    Then son agent lit sous l'adresse du mock « Le mock ne vérifie pas la valeur de l'authentification. »

  @edge
  Scenario: S4_Une authentification pas encore lue ne se confond pas avec une absence
    Given une passe faite avant que Foundry garde l'authentification
    When Karim ouvre la page de refunds.create
    Then son agent lit « Pas encore connue : la prochaine passe du catalogue la lit. »

  @AC-04
  Scenario Outline: S5_Léa, partenaire, lit la même authentification que Karim
    When Léa, de Lumen Bank, ouvre la page de <opération>
    Then sa page et son Markdown disent la même authentification que la page de Karim

    Examples:
      | opération    |
      | rates.list   |
      | rates.public |
      | health.read  |

  @security
  Scenario Outline: S6_Un accès qui cite un nom masqué n'est pas dit à Léa, et l'équipe lit combien de textes sont retirés
    Given le contrat nomme sa clé « <clé> » et la réponse de rates.partner porte « <champ> »
    And Inès, de rates-team, masque « <champ> » de la réponse 200 de « GET /rates/partner »
    When Léa, de Lumen Bank, ouvre la page de <opération>
    Then ni sa page ni son Markdown ne parlent d'authentification
    And Inès lit que <retirés> textes sont retirés

    Examples:
      | clé          | champ         | opération     | retirés |
      | X-Risk-Score | riskScore     | rates.partner | 2       |
      | X-Api-Key    | authorization | rates.public  | 3       |

  @AC-04
  Scenario: S7_Un champ masqué qui porte un mot de Foundry ne retire pas l'authentification
    Given le contrat nomme sa clé « X-Token » et la réponse de rates.partner porte « apiKey »
    And Inès, de rates-team, masque « apiKey » de la réponse 200 de « GET /rates/partner »
    When Léa, de Lumen Bank, ouvre la page de rates.partner
    Then sa page et son Markdown disent la même authentification que la page de Karim
