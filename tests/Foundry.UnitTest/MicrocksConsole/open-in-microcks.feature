@open-in-microcks
Feature: Karim ouvre dans Microcks l'opération qu'il lit dans le portail

  Microcks donne la commande curl de chaque exemple : la page d'une opération y mène, sur l'exemple choisi, sans la refaire
  (PRD du portail, P1.4 et principe 2). Un partenaire ne lit jamais l'adresse du Microcks interne.

  Background:
    Given acme-payments 2.3.0, de payments-team, et ses exemples « remboursement-nominal » et « devise inconnue » lus dans Microcks
    And l'exemple « remboursement-livré » d'acme-payments, que Microcks n'a pas encore importé

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Le lien ouvre l'opération dépliée
    Given Foundry relié au Microcks « https://microcks.acme.internal/ »
    When Karim ouvre la page de refunds.create
    Then « Ouvrir dans Microcks » mène à « https://microcks.acme.internal/#/services/acme-payments:2.3.0?operation=POST%20%2Fpayments%2F%7BpaymentId%7D%2Frefunds »

  @AC-02
  Scenario: S2_Le lien suit l'exemple choisi, chaque partie de l'adresse encodée
    Given Foundry relié au Microcks « https://acme.internal/microcks »
    When Karim ouvre la page de refunds.create
    Then l'exemple « devise inconnue » mène à « https://acme.internal/microcks/#/services/acme-payments:2.3.0?operation=POST%20%2Fpayments%2F%7BpaymentId%7D%2Frefunds&exchange=devise%20inconnue »
    And l'exemple « remboursement-livré » n'a pas d'adresse à lui

  @AC-03
  Scenario: S3_Sans Microcks, aucun lien
    Given Foundry sans Microcks
    When Karim ouvre la page de refunds.create
    Then ni l'opération ni ses exemples n'ont d'adresse dans Microcks

  @AC-04 @security
  Scenario: S4_Léa, partenaire, ne lit ni lien vers Microcks ni son adresse
    Given Foundry relié au Microcks « https://microcks.acme.internal/ »
    When Léa, de Lumen Bank, ouvre la page de refunds.create
    Then ni sa page ni son Markdown ne disent « microcks »
