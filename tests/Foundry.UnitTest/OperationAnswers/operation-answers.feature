@operation-answers
Feature: Karim lit les champs de chaque réponse d'une opération, avec leur type et leurs règles

  La page d'une opération décrit chaque réponse que le contrat déclare, comme elle décrit la requête : ses champs, leur type
  et leurs règles. Une liste montre les champs d'un de ses éléments ; une réponse sans contenu et une réponse que Foundry n'a
  pas pu lire se disent, et ne se confondent pas. L'agent lit les mêmes réponses que la page ; un partenaire ne lit jamais un
  champ masqué (PRD du portail, P1.3 et NFR-P05).

  Background:
    Given acme-payments 2.3.0, de payments-team, dont le contrat est :
      """
      openapi: 3.0.3
      info: {title: acme-payments, version: 2.3.0}
      paths:
        /refunds:
          get:
            operationId: refunds.list
            responses:
              '200':
                description: Liste de remboursements
                content: {application/json: {schema: {type: array, items: {$ref: '#/components/schemas/Refund'}}}}
          post:
            operationId: refunds.create
            responses:
              '201':
                description: Le remboursement
                content: {application/json: {schema: {$ref: '#/components/schemas/Refund'}}, text/csv: {schema: {type: string}}}
              '422':
                description: Refusé après le calcul du riskScore
                content: {application/json: {schema: {$ref: '#/components/schemas/Refusal'}}}
        /refunds/{id}:
          delete:
            operationId: refunds.cancel
            responses:
              '204': {description: Annulé}
        /refunds/receipt:
          get:
            operationId: refunds.receipt
            responses:
              '200': {description: Le reçu, content: {text/plain: {schema: {type: string}}}}
              '206': {description: Des numéros, content: {application/json: {schema: {type: array, items: {type: integer}}}}}
              '400': {description: Ailleurs, content: {application/json: {schema: {$ref: 'erreurs.yaml#/Erreur'}}}}
              '404': {$ref: 'erreurs.yaml#/Introuvable'}
              '409': {$ref: '#/components/responses/Conflit'}
              default: {description: Vide, content: {}}
      components:
        responses:
          Conflit: {description: Déjà remboursé, content: {application/json: {schema: {$ref: '#/components/schemas/Refusal'}}}}
        schemas:
          Refund:
            type: object
            required: [id, status]
            properties:
              id: {type: string}
              status: {type: string, enum: [pending, succeeded, failed]}
              createdAt: {type: string, format: date-time}
              riskScore: {type: integer, minimum: 0, maximum: 100}
          Refusal:
            type: object
            required: [code]
            properties:
              code: {type: string}
              message: {type: string}
              field: {type: string, enum: [amount, riskScore]}
              hint: {type: string, pattern: '^riskScore$'}
      """

  @AC-01 @AC-02 @walking-skeleton @happy-path
  Scenario: S1_Karim lit les champs de chaque réponse de refunds.create
    When Karim ouvre la page de refunds.create
    Then les réponses de la page sont :
      | statut | description                         | contenu | champs                                                                                                                        |
      | 201    | Le remboursement                    | objet   | id · chaîne · requis, status · chaîne · requis · parmi pending, succeeded, failed, createdAt · chaîne, date-time · facultatif, riskScore · entier · facultatif · de 0 à 100 |
      | 422    | Refusé après le calcul du riskScore | objet   | code · chaîne · requis, message · chaîne · facultatif, field · chaîne · facultatif · parmi amount, riskScore, hint · chaîne · facultatif · au motif ^riskScore$                                                                          |

  @AC-03
  Scenario: S2_Une liste montre les champs d'un de ses éléments
    When Karim ouvre la page de refunds.list
    Then les réponses de la page sont :
      | statut | description             | contenu                      | champs                                                                                                                        |
      | 200    | Liste de remboursements | Liste, chaque élément : objet | id · chaîne · requis, status · chaîne · requis · parmi pending, succeeded, failed, createdAt · chaîne, date-time · facultatif, riskScore · entier · facultatif · de 0 à 100 |

  @AC-03
  Scenario: S3_Une réponse déclarée sans contenu le dit
    When Karim ouvre la page de refunds.cancel
    Then les réponses de la page sont :
      | statut | description | contenu       | champs |
      | 204    | Annulé      | Aucun contenu |        |

  @AC-03 @edge
  Scenario: S4_Un texte, une liste de valeurs et une réponse illisible ne se confondent pas avec une réponse vide
    When Karim ouvre la page de refunds.receipt
    Then les réponses de la page sont :
      | statut  | description    | contenu                                             | champs                                                |
      | 200     | Le reçu        | chaîne                                              |                                                       |
      | 206     | Des numéros    | Liste, chaque élément : entier                      |                                                       |
      | 400     | Ailleurs       | Foundry n'a pas pu lire cette réponse dans le contrat. |                                                       |
      | 404     |                | Foundry n'a pas pu lire cette réponse dans le contrat. |                                                       |
      | 409     | Déjà remboursé | objet                                               | code · chaîne · requis, message · chaîne · facultatif, field · chaîne · facultatif · parmi amount, riskScore, hint · chaîne · facultatif · au motif ^riskScore$ |
      | default | Vide           | Aucun contenu                                       |                                                       |

  @AC-04
  Scenario Outline: S5_L'agent de Karim lit les mêmes réponses que la page
    When Karim ouvre la page de <opération>
    Then le Markdown que lit son agent dit les mêmes réponses que la page, dans des blocs de texte du contrat

    Examples:
      | opération       |
      | refunds.create  |
      | refunds.list    |
      | refunds.cancel  |
      | refunds.receipt |

  @AC-05 @security
  Scenario Outline: S6_Un champ masqué de la réponse n'apparaît ni sur la page de Léa ni dans son Markdown
    Given Inès, de payments-team, masque « <champ> » de la réponse <statut> de « <clé> »
    When Léa, de Lumen Bank, ouvre la page de <opération>
    Then la réponse <statut> de la page de Léa montre « id, status, createdAt »
    And riskScore n'apparaît ni sur la page de Léa ni dans son Markdown

    Examples:
      | opération      | clé           | statut | champ        |
      | refunds.create | POST /refunds | 201    | riskScore    |
      | refunds.list   | GET /refunds  | 200    | [].riskScore |

  @AC-05
  Scenario: S7_Sans masque, Léa lit les mêmes réponses que Karim
    When Léa, de Lumen Bank, ouvre la page de refunds.create
    Then la page de Léa et son Markdown disent les mêmes réponses que la page de Karim

  @edge
  Scenario: S8_Un catalogue gardé avant cette lecture le dit jusqu'à la passe suivante
    Given une passe faite avant que Foundry garde le contenu des réponses
    When Karim ouvre la page de refunds.create
    Then la page ne connaît pas encore les réponses, et le Markdown que lit son agent dit « Pas encore connues : la prochaine passe du catalogue les lit. »

  @AC-05 @security
  Scenario: S9_Une règle qui cite un champ masqué est retirée, et l'équipe lit combien de textes le sont
    Given Inès, de payments-team, masque « riskScore » de la réponse 201 de « POST /refunds »
    When Léa, de Lumen Bank, ouvre la page de refunds.create
    Then la réponse 422 de la page de Léa montre « code, message, field, hint »
    And riskScore n'apparaît ni sur la page de Léa ni dans son Markdown
    And Inès lit que 5 textes sont retirés

  @AC-05 @security
  Scenario Outline: S10_Le masque d'un champ suit la liste que la version suivante met dans un objet, ou en sort
    Given le contrat de refunds.list répond <avant>
    And Inès, de payments-team, masque « <champ> » de la réponse 200 de « GET /refunds »
    And le contrat de refunds.list répond <après>
    When Léa, de Lumen Bank, ouvre la page de refunds.list
    Then riskScore n'apparaît ni sur la page de Léa ni dans son Markdown

    Examples:
      | avant                 | champ            | après                 |
      | une liste             | [].riskScore     | une liste sous « data » |
      | une liste sous « data » | data[].riskScore | une liste             |
