@operation-example-exchanges
Feature: Claire lit la requête et la réponse de chaque exemple d'une opération

  Claire, QA de payments-team, lit sur la page de refunds.create d'acme-payments la requête et la réponse de chacun de ses
  exemples relus et livrés, afin de bâtir ses scénarios sans ouvrir le dépôt (FR-104). Chaque exemple a son onglet, nommé
  par l'exemple et, pour une erreur, par son statut ; la requête et la réponse sont celles que Microcks a importées de
  l'exemple livré, telles quelles, jamais une valeur du trafic (NFR-02). Les faits de l'exemple, rejoué dans Microcks,
  technique, provenance des valeurs et relecteur, l'accompagnent.

  Background:
    Given acme-payments v2.3.0, de payments-team, importée dans Microcks

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Claire lit la requête et la réponse 201 de l'exemple « remboursement-partiel » de refunds.create
    Given « remboursement-partiel » de refunds.create, nominal, relu par Inès le 2027-01-05 et livré
    And Microcks a importé de « remboursement-partiel » la requête {"amount":2500,"currency":"EUR","refundReason":"CUSTOMER_REQUEST"} et la réponse 201 {"refundId":"rf_7HK2Qa","amount":2500,"status":"ACCEPTED"}
    When Claire ouvre la page de refunds.create
    Then l'exemple « remboursement-partiel » montre la requête {"amount":2500,"currency":"EUR","refundReason":"CUSTOMER_REQUEST"}
    And l'exemple « remboursement-partiel » montre la réponse 201 {"refundId":"rf_7HK2Qa","amount":2500,"status":"ACCEPTED"}

  @AC-01 @happy-path
  Scenario: S2_Claire lit la réponse 422 de l'exemple d'erreur « montant-trop-eleve », nommé par son statut
    Given « montant-trop-eleve » de refunds.create, erreur 422, relu par Inès le 2027-01-05 et livré
    And Microcks a importé de « montant-trop-eleve » la requête {"amount":99999999,"currency":"EUR"} et la réponse 422 {"error":"amount_too_high"}
    When Claire ouvre la page de refunds.create
    Then l'exemple « montant-trop-eleve » est une erreur de statut 422
    And l'exemple « montant-trop-eleve » montre la réponse 422 {"error":"amount_too_high"}

  @AC-02 @happy-path
  Scenario: S3_Claire lit les faits de l'exemple : technique, provenance des valeurs et relecteur
    Given « remboursement-partiel » de refunds.create, nominal, relu par Inès le 2027-01-05 et livré, de technique « equivalence-partition » et de valeurs vues dans le trafic de recette
    And Microcks a importé de « remboursement-partiel » la requête {"amount":2500,"currency":"EUR","refundReason":"CUSTOMER_REQUEST"} et la réponse 201 {"refundId":"rf_7HK2Qa","amount":2500,"status":"ACCEPTED"}
    When Claire ouvre la page de refunds.create
    Then l'exemple « remboursement-partiel » a pour faits la technique « equivalence-partition », la provenance « traffic » et le relecteur Inès le 2027-01-05

  @AC-03 @edge-case
  Scenario: S4_Claire ne lit que les valeurs de l'exemple livré, jamais celles d'un exemple non relu
    Given « remboursement-partiel » de refunds.create, nominal, relu par Inès le 2027-01-05 et livré
    And « remboursement-auto » de refunds.create livré après acceptation par la règle automatique de payments-team
    And Microcks a importé de « remboursement-partiel » la requête {"amount":2500,"currency":"EUR","refundReason":"CUSTOMER_REQUEST"} et la réponse 201 {"refundId":"rf_7HK2Qa","amount":2500,"status":"ACCEPTED"}
    And Microcks a importé de « remboursement-auto » la requête {"amount":4100,"currency":"EUR"} et la réponse 201 {"refundId":"rf_9Ab"}
    When Claire ouvre la page de refunds.create
    Then aucune valeur de « remboursement-auto » ne figure sur la page
    And l'exemple « remboursement-auto » ne montre ni requête ni réponse
