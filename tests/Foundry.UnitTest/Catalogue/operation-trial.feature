@operation-trial
Feature: Karim essaie une opération sur son mock depuis sa page, pré-remplie par un exemple relu

  Karim, développeur du service checkout, essaie refunds.create d'acme-payments depuis sa page, pré-remplie par l'un de
  ses exemples relus et livrés, contre le mock Microcks de l'API, seule cible proposée, afin de voir une vraie réponse de
  l'API avant d'écrire une ligne de code (FR-104, FR-105). La requête de l'exemple s'affiche en lecture seule et part
  telle quelle ; Foundry la relaie au mock à l'adresse que la projection donne, aucune autre, et montre la réponse du
  mock telle quelle, ou « mock injoignable » sans aucune réponse : Foundry ne sert ni ne fabrique aucune réponse. Un
  exemple accepté par la règle automatique de l'équipe est « non relu » et ne pré-remplit pas l'essai.

  Background:
    Given acme-payments v2.3.0, de payments-team, importée dans Microcks, dont le mock est à l'adresse « https://microcks.acme.internal/rest/acme-payments/2.3.0 »

  @AC-04 @walking-skeleton @edge-case
  Scenario: S1_Karim ne voit proposer pour l'essai de refunds.create que l'exemple relu, jamais celui marqué « non relu »
    Given « remboursement-nominal » de refunds.create relu par Inès le 2027-01-05 et livré
    And « remboursement-partiel » de refunds.create livré après acceptation par la règle automatique de payments-team, marqué « non relu »
    And Microcks a importé la requête de « remboursement-nominal » : paymentId pay_31Fz9c, amount 4990, currency EUR
    And Microcks a importé la requête de « remboursement-partiel » : paymentId pay_31Fz9c, amount 2500, currency EUR
    When Karim ouvre la liste des exemples proposés pour l'essai de refunds.create
    Then « remboursement-nominal » est proposé
    And « remboursement-partiel » n'est pas proposé

  @AC-02 @happy-path
  Scenario: S2_Karim ne se voit proposer que le mock d'acme-payments pour cible de l'essai de refunds.create
    Given « remboursement-nominal » de refunds.create relu par Inès le 2027-01-05 et livré
    And Microcks a importé la requête de « remboursement-nominal » : paymentId pay_31Fz9c, amount 4990, currency EUR
    When Karim ouvre le panneau « Essayer » de refunds.create
    Then la cible affichée est l'adresse du mock d'acme-payments « https://microcks.acme.internal/rest/acme-payments/2.3.0 »
    And aucune autre cible n'est proposée : ni recette, ni production, ni adresse saisie à la main

  @AC-01 @happy-path
  Scenario Outline: S3_Karim essaie refunds.create pré-rempli par un exemple relu et voit la réponse que le mock renvoie
    Given « <exemple> » de refunds.create relu par Inès le 2027-01-05 et livré
    And Microcks a importé la requête de « <exemple> » : paymentId pay_31Fz9c, amount <amount>, currency <currency>
    And le mock d'acme-payments répond à « <exemple> » <réponse du mock>
    And Karim a choisi sur la page de refunds.create l'exemple relu « <exemple> », qui pré-remplit l'essai avec amount <amount> (entier en centimes) et currency <currency>
    When Karim clique « Essayer »
    Then la page indique pour cible l'adresse du mock d'acme-payments « https://microcks.acme.internal/rest/acme-payments/2.3.0 »
    And la page montre la réponse renvoyée par le mock, telle quelle : <réponse du mock>

    Examples:
      | exemple               | amount | currency | réponse du mock                                |
      | remboursement-nominal | 4990   | EUR      | le remboursement rf_1042 au statut « pending » |
      | devise-inconnue       | 4990   | XYZ      | l'erreur « unsupported_currency »              |

  @AC-03 @error-case
  Scenario: S4_Karim voit « mock injoignable » et aucune réponse inventée quand le mock d'acme-payments ne répond pas
    Given « remboursement-nominal » de refunds.create relu par Inès le 2027-01-05 et livré
    And Microcks a importé la requête de « remboursement-nominal » : paymentId pay_31Fz9c, amount 4990, currency EUR
    And le mock d'acme-payments ne répond pas
    And Karim a choisi sur la page de refunds.create l'exemple relu « remboursement-nominal », qui pré-remplit l'essai avec amount 4990 (entier en centimes) et currency EUR
    When Karim clique « Essayer »
    Then la page affiche « mock injoignable »
    And aucune réponse n'est affichée
