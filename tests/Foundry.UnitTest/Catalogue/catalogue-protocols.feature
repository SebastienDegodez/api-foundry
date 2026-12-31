@catalogue-protocols
Feature: Le catalogue liste aussi les API Événements, GraphQL et gRPC, et le filtre protocole les propose à côté de REST

  Karim, développeur consommateur du service checkout, trouve au catalogue les API Événements (AsyncAPI), GraphQL et gRPC que
  Microcks sert, au même endroit que les API REST, avec leur protocole, leur équipe et leur version, datées de la
  dernière vérification du catalogue (FR-101, FR-102). Le propriétaire se calcule comme pour une API REST : l'équipe liée
  au dépôt de son importeur, « API commune » sans dépôt lié, « propriétaire inconnu » quand l'importeur d'un dépôt lié a
  perdu son lien à l'API, jamais affiché « API commune ». Le filtre protocole propose toujours « REST », « Événements »,
  « GraphQL » et « gRPC ». L'audit et le comptage du trafic ne lisent que des contrats OpenAPI : une API Événements, GraphQL ou gRPC
  ne montre ni résumé d'audit ni écart contrat / trafic.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim trouve une API Événements avec son équipe, sa version et la date de vérification du catalogue
    Given orders-events v1.2.0, service Événements de logistics-team, a été importée
    And le catalogue a été vérifié le 2026-12-09 à 10:20
    When Karim ouvre le catalogue
    Then orders-events est listée : « orders-events · Événements · logistics-team · v1.2.0, vu le 2026-12-09 à 10:20 »

  @AC-02 @happy-path
  Scenario: S2_Karim trouve une API GraphQL d'un importeur commun avec « API commune », sa version et la date de vérification du catalogue
    Given catalog-graph v3.0.0, service GraphQL importé par un importeur commun
    And le catalogue a été vérifié le 2026-12-09 à 10:20
    When Karim ouvre le catalogue
    Then catalog-graph est listée : « catalog-graph · GraphQL · API commune · v3.0.0, vu le 2026-12-09 à 10:20 »

  @AC-03 @happy-path
  Scenario: S3_Karim filtre le catalogue sur GraphQL, le filtre protocole proposant Événements, GraphQL et gRPC à côté de REST
    Given le catalogue compte exactement trois API : acme-payments (REST), orders-events (Événements) et catalog-graph (GraphQL)
    When Karim filtre le catalogue sur le protocole « GraphQL »
    Then le filtre propose « REST », « Événements », « GraphQL » et « gRPC »
    And seule catalog-graph reste affichée

  @AC-04 @edge-case
  Scenario: S4_Karim lit « propriétaire inconnu », jamais « API commune », pour une API Événements dont l'importeur a perdu son lien
    Given stock-events v0.9.0, service Événements importé par un importeur qui a perdu son lien à l'API
    And le catalogue a été vérifié le 2026-12-09 à 10:20
    When Karim ouvre le catalogue
    Then stock-events est listée : « stock-events · Événements · propriétaire inconnu · v0.9.0, vu le 2026-12-09 à 10:20 »
    And la mention « API commune » n'apparaît pas pour stock-events

  @Q1 @edge-case
  Scenario: S5_Karim ne voit aucun résumé d'audit sur les cartes des API Événements et GraphQL
    Given orders-events v1.2.0, service Événements de logistics-team, a été importée
    And catalog-graph v3.0.0, service GraphQL importé par un importeur commun
    And le catalogue a été vérifié le 2026-12-09 à 10:20
    When Karim ouvre le catalogue
    Then les cartes de orders-events et de catalog-graph ne montrent aucun audit

  @Q1 @edge-case
  Scenario: S7_Karim ne voit aucun écart contrat / trafic sur les cartes des API Événements et GraphQL, même avec du trafic compté
    Given orders-events v1.2.0, service Événements de logistics-team, a été importée
    And catalog-graph v3.0.0, service GraphQL importé par un importeur commun
    And 2 écarts cassants ont été comptés dans le trafic de orders-events v1.2.0 et de catalog-graph v3.0.0
    And le catalogue a été vérifié le 2026-12-09 à 10:20
    When Karim ouvre le catalogue
    Then les cartes de orders-events et de catalog-graph ne montrent aucun écart contrat / trafic

  @Q3 @edge-case
  Scenario: S6_Le filtre protocole propose Événements, GraphQL et gRPC même quand le catalogue ne compte qu'une API REST
    Given le catalogue ne compte que acme-payments (REST)
    When Karim ouvre le catalogue
    Then le filtre propose « REST », « Événements », « GraphQL » et « gRPC »

  @happy-path
  Scenario: S8_Karim filtre le catalogue sur gRPC et trouve le service d'une équipe, sans audit ni écart contrat / trafic
    Given acme.payments.v1.RefundService vv1, service gRPC de payments-team, a été importée
    And orders-events v1.2.0, service Événements de logistics-team, a été importée
    And 2 écarts cassants ont été comptés dans le trafic de orders-events v1.2.0 et de acme.payments.v1.RefundService vv1
    And le catalogue a été vérifié le 2026-12-09 à 10:20
    When Karim filtre le catalogue sur le protocole « gRPC »
    Then acme.payments.v1.RefundService est listée : « acme.payments.v1.RefundService · gRPC · payments-team · vv1, vu le 2026-12-09 à 10:20 »
    And seule acme.payments.v1.RefundService reste affichée
    And la carte de acme.payments.v1.RefundService ne montre ni audit ni écart contrat / trafic
