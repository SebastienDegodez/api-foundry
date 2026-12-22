@operation-call @operation-answer
Feature: Karim et son agent savent ce que vaut la réponse d'un appel pour le contrat

  L'agent IA de Karim branche son traitement sur l'issue d'un appel, sans analyser de texte (FR-503) : un succès, une erreur
  que le contrat déclare, avec son statut, son code et son message, ou une réponse que le contrat ne déclare pas. Le code et
  le message viennent de la réponse du mock, jamais de Foundry. La ligne, le document JSON de --json et les codes de sortie
  sont prouvés contre un vrai Microcks par les tests d'intégration.

  Background:
    Given acme-payments v2.3.0 de payments-team dans la vue interne du catalogue, avec son mock

  @AC-01 @AC-02 @happy-path
  Scenario: S1_Un remboursement accepté est un succès
    Given le mock d'acme-payments répond 201 « {"refundId":"rf_7Hk2Qa","status":"ACCEPTED"} » à « POST /payments/pay_31Fz9c/refunds » avec « {"amount":2500,"currency":"EUR","reason":"CUSTOMER_REQUEST"} »
    When Karim appelle « acme-payments » « refunds.create » avec « pay_31Fz9c --amount 2500 --currency EUR --reason CUSTOMER_REQUEST »
    Then il reçoit la réponse 201 « {"refundId":"rf_7Hk2Qa","status":"ACCEPTED"} »
    And la réponse est un succès

  @AC-03 @error-case
  Scenario: S2_Un remboursement au-dessus du reste à rembourser est une erreur déclarée
    Given le mock d'acme-payments répond 422 « {"code":"AMOUNT_EXCEEDS_PAYMENT","message":"le montant dépasse le reste à rembourser"} » à « POST /payments/pay_31Fz9c/refunds » avec « {"amount":90000,"currency":"EUR","reason":"CUSTOMER_REQUEST"} »
    When Karim appelle « acme-payments » « refunds.create » avec « pay_31Fz9c --amount 90000 --currency EUR --reason CUSTOMER_REQUEST »
    Then il reçoit la réponse 422 « {"code":"AMOUNT_EXCEEDS_PAYMENT","message":"le montant dépasse le reste à rembourser"} »
    And la réponse est une erreur déclarée par le contrat, de code « AMOUNT_EXCEEDS_PAYMENT » et de message « le montant dépasse le reste à rembourser »

  @AC-03 @edge-case
  Scenario: S3_Une erreur déclarée dont le corps ne donne ni code ni message est dite sans eux
    Given acme-loyalty v1.0.0 de loyalty-team dans la vue interne du catalogue, avec son mock
    And le mock d'acme-loyalty répond 404 « {"error":"unknown_customer"} » à « GET /customers/cus_8Lq2/points » sans corps
    When Karim appelle « acme-loyalty » « points.get » avec « cus_8Lq2 »
    Then il reçoit la réponse 404 « {"error":"unknown_customer"} »
    And la réponse est une erreur déclarée par le contrat, sans code ni message

  @AC-04 @error-case
  Scenario Outline: S4_Une réponse que le contrat de refunds.create ne déclare pas est dite non déclarée
    Given le mock d'acme-payments répond <statut> « {"code":"X","message":"y"} » à « POST /payments/pay_31Fz9c/refunds » avec « {"amount":2500,"currency":"EUR","reason":"CUSTOMER_REQUEST"} »
    When Karim appelle « acme-payments » « refunds.create » avec « pay_31Fz9c --amount 2500 --currency EUR --reason CUSTOMER_REQUEST »
    Then il reçoit la réponse <statut> « {"code":"X","message":"y"} »
    And la réponse n'est pas déclarée par le contrat

    Examples:
      | statut |
      | 500    |
      | 409    |
      | 200    |
