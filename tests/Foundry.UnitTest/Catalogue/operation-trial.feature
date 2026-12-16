@operation-trial
Feature: Karim essaie une opération sur son mock depuis sa page, pré-remplie par un exemple relu

  Karim, développeur du service checkout, essaie refunds.create d'acme-payments depuis sa page avant d'écrire une ligne
  de code, sans risque de toucher la recette ou la production (FR-104, FR-105). Il choisit l'un des exemples relus et
  livrés de l'opération, qui pré-remplit l'essai en lecture seule, et l'envoie au mock Microcks de l'API, seule cible
  proposée : l'essai est relayé par Foundry vers l'adresse du mock que la passe du catalogue a gardée, et nulle part
  ailleurs. La page montre la réponse du mock telle quelle ; un mock qui ne répond pas donne « mock injoignable » et
  aucune réponse : Foundry ne sert ni ne fabrique aucune réponse. Un exemple accepté par la règle automatique de l'équipe
  est « non relu » et ne pré-remplit pas l'essai.

  Background:
    Given acme-payments v2.3.0, de payments-team, importée dans Microcks, dont le mock est à l'adresse « https://microcks.acme.internal/rest/acme-payments/2.3.0 »
    And l'exemple « remboursement-nominal » de refunds.create, relu par Inès le 2027-01-05 et livré, que Microcks a importé avec paymentId pay_31Fz9c, amount 4990 (entier en centimes) et currency EUR
    And l'exemple d'erreur « devise-inconnue » de refunds.create, relu par Inès le 2027-01-05 et livré, que Microcks a importé avec paymentId pay_31Fz9c, amount 4990 (entier en centimes) et currency XYZ

  @AC-04 @walking-skeleton @edge-case
  Scenario: S1_Karim ne voit proposer pour l'essai de refunds.create que l'exemple relu, jamais celui marqué « non relu »
    Given l'exemple « remboursement-partiel » de refunds.create, accepté par la règle automatique de payments-team, marqué « non relu » et livré, que Microcks a importé avec paymentId pay_31Fz9c, amount 2500 (entier en centimes) et currency EUR
    When Karim ouvre la liste des exemples proposés pour l'essai de refunds.create
    Then « remboursement-nominal » est proposé
    And « remboursement-partiel » n'est pas proposé

  @AC-02 @happy-path
  Scenario: S2_Karim ne se voit proposer que le mock d'acme-payments pour cible de l'essai de refunds.create
    Given la page de refunds.create d'acme-payments v2.3.0
    When Karim ouvre le panneau « Essayer »
    Then la cible affichée est l'adresse du mock d'acme-payments
    And aucune autre cible n'est proposée : ni recette, ni production, ni adresse saisie à la main

  @AC-01 @happy-path
  Scenario Outline: S3_Karim essaie refunds.create pré-rempli par un exemple relu et voit la réponse que le mock renvoie
    Given le mock d'acme-payments renvoie <réponse> à l'exemple « <exemple> »
    And la page de refunds.create d'acme-payments v2.3.0, où Karim a choisi l'exemple relu « <exemple> », qui pré-remplit l'essai avec <valeurs>
    When Karim clique « Essayer »
    Then la page indique pour cible l'adresse du mock d'acme-payments
    And la page montre la réponse renvoyée par le mock, telle quelle : <réponse>

    Examples:
      | exemple               | valeurs                                                                 | réponse                                         |
      | remboursement-nominal | paymentId pay_31Fz9c, amount 4990 (entier en centimes) et currency EUR | le remboursement rf_1042 au statut « pending » |
      | devise-inconnue       | paymentId pay_31Fz9c, amount 4990 (entier en centimes) et currency XYZ | l'erreur « unsupported_currency »               |

  @AC-03 @error-case
  Scenario: S4_Karim voit « mock injoignable » et aucune réponse inventée quand le mock d'acme-payments ne répond pas
    Given le mock d'acme-payments ne répond pas
    And la page de refunds.create d'acme-payments v2.3.0, où Karim a choisi l'exemple relu « remboursement-nominal »
    When Karim clique « Essayer »
    Then la page affiche « mock injoignable »
    And aucune réponse n'est affichée
