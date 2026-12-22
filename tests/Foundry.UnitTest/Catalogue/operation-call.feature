@operation-call
Feature: Karim appelle une opération du catalogue depuis son terminal, sur le mock de l'API

  Karim, développeur du service checkout, appelle avec la seule CLI foundry une opération de n'importe quelle API de la
  vue interne du catalogue (FR-501). Il nomme l'opération par l'operationId du contrat, comme foundry client generate --ops.
  La requête est construite depuis les champs et les types du contrat, puis envoyée au seul mock Microcks de l'API, sans
  qu'il ait à le demander (FR-502). Une opération inconnue, une API sans propriétaire ou un argument que le contrat ne
  prend pas sont refusés avant tout envoi. La ligne affichée par la CLI et son code de sortie sont prouvés contre un vrai
  Microcks par les tests d'intégration.

  Background:
    Given acme-payments v2.3.0 de payments-team dans la vue interne du catalogue, avec son mock

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim crée un remboursement sur le mock d'acme-payments sans donner de cible
    Given le mock d'acme-payments répond 201 « {"refundId":"rf_7Hk2Qa","status":"ACCEPTED"} » à « POST /payments/pay_31Fz9c/refunds » avec « {"amount":2500,"currency":"EUR","reason":"CUSTOMER_REQUEST"} »
    When Karim appelle « acme-payments » « refunds.create » avec « pay_31Fz9c --amount 2500 --currency EUR --reason CUSTOMER_REQUEST »
    Then il reçoit la réponse 201 « {"refundId":"rf_7Hk2Qa","status":"ACCEPTED"} »

  @AC-02 @happy-path
  Scenario: S2_Karim lit les points d'un client sur le mock d'acme-loyalty, une API d'une autre équipe
    Given acme-loyalty v1.0.0 de loyalty-team dans la vue interne du catalogue, avec son mock
    And le mock d'acme-loyalty répond 200 « {"customerId":"cus_8Lq2","points":1250} » à « GET /customers/cus_8Lq2/points » sans corps
    When Karim appelle « acme-loyalty » « points.get » avec « cus_8Lq2 »
    Then il reçoit la réponse 200 « {"customerId":"cus_8Lq2","points":1250} »

  @AC-03 @error-case
  Scenario: S3_Karim appelle une opération que le contrat en vigueur n'a pas
    When Karim appelle « acme-payments » « refunds.archive » avec « pay_31Fz9c »
    Then l'appel est refusé : l'opération « refunds.archive » est inconnue
    And le mock n'a rien reçu

  @AC-01 @error-case
  Scenario: S4_Une API sans propriétaire n'est pas appelable
    Given acme-payments n'a plus de propriétaire
    When Karim appelle « acme-payments » « refunds.create » avec « pay_31Fz9c --amount 2500 --currency EUR --reason CUSTOMER_REQUEST »
    Then l'appel est refusé : « acme-payments » n'a pas de propriétaire
    And le mock n'a rien reçu

  @AC-01 @error-case
  Scenario Outline: S5_Un argument que le contrat ne prend pas est refusé avant tout envoi
    When Karim appelle « acme-payments » « refunds.create » avec « <arguments> »
    Then l'appel est refusé : « <refusé> » est « <défaut> »
    And le mock n'a rien reçu

    Examples:
      | arguments                                                              | refusé      | défaut     |
      | --amount 2500 --currency EUR --reason CUSTOMER_REQUEST                 | <paymentId> | Missing    |
      | pay_31Fz9c pay_2 --amount 2500 --currency EUR --reason FRAUD           | pay_2       | Unexpected |
      | pay_31Fz9c --amount 2500 --reason CUSTOMER_REQUEST                     | --currency  | Missing    |
      | pay_31Fz9c --amount 2500 --currency EUR --reason FRAUD --target prod   | --target    | Unknown    |
      | pay_31Fz9c --amount 25.00 --currency EUR --reason CUSTOMER_REQUEST     | --amount    | NotOfKind  |
      | pay_31Fz9c --amount 0 --currency EUR --reason CUSTOMER_REQUEST         | --amount    | TooLow     |
      | pay_31Fz9c --amount 100000000 --currency EUR --reason CUSTOMER_REQUEST | --amount    | TooHigh    |
      | pay_31Fz9c --amount 2500 --currency EUR --reason BECAUSE               | --reason    | NotListed  |
