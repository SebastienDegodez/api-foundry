@operation-trial
Feature: Karim essaie une opération sur son mock depuis sa page, pré-remplie par un exemple relu

  Karim, développeur du service checkout, essaie une opération d'acme-payments depuis sa page, pré-remplie avec un
  exemple relu et livré, contre son mock, pour voir une vraie réponse de l'API avant d'écrire une ligne de code, sans
  risque de toucher la recette ou la production (FR-104, FR-105). Le mock Microcks de l'API est la seule cible proposée.
  La requête vient d'un exemple relu et se lit telle quelle, sans saisie : un exemple accepté par la règle automatique de
  l'équipe est « non relu » et ne pré-remplit pas l'essai. L'essai est relayé par Foundry vers l'adresse du mock, et la
  page montre la réponse du mock telle quelle, ou « mock injoignable » : Foundry ne sert ni ne fabrique aucune réponse.

  Background:
    Given acme-payments v2.3.0, de payments-team, importée dans Microcks, dont le mock est à l'adresse « https://microcks.acme.internal/rest/acme-payments/2.3.0 »
    And le journal des exemples livrés de payments-team, de référence

  @AC-04 @walking-skeleton @edge-case
  Scenario: S1_Karim ne voit proposer pour l'essai de refunds.create que l'exemple relu, jamais celui marqué « non relu »
    Given refunds.create d'acme-payments v2.3.0 avec « remboursement-nominal » relu par Inès le 2027-01-05 et « remboursement-partiel » marqué « non relu »
    And Microcks a importé la requête de chacun de ces exemples :
      | exemple               | paymentId  | amount (entier en centimes) | currency |
      | remboursement-nominal | pay_31Fz9c | 4990                        | EUR      |
      | remboursement-partiel | pay_31Fz9c | 2500                        | EUR      |
    When Karim ouvre la liste des exemples proposés pour l'essai
    Then « remboursement-nominal » est proposé
    And « remboursement-partiel » n'est pas proposé

  @AC-02 @happy-path
  Scenario: S2_Karim ne se voit proposer que le mock d'acme-payments pour cible de l'essai de refunds.create
    Given refunds.create d'acme-payments v2.3.0 avec « remboursement-nominal » relu par Inès le 2027-01-05
    And Microcks a importé la requête de « remboursement-nominal » : paymentId pay_31Fz9c, amount 4990 (entier en centimes), currency EUR
    When Karim ouvre le panneau « Essayer »
    Then la cible affichée est l'adresse du mock d'acme-payments
    And aucune autre cible n'est proposée : ni recette, ni production, ni adresse saisie à la main

  @AC-01 @happy-path
  Scenario Outline: S3_Karim essaie refunds.create pré-rempli par un exemple relu et voit la réponse que le mock renvoie
    Given refunds.create d'acme-payments v2.3.0 avec « <exemple> » relu par Inès le 2027-01-05
    And Microcks a importé la requête de « <exemple> » : paymentId pay_31Fz9c, amount 4990 (entier en centimes), currency <currency>
    And le mock d'acme-payments renvoie pour « <exemple> » <réponse>
    And Karim a choisi l'exemple relu « <exemple> », qui pré-remplit l'essai avec amount 4990 (entier en centimes) et currency <currency>
    When Karim clique « Essayer »
    Then la page indique pour cible l'adresse du mock d'acme-payments
    And la page montre la réponse renvoyée par le mock : <réponse>

    Examples:
      | exemple               | currency | réponse                                        |
      | remboursement-nominal | EUR      | le remboursement rf_1042 au statut « pending » |
      | devise-inconnue       | XYZ      | l'erreur « unsupported_currency »              |

  @AC-03 @error-case
  Scenario: S4_Karim voit « mock injoignable » et aucune réponse inventée quand le mock d'acme-payments ne répond pas
    Given refunds.create d'acme-payments v2.3.0 avec « remboursement-nominal » relu par Inès le 2027-01-05
    And Microcks a importé la requête de « remboursement-nominal » : paymentId pay_31Fz9c, amount 4990 (entier en centimes), currency EUR
    And Karim a choisi l'exemple « remboursement-nominal »
    And le mock d'acme-payments ne répond pas
    When Karim clique « Essayer »
    Then la page affiche « mock injoignable »
    And aucune réponse n'est affichée
