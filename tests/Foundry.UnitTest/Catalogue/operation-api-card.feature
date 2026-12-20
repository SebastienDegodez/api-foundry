@operation-api-card
Feature: Karim lit sur la page d'une opération ce que le contrat, le trafic et l'audit disent de l'API

  Karim, développeur du service checkout, lit sur la page d'une opération la fiche de son API, comme la maquette
  (docs/portal/maquettes/portal-api.png) : son propriétaire, son contrat (le dépôt lié qui le porte et la version en
  vigueur), ses opérations observées dans le trafic de recette, le résumé daté de son dernier audit et la date de la
  dernière passe (FR-102, NFR-03). Un champ que la version en vigueur a ajouté à la requête de l'opération porte cette
  version (FR-301) : Foundry le lit dans la comparaison fusionnée qui a livré cette version, gardée jusqu'à la version
  suivante. La carte des champs écrit les écarts contrat / trafic de l'opération, datés, que Foundry sert déjà à la page ;
  jamais un verdict, jamais « conforme ». Comme toute page du portail, elle montre ce que la dernière passe a gardé,
  jamais une valeur du trafic.

  Background:
    Given l'administrateur lie le dépôt « acme/payments-contracts » à payments-team
    And acme-payments v2.4.1 importée dans Microcks le 2026-12-01 à 08:00 par l'importeur du dépôt « acme/payments-contracts »

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim lit sur la fiche d'acme-payments son propriétaire et son contrat, le dépôt lié et la version en vigueur
    Given une passe du catalogue faite le 2026-12-09 à 10:40
    When Karim ouvre la page de refunds.create d'acme-payments
    Then la fiche de l'API montre le propriétaire « payments-team » et le contrat « acme/payments-contracts » en version « 2.4.1 »
    And la fiche de l'API est datée de la passe du 2026-12-09 à 10:40

  @AC-01 @edge-case
  Scenario: S2_Karim lit sur la fiche d'une API commune sa version en vigueur, sans dépôt, aucun dépôt lié ne la portant
    Given geo-referential v1.3.0 importée dans Microcks le 2026-12-09 à 09:40 par l'importeur du dépôt « acme/geo-contracts », lié à aucune équipe
    And une passe du catalogue faite le 2026-12-09 à 10:40
    When Karim ouvre la page de geo-referential
    Then la fiche de l'API montre le contrat en version « 1.3.0 », sans dépôt

  @AC-03 @walking-skeleton @happy-path
  Scenario: S3_Karim voit « v3.0.0 » sur metadata, le champ que la version en vigueur a ajouté à la requête de refunds.create
    Given la PR n°42 ouverte sur le dépôt « acme/payments-contracts », de tête « a1b2c3d », modifie le fichier de contrat « acme-payments.yaml » pour proposer acme-payments v3.0.0, qui retire reason de la réponse de refunds.create, ajoute metadata, facultatif, à sa requête et ajoute la valeur PARTIALLY_REFUNDED à l'énumération status de refunds.get
    And une passe du catalogue faite le 2026-12-09 à 09:50
    And la PR n°42 est fusionnée le 2026-12-10 à 14:05
    And acme-payments v3.0.0 importée dans Microcks le 2026-12-10 à 14:10 par l'importeur du dépôt « acme/payments-contracts »
    And une passe du catalogue faite le 2026-12-10 à 14:15
    When Karim ouvre la page de refunds.create d'acme-payments
    Then les champs de refunds.create ajoutés par la version en vigueur « 3.0.0 » sont :
      | champ    | où   |
      | metadata | body |

  @AC-03 @edge-case
  Scenario: S4_Karim ne voit aucune version sur les champs de refunds.create tant que la version proposée n'est pas en vigueur
    Given la PR n°42 ouverte sur le dépôt « acme/payments-contracts », de tête « a1b2c3d », modifie le fichier de contrat « acme-payments.yaml » pour proposer acme-payments v3.0.0, qui retire reason de la réponse de refunds.create, ajoute metadata, facultatif, à sa requête et ajoute la valeur PARTIALLY_REFUNDED à l'énumération status de refunds.get
    And une passe du catalogue faite le 2026-12-09 à 09:50
    When Karim ouvre la page de refunds.create d'acme-payments
    Then aucun champ de refunds.create ne porte de version

  @AC-03 @edge-case
  Scenario: S5_Karim ne voit aucune version sur les champs d'une opération que la version en vigueur n'a pas changée
    Given la PR n°42 ouverte sur le dépôt « acme/payments-contracts », de tête « a1b2c3d », modifie le fichier de contrat « acme-payments.yaml » pour proposer acme-payments v3.0.0, qui retire reason de la réponse de refunds.create, ajoute metadata, facultatif, à sa requête et ajoute la valeur PARTIALLY_REFUNDED à l'énumération status de refunds.get
    And une passe du catalogue faite le 2026-12-09 à 09:50
    And la PR n°42 est fusionnée le 2026-12-10 à 14:05
    And acme-payments v3.0.0 importée dans Microcks le 2026-12-10 à 14:10 par l'importeur du dépôt « acme/payments-contracts »
    And une passe du catalogue faite le 2026-12-10 à 14:15
    When Karim ouvre la page de refunds.get d'acme-payments
    Then aucun champ de refunds.get ne porte de version
