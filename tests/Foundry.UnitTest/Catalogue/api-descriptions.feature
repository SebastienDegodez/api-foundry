@api-descriptions
Feature: Karim lit en une ligne ce que fait une API et une opération

  Karim, développeur du service checkout, choisit la bonne API sans ouvrir son contrat : sa carte du catalogue montre
  la description de l'API et la page d'une opération sa description, telles que le contrat les écrit
  (info.description, description ou summary de l'opération), jamais inventées ni interprétées (FR-102, FR-103). Ce
  que montre le portail vient de ce que la dernière passe du catalogue a gardé : aucune lecture n'interroge Microcks.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_La carte d'acme-payments montre la description écrite par son contrat
    Given le contrat d'acme-payments 2.3.0, de payments-team, qui décrit l'API « Paiements, remboursements et moyens de paiement des clients. »
    And une passe du catalogue le 2026-12-09 à 10:40
    When Karim ouvre le catalogue
    Then la carte d'acme-payments montre « Paiements, remboursements et moyens de paiement des clients. »

  @AC-02 @happy-path
  Scenario: S2_La page de refunds.create montre la description de l'opération sous son titre
    Given le contrat d'acme-payments 2.3.0, de payments-team, dont refunds.create dit « Rembourse tout ou partie d'un paiement capturé. »
    And une passe du catalogue le 2026-12-09 à 10:40
    When Karim ouvre la page de refunds.create
    Then la page de l'opération montre « Rembourse tout ou partie d'un paiement capturé. »

  @AC-02 @edge-case
  Scenario: S3_Une opération sans description montre son résumé
    Given le contrat d'acme-payments 2.3.0, de payments-team, dont refunds.create n'a que le résumé « Rembourser un paiement »
    And une passe du catalogue le 2026-12-09 à 10:40
    When Karim ouvre la page de refunds.create
    Then la page de l'opération montre « Rembourser un paiement »

  @AC-03 @edge-case
  Scenario: S4_Sans description, la carte d'acme-geo n'en montre aucune
    Given le contrat d'acme-geo 1.0.0, de geo-team, qui ne décrit pas l'API
    And une passe du catalogue le 2026-12-09 à 10:40
    When Karim ouvre le catalogue
    Then la carte d'acme-geo ne montre aucune description

  @AC-03 @edge-case
  Scenario: S5_Sans description ni résumé, la page de l'opération n'en montre aucune
    Given le contrat d'acme-geo 1.0.0, de geo-team, dont places.list ne dit rien
    And une passe du catalogue le 2026-12-09 à 10:40
    When Karim ouvre la page de places.list
    Then la page de l'opération ne montre aucune description

  @AC-04 @edge-case
  Scenario: S6_Une description avec du HTML et du Markdown est gardée telle que le contrat l'écrit
    Given le contrat d'acme-payments 2.3.0, de payments-team, qui décrit l'API « <b>Paiements</b> et **remboursements** <script>alert(1)</script> »
    And une passe du catalogue le 2026-12-09 à 10:40
    When Karim ouvre le catalogue
    Then la carte d'acme-payments montre « <b>Paiements</b> et **remboursements** <script>alert(1)</script> » sans la modifier
