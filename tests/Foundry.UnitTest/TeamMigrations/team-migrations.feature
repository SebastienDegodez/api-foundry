@team-migrations
Feature: Inès suit quelles équipes consommatrices d'acme-payments ont migré vers la nouvelle version

  Le panneau « Calendrier » de la page « Changements » compte les équipes consommatrices migrées sur le total, d'après
  les appels de recette comptés par version et par service appelant à chaque passe du catalogue, sur la fenêtre
  d'ancienneté de l'instance, et l'équipe propriétaire voit lesquelles restent sur l'ancienne version, par leurs seuls
  comptes d'appels (FR-305, FR-303, NFR-02). Une équipe est migrée quand aucun de ses services n'a appelé l'ancienne
  version sur la fenêtre (Q1) ; un service mène à l'équipe qui le déclare dans .foundry/services.yaml, un service non
  déclaré compte comme une équipe à part (Q5) ; la version appelée est celle du préfixe du chemin, à défaut celle du
  contrat apparié (Q4) ; seule l'équipe propriétaire voit les noms, les autres le compte (Q3).

  Background:
    Given l'administrateur lie le dépôt « acme/payments-contracts » à payments-team
    And acme-payments v2.4.1 importée dans Microcks le 2026-12-01 à 08:00 par l'importeur du dépôt « acme/payments-contracts »
    And la PR n°42 ouverte sur le dépôt « acme/payments-contracts », de tête « a1b2c3d », modifie le fichier de contrat « acme-payments.yaml » pour proposer acme-payments v3.0.0
    And checkout-team déclare checkout-service, orders-team orders-service, billing-team billing-service, loyalty-team loyalty-batch et fraud-team fraud-service

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Inès voit deux équipes sur cinq migrées vers la v3.0.0
    Given le trafic de recette d'acme-payments compté par une passe du catalogue le 2026-12-09 à 10:20 :
      | service          | version | appels |
      | checkout-service | 3.0.0   | 1 240  |
      | orders-service   | 3.0.0   | 310    |
      | billing-service  | 2.4.1   | 870    |
      | loyalty-batch    | 2.4.1   | 95     |
      | fraud-service    | 2.4.1   | 42     |
    When Inès, de payments-team, ouvre le panneau « Calendrier » de la page « Changements » d'acme-payments
    Then le panneau affiche « 2 / 5 équipes migrées · vérifié le 2026-12-09 à 10:20 »

  @AC-02 @happy-path
  Scenario: S2_Inès voit les équipes restées sur la v2.4.1 par leurs seuls comptes d'appels
    Given le trafic de recette d'acme-payments compté par une passe du catalogue le 2026-12-09 à 10:20 :
      | service         | version | appels |
      | billing-service | 2.4.1   | 870    |
      | loyalty-batch   | 2.4.1   | 95     |
      | fraud-service   | 2.4.1   | 42     |
    And les appels de billing-service portent le champ iban
    When Inès, de payments-team, ouvre le détail des équipes restantes d'acme-payments
    Then billing-team (billing-service, 870 appels sur v2.4.1), loyalty-team (loyalty-batch, 95 appels sur v2.4.1) et fraud-team (fraud-service, 42 appels sur v2.4.1) sont listées comme restant sur l'ancienne version
    And aucune valeur de champ ni corps de requête du trafic n'est montré

  @AC-03 @edge-case
  Scenario: S3_Sans appel vers la v3.0.0, aucune équipe n'est migrée
    Given le trafic de recette d'acme-payments compté par une passe du catalogue le 2026-12-09 à 10:20 :
      | service          | version | appels |
      | checkout-service | 2.4.1   | 1 240  |
      | orders-service   | 2.4.1   | 310    |
      | billing-service  | 2.4.1   | 870    |
      | loyalty-batch    | 2.4.1   | 95     |
      | fraud-service    | 2.4.1   | 42     |
    When Inès, de payments-team, ouvre le panneau « Calendrier » de la page « Changements » d'acme-payments
    Then le panneau affiche « 0 / 5 équipes migrées · vérifié le 2026-12-09 à 10:20 »
    And checkout-team, orders-team, billing-team, loyalty-team et fraud-team sont listées comme restant sur v2.4.1

  @AC-04 @edge-case
  Scenario: S4_billing-team devient migrée quand la passe suivante ne voit plus d'appel à la v2.4.1
    Given le trafic de recette d'acme-payments compté par une passe du catalogue le 2026-12-09 à 10:20 :
      | service          | version | appels |
      | checkout-service | 3.0.0   | 1 240  |
      | orders-service   | 3.0.0   | 310    |
      | billing-service  | 2.4.1   | 870    |
      | loyalty-batch    | 2.4.1   | 95     |
      | fraud-service    | 2.4.1   | 42     |
    And le trafic de recette d'acme-payments compté par une passe du catalogue le 2026-12-10 à 11:20 :
      | service          | version | appels |
      | checkout-service | 3.0.0   | 1 240  |
      | orders-service   | 3.0.0   | 310    |
      | billing-service  | 3.0.0   | 870    |
      | loyalty-batch    | 2.4.1   | 95     |
      | fraud-service    | 2.4.1   | 42     |
    When Inès, de payments-team, ouvre le panneau « Calendrier » de la page « Changements » d'acme-payments
    Then le panneau affiche « 3 / 5 équipes migrées · vérifié le 2026-12-10 à 11:20 »
    And billing-team ne figure plus parmi les équipes restantes

  @AC-05 @edge-case
  Scenario: S5_fraud-team qui appelle encore la v2.4.1 n'est pas comptée comme migrée
    Given le trafic de recette d'acme-payments compté par une passe du catalogue le 2026-12-09 à 10:20 :
      | service          | version | appels |
      | checkout-service | 3.0.0   | 1 240  |
      | orders-service   | 3.0.0   | 310    |
      | billing-service  | 2.4.1   | 870    |
      | loyalty-batch    | 2.4.1   | 95     |
      | fraud-service    | 3.0.0   | 30     |
      | fraud-service    | 2.4.1   | 12     |
    When Inès, de payments-team, ouvre le panneau « Calendrier » de la page « Changements » d'acme-payments
    Then le panneau affiche « 2 / 5 équipes migrées · vérifié le 2026-12-09 à 10:20 »
    And fraud-team est listée parmi les équipes restantes avec « 12 appels sur v2.4.1 · 30 appels sur v3.0.0 »

  @Q3 @error-case
  Scenario: S6_Karim de checkout-team voit le compte des équipes migrées sans leurs noms
    Given le trafic de recette d'acme-payments compté par une passe du catalogue le 2026-12-09 à 10:20 :
      | service          | version | appels |
      | checkout-service | 3.0.0   | 1 240  |
      | orders-service   | 3.0.0   | 310    |
      | billing-service  | 2.4.1   | 870    |
      | loyalty-batch    | 2.4.1   | 95     |
      | fraud-service    | 2.4.1   | 42     |
    When Karim, de checkout-team, ouvre le panneau « Calendrier » de la page « Changements » d'acme-payments
    Then le panneau affiche « 2 / 5 équipes migrées · vérifié le 2026-12-09 à 10:20 »
    And aucune équipe restante n'est nommée

  @Q1 @edge-case
  Scenario: S7_Une équipe abonnée sans trafic est montrée à part, sans être comptée
    Given qa-team est abonnée à acme-payments
    And le trafic de recette d'acme-payments compté par une passe du catalogue le 2026-12-09 à 10:20 :
      | service          | version | appels |
      | checkout-service | 3.0.0   | 1 240  |
      | billing-service  | 2.4.1   | 870    |
    When Inès, de payments-team, ouvre le panneau « Calendrier » de la page « Changements » d'acme-payments
    Then le panneau affiche « 1 / 2 équipes migrées · vérifié le 2026-12-09 à 10:20 »
    And qa-team est montrée « abonnée, pas de trafic vu »

  @Q5 @edge-case
  Scenario: S8_Un service qu'aucune équipe ne déclare compte comme une équipe à part, sous son nom
    Given le trafic de recette d'acme-payments compté par une passe du catalogue le 2026-12-09 à 10:20 :
      | service          | version | appels |
      | checkout-service | 3.0.0   | 1 240  |
      | partner-gateway  | 2.4.1   | 5      |
    When Inès, de payments-team, ouvre le panneau « Calendrier » de la page « Changements » d'acme-payments
    Then le panneau affiche « 1 / 2 équipes migrées · vérifié le 2026-12-09 à 10:20 »
    And partner-gateway (partner-gateway, 5 appels sur v2.4.1) sont listées comme restant sur l'ancienne version

  @Q4 @edge-case
  Scenario: S9_Les appels au chemin /v3/ comptés sous la v2.4.1 comptent pour la v3.0.0
    Given le trafic de recette d'acme-payments compté par une passe du catalogue le 2026-12-09 à 10:20 :
      | service          | version | opération         | appels |
      | checkout-service | 2.4.1   | POST /v3/refunds  | 1 240  |
      | billing-service  | 2.4.1   | POST /refunds     | 870    |
    When Inès, de payments-team, ouvre le panneau « Calendrier » de la page « Changements » d'acme-payments
    Then le panneau affiche « 1 / 2 équipes migrées · vérifié le 2026-12-09 à 10:20 »
