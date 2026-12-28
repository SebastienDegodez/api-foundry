@operation-schema
Feature: L'agent de Karim lit ce qu'une opération prend et rend avant de l'appeler

  L'agent IA de Karim, développeur du service checkout, demande avec la seule CLI foundry les entrées, les sorties et les
  erreurs d'une opération (P5.3), afin de n'envoyer que des champs et des valeurs qui existent. Tout vient de la page de
  l'opération que le catalogue sert à Karim : une règle écrite en texte dans le contrat reste un texte, à part des bornes, et
  ce que Foundry ne sait pas encore est dit, jamais remplacé par une liste vide. Le document JSON, ses codes de sortie et sa
  cohérence avec la page et son Markdown sont prouvés par les tests d'intégration.

  Background:
    Given acme-payments v2.3.0 de payments-team dans la vue interne du catalogue, dont le contrat dit :
      """
      openapi: 3.0.3
      info: {title: acme-payments, version: 2.3.0}
      paths:
        /payments/{paymentId}:
          get:
            operationId: payments.get
            parameters: [{name: paymentId, in: path, required: true, schema: {type: string}}]
            responses:
              '200': {description: Le paiement, content: {application/json: {schema: {type: object, properties: {status: {type: string}}}}}}
          delete:
            operationId: payments.forget
            parameters:
              - {name: paymentId, in: path, required: true, schema: {type: string}}
              - {name: session, in: cookie, required: true, schema: {type: string}}
            responses:
              default: {description: Tout le reste}
        /payments/{paymentId}/refunds:
          post:
            operationId: refunds.create
            description: Rembourse tout ou partie d'un paiement
            parameters: [{name: paymentId, in: path, required: true, schema: {type: string}}]
            requestBody:
              content:
                application/json:
                  schema:
                    type: object
                    required: [amount, currency]
                    properties:
                      amount: {type: integer, minimum: 1, maximum: 99999999, description: Pas plus que le reste à rembourser}
                      currency: {type: string, enum: [EUR, GBP]}
                      reason: {type: string, enum: [CUSTOMER_REQUEST, DUPLICATE, FRAUD]}
                      tags: {type: array, items: {type: string}}
                      lines: {type: array, items: {type: object, properties: {sku: {type: string}}}}
            responses:
              '201': {description: Le remboursement, content: {application/json: {schema: {type: object, required: [refundId], properties: {refundId: {type: string}, status: {type: string}}}}}}
              '404': {description: Paiement inconnu}
              '422': {description: Refusé, content: {application/json: {schema: {type: object, properties: {code: {type: string, enum: [AMOUNT_EXCEEDS_PAYMENT]}}}}}}
              '503': {description: Service arrêté}
              default: {description: Panne}
      """

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_L'agent lit les entrées, les sorties et les erreurs de refunds.create sans rien appeler
    When l'agent de Karim demande la description de « refunds.create » d'« acme-payments »
    Then il lit l'opération « POST /payments/{paymentId}/refunds » de la version 2.3.0, « Rembourse tout ou partie d'un paiement », qui écrit
    And il lit ces entrées, dans l'ordre du contrat :
      | place | champ       | argument    | type    | requis | règle                              | texte                              |
      | path  | paymentId   | oui         | string  | oui    |                                    |                                    |
      | body  | amount      | oui         | integer | oui    | de 1 à 99999999                    | Pas plus que le reste à rembourser |
      | body  | currency    | oui         | string  | oui    | EUR, GBP                           |                                    |
      | body  | reason      | oui         | string  | non    | CUSTOMER_REQUEST, DUPLICATE, FRAUD |                                    |
      | body  | tags        | par élément | array   | non    |                                    |                                    |
      | body  | lines       | oui         | array   | non    |                                    |                                    |
      | body  | lines[].sku | non         | string  | non    |                                    |                                    |
    And il lit les sorties « 201 (refundId, status) »
    And il lit les erreurs « 404 (), 422 (code), 503 (), default () »

  @AC-03 @edge-case
  Scenario: S2_Une opération sans erreur déclarée a une liste d'erreurs vide
    When l'agent de Karim demande la description de « payments.get » d'« acme-payments »
    Then il lit les sorties « 200 (status) »
    And la liste des erreurs est vide
    And rien n'est signalé

  @AC-03 @edge-case
  Scenario Outline: S3_Ce que Foundry ne sait pas des réponses est dit, jamais remplacé par une liste vide
    Given l'instance <savoir>
    When l'agent de Karim demande la description de « refunds.create » d'« acme-payments »
    Then ni les sorties ni les erreurs ne sont données
    And il est signalé « <signalé> »

    Examples:
      | savoir                                                 | signalé             |
      | n'a pas encore lu les réponses du contrat               | AnswersUnknown      |
      | est plus ancienne que la CLI et ne sert pas de réponses | AnswersNotServed    |

  @AC-03 @edge-case
  Scenario: S4_Les textes que Foundry n'a pas encore lus sont signalés
    Given l'instance n'a pas encore lu les textes des champs
    When l'agent de Karim demande la description de « refunds.create » d'« acme-payments »
    Then il est signalé « TextsUnknown »
    And il lit les sorties « 201 (refundId, status) »

  @edge-case
  Scenario: S5_La réponse default est aussi une sortie quand le contrat ne déclare aucun succès, et un cookie exigé empêche l'appel
    When l'agent de Karim demande la description de « payments.forget » d'« acme-payments »
    Then il lit les sorties « default () »
    And il lit les erreurs « default () »
    And l'opération ne peut pas être appelée par la CLI

  @AC-04 @error-case
  Scenario: S6_Une opération que le contrat en vigueur n'a pas est refusée comme son appel
    When l'agent de Karim demande la description de « refunds.archive » d'« acme-payments »
    Then sa demande est refusée : l'opération « refunds.archive » est inconnue

  @AC-04 @error-case
  Scenario: S7_Une API sans propriétaire ne se décrit pas, comme elle ne s'appelle pas
    Given acme-payments n'a plus de propriétaire
    When l'agent de Karim demande la description de « refunds.create » d'« acme-payments »
    Then sa demande est refusée : « acme-payments » n'a pas de propriétaire
