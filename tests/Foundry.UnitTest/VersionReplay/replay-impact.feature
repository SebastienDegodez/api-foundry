@replay-impact
Feature: Inès voit ce qui casse d'après le rejeu exécuté par Microcks contre le mock de la nouvelle version

  Inès, propriétaire d'acme-payments chez payments-team, veut voir, par opération, ce qui échoue quand Microcks rejoue
  les exemples vérifiés et le trafic de la version précédente contre le mock de la nouvelle, afin de savoir avant la
  fusion ce que la nouvelle version casse réellement chez ses consommateurs (FR-302). La CI de l'équipe lance le test
  Microcks « rejeu-<version précédente> » contre le mock de la nouvelle version ; Foundry ne rejoue rien, n'écrit rien
  dans Microcks et lit seulement le résultat, en GET, avec son compte de service en lecture seule. Les exemples rejoués
  portent le préfixe « ex- », les échantillons de trafic le préfixe « trafic- » et les appels qu'ils représentent (Q5).
  La colonne « Impact rejoué » de la page « Changements » montre des comptes datés, ou « compatible », jamais une valeur
  (NFR-02), et la page est signalée « ancienne » au-delà du seuil d'ancienneté (NFR-03).

  Background:
    Given acme-payments v2.3.0 en vigueur chez payments-team, et la PR n°42 du dépôt « acme/payments-contracts » qui propose acme-payments v3.0.0, qui change refunds.create et refunds.get
    And la PR de rejeu de la v3.0.0 ouverte le 2026-12-10
    And le seuil d'ancienneté est de 7 jours

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Inès voit dans la colonne « Impact rejoué » les 17 exemples sur 61 de refunds.create qui échouent, datés du test
    Given un test Microcks lancé par la CI de payments-team le 2026-12-11 à 10:42 contre le mock d'acme-payments v3.0.0, où 17 des 61 exemples de refunds.create échouent
    When Inès ouvre la page « Changements » d'acme-payments
    Then la colonne « Impact rejoué » de refunds.create montre « 17 exemples sur 61 échouent »
    And le résultat porte la date du test, 2026-12-11 10:42

  @AC-02 @happy-path
  Scenario: S2_Inès voit les 4 échantillons de trafic sur 12 de refunds.create refusés, avec les 1 530 appels qu'ils représentent
    Given un test Microcks où 4 des 12 échantillons de trafic de refunds.create, représentant 1 530 appels, sont refusés par le mock v3.0.0
    When Inès ouvre la page « Changements » d'acme-payments
    Then la colonne « Impact rejoué » de refunds.create montre « 4 échantillons de trafic sur 12 refusés (400), représentant 1 530 appels »

  @AC-03 @happy-path
  Scenario: S3_Inès voit refunds.get « compatible » quand tout son rejeu réussit, daté du test
    Given un test Microcks où les 23 exemples et les 6 échantillons de trafic de refunds.get réussissent
    When Inès ouvre la page « Changements » d'acme-payments
    Then la colonne « Impact rejoué » de refunds.get montre « compatible », daté du test

  @AC-04 @edge-case
  Scenario: S4_Inès ne lit sur la page « Changements » que des comptes, aucune valeur rejouée
    Given un rejeu dont un exemple qui échoue porte pay_31Fz9c et un échantillon refusé porte une valeur synthétique d'IBAN
    When Inès ouvre la page « Changements » d'acme-payments
    Then la page ne montre que des comptes
    And ni pay_31Fz9c ni aucune valeur d'échantillon de trafic n'apparaît

  @AC-05 @edge-case
  Scenario: S5_Inès voit la page signalée « ancienne » quand le dernier test date de plus de 7 jours
    Given le seuil d'ancienneté est de 7 jours et le dernier test Microcks date du 2026-12-11 à 10:42
    When Inès ouvre la page « Changements » d'acme-payments le 2026-12-20
    Then la colonne garde « 17 exemples sur 61 échouent · 2026-12-11 10:42 »
    And la page est signalée « ancienne »
