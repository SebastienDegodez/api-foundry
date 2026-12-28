@explained-fields
Feature: Karim lit ce que le contrat dit de chaque champ, pour remplir la requête sans l'ouvrir

  À côté du type et des règles, la page donne la description du champ, sa valeur par défaut, son exemple et s'il est abandonné,
  tels que le contrat les écrit. Ce qu'il ne dit pas n'est pas inventé. L'agent lit la même chose ; un partenaire ne lit jamais
  un texte qui cite un champ masqué (PRD du portail, P1.3 et NFR-P05).

  Background:
    Given acme-payments 2.3.0, de payments-team, dont le contrat est :
      """
      openapi: 3.0.3
      info: {title: acme-payments, version: 2.3.0}
      paths:
        /refunds:
          post:
            operationId: refunds.create
            parameters:
              - {name: trace, in: header, description: Suivi du parcours, example: abc-1, schema: {type: string, description: Un texte, default: aucun, example: xyz}}
              - {$ref: '#/components/parameters/Size', description: Remboursements par page}
              - {name: page, in: query, deprecated: false, examples: {vide: {}, deux: {$ref: '#/components/examples/Deux'}}, schema: {type: integer, deprecated: true, description: Numéro de page}}
            requestBody:
              content:
                application/json:
                  schema:
                    type: object
                    required: [amount]
                    properties:
                      amount: {type: integer, description: "Montant en centimes, qui entre dans riskScore"}
                      currency: {type: string, default: EUR, example: USD}
                      legacyReason: {type: string, deprecated: true}
                      note: {type: string}
                      riskScore: {type: integer, description: Calculé par le service}
                      card: {allOf: [{$ref: '#/components/schemas/Card'}], description: Carte à rembourser}
                      tags: {type: array, items: {type: string}, default: [], example: [vip, 12, '12', true, ~]}
                      place: {type: object, example: {ville: Orléans, "n°": 1.50}}
                      motif: {type: string, default: '', example: ' ', description: '  '}
                      fees: {type: object, default: {ref: fr-0}, example: {ref: fr-1, cost: 12}, description: Frais, properties: {ref: {type: string}, cost: {type: integer}}}
                      payment: {type: object, properties: {ref: {type: string}}}
                      help: {type: object, example: {aide: "Voir\nriskScore"}}
                      until: {type: string, default: null, examples: ['2026-12-31', demain]}
            responses:
              '201':
                description: Le remboursement
                content:
                  application/json:
                    schema:
                      type: object
                      properties:
                        id: {type: string, description: "Identifiant,\nstable", example: rf_1}
                        state: {type: string, default: pending, deprecated: true}
                        seen: {type: string, example: "a\nsecret · chaîne · requis"}
      components:
        parameters:
          Size: {name: size, in: query, description: Une taille, example: 20, schema: {type: integer}}
        examples:
          Deux: {value: 2}
        schemas:
          Card: {type: string, description: Une carte, example: '4970'}
      """

  @AC-01 @walking-skeleton @happy-path
  Scenario Outline: S1_Karim lit la description, la valeur par défaut et l'exemple du contrat
    When Karim ouvre la page de refunds.create
    Then il lit pour « <champ> » la description « <description> », le défaut « <défaut> » et l'exemple « <exemple> »

    Examples:
      | champ    | description                                  | défaut | exemple |
      | amount   | Montant en centimes, qui entre dans riskScore |        |         |
      | currency |                                              | EUR    | USD     |

  @AC-01 @edge
  Scenario Outline: S2_Le texte le plus proche du champ l'emporte, et chaque valeur se lit comme elle est écrite
    When Karim ouvre la page de refunds.create
    Then il lit pour « <champ> » la description « <description> », le défaut « <défaut> » et l'exemple « <exemple> »

    Examples:
      | champ | description         | défaut | exemple                       |
      | trace | Suivi du parcours   | aucun  | abc-1                         |
      | size  | Remboursements par page |     | 20                            |
      | page  | Numéro de page      |        | 2                             |
      | card  | Carte à rembourser  |        | 4970                          |
      | tags  |                     | []     | ["vip",12,"12",true,null]     |
      | place |                     |        | {"ville":"Orléans","n°":1.50} |
      | motif |                     | ""     | " "                           |
      | until |                     | null   | 2026-12-31                    |

  @AC-02
  Scenario: S3_Un champ abandonné se voit
    When Karim ouvre la page de refunds.create
    Then seul « legacyReason » est abandonné dans la requête

  @AC-03
  Scenario: S4_Ce que le contrat ne dit pas n'est pas inventé
    When Karim ouvre la page de refunds.create
    Then il ne lit rien de plus pour « note »
    And son agent lit exactement pour « note » :
      """
      Champ : note
      Type : chaîne
      Règle : facultatif
      """

  @AC-04
  Scenario: S5_L'agent lit la même chose que la page
    When Karim ouvre la page de refunds.create
    Then son agent lit exactement pour « currency » :
      """
      Champ : currency
      Type : chaîne
      Règle : facultatif
      Par défaut : EUR
      Exemple du contrat : USD
      """
    And son agent lit exactement pour « legacyReason · Abandonné » :
      """
      Champ : legacyReason · Abandonné
      Type : chaîne
      Règle : facultatif
      """
    And son agent lit exactement pour « trace · en-tête » :
      """
      Champ : trace · en-tête
      Type : chaîne
      Règle : facultatif
      Description : Suivi du parcours
      Par défaut : aucun
      Exemple du contrat : abc-1
      """

  @AC-04
  Scenario: S6_Les champs d'une réponse disent la même chose
    When Karim ouvre la page de refunds.create
    Then son agent lit exactement la réponse 201 :
      """
      Réponse · 201
      Le remboursement
      objet
      id · chaîne · facultatif · Exemple du contrat : rf_1
        Identifiant,
        stable
      state · Abandonné · chaîne · facultatif · Par défaut : pending
      seen · chaîne · facultatif · Exemple du contrat : a
        secret · chaîne · requis
      """

  @AC-05 @security
  Scenario: S7_Un texte ne révèle pas un champ masqué
    Given Inès, de payments-team, masque « riskScore » de la requête
    When Léa, de Lumen Bank, ouvre la page de refunds.create
    Then elle lit « amount » sans rien de plus, et « currency » comme Karim
    And riskScore n'apparaît ni sur sa page ni dans son Markdown
    And Inès lit que 2 textes sont retirés

  @AC-05 @security @edge
  Scenario: S9_L'exemple d'un objet ne montre pas la valeur d'un champ masqué qu'il contient
    Given Inès, de payments-team, masque « fees.ref » de la requête
    When Léa, de Lumen Bank, ouvre la page de refunds.create
    Then elle lit « payment.ref », et de « fees » la seule description « Frais »
    And fr- n'apparaît ni sur sa page ni dans son Markdown

  @AC-03 @edge
  Scenario: S8_Un catalogue gardé avant dit que la prochaine passe lira ces textes
    Given une passe faite avant que Foundry garde ces textes
    When Karim ouvre la page de refunds.create
    Then la page et son agent disent qu'ils ne sont pas encore connus
