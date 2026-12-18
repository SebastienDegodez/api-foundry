@version-replay
Feature: Inès reçoit en PR, pour chaque nouvelle version proposée de son contrat, les exemples vérifiés de la version précédente prêts à être rejoués

  Inès, propriétaire d'acme-payments chez payments-team, reçoit en PR, pour chaque nouvelle version proposée de son
  contrat, les exemples vérifiés de la version précédente prêts à être rejoués contre le mock de la nouvelle, sans
  réécrire un seul exemple (FR-302). Dès qu'une PR propose une nouvelle version, la passe du catalogue écrit dans git les
  exemples vérifiés de la version en vigueur (relus par l'équipe et rejoués avec succès dans Microcks) comme exemples de
  la nouvelle version, au format APIExamples des exemples livrés de la phase 1, et les propose dans la PR de rejeu du
  dépôt de l'équipe propriétaire, par la forge qui livre déjà les propositions. Foundry n'écrit ni ne lance rien dans
  Microcks : les exemples y arrivent par l'importeur après la fusion, et Foundry lit seulement s'ils sont disponibles sur
  le mock de la nouvelle version. La page « Changements » montre la PR de rejeu datée, son nombre d'exemples, importés ou
  non, la date de sa dernière vérification et le signalement « ancienne » au-delà du seuil d'ancienneté (NFR-03).

  Background:
    Given l'administrateur lie le dépôt « acme/payments-contracts » à payments-team, qui écrit ses PR en français
    And acme-payments v2.4.1 en vigueur, importée par l'importeur du dépôt « acme/payments-contracts », avec les 64 exemples de refunds.create et refunds.get du jeu « acme-payments-2.4.1-examples.yaml », relus par Inès et livrés

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Inès reçoit la PR de rejeu de la v3.0.0 avec les 61 exemples vérifiés de la v2.4.1
    Given acme-payments v2.4.1 en vigueur avec 61 exemples vérifiés
    When Inès ouvre le 2026-12-10 à 09:15 la PR n°42 du dépôt « acme/payments-contracts » qui propose acme-payments v3.0.0
    Then une PR de rejeu « Rejeu acme-payments 3.0.0 » est ouverte dans le dépôt « acme/payments-contracts » de payments-team
    And elle écrit les 61 exemples vérifiés de la v2.4.1 comme exemples de la v3.0.0

  @AC-02 @edge-case
  Scenario: S2_Inès ne reçoit dans la PR de rejeu que les 61 exemples vérifiés, pas les 3 qui n'ont pas encore été rejoués dans Microcks
    Given 64 exemples en v2.4.1, dont 61 vérifiés et 3 relus et livrés mais pas encore rejoués dans Microcks
    When Inès ouvre le 2026-12-10 à 09:15 la PR n°42 du dépôt « acme/payments-contracts » qui propose acme-payments v3.0.0
    Then la PR de rejeu porte les 61 exemples vérifiés
    And les 3 exemples non rejoués n'y figurent pas

  @AC-03 @edge-case
  Scenario: S3_Inès ne voit les exemples de rejeu disponibles qu'une fois présents sur le mock de la v3.0.0, pas dès la fusion
    Given la PR de rejeu de la v3.0.0 ouverte le 2026-12-10 avec 61 exemples, non fusionnée, et la page « Changements » qui montre « PR de rejeu ouverte le 2026-12-10 · 61 exemples, pas encore importés »
    When Inès fusionne la PR de rejeu le 2026-12-10 à 11:02
    Then tant que les 61 exemples ne sont pas disponibles sur le mock de la v3.0.0, la page « Changements » montre toujours « 61 exemples, pas encore importés », y compris à 11:10
    And une fois les 61 exemples disponibles sur le mock de la v3.0.0, à 11:20, la page « Changements » montre « 61 exemples disponibles sur le mock de la v3.0.0 depuis le 2026-12-10 à 11:20 »

  @AC-04 @happy-path
  Scenario: S4_Inès voit sur la page « Changements » la PR de rejeu datée, son nombre d'exemples et son adresse
    Given la PR de rejeu de la v3.0.0 ouverte le 2026-12-10 avec 61 exemples
    When Inès ouvre la page « Changements » d'acme-payments
    Then la page montre « PR de rejeu ouverte le 2026-12-10 · 61 exemples, pas encore importés » avec l'adresse de la PR

  @AC-05 @edge-case
  Scenario: S5_Inès voit la page « Changements » signalée « ancienne » au-delà du seuil d'ancienneté
    Given le seuil d'ancienneté est de 7 jours et la page « Changements » d'acme-payments a été vérifiée pour la dernière fois le 2026-12-20
    When Inès ouvre la page le 2026-12-28
    Then elle affiche « vérifiée le 2026-12-20 »
    And elle est signalée « ancienne »
