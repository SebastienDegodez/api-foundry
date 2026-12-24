@private-api
Feature: Une API privée ne se montre qu'à son équipe propriétaire

  Une API privée n'existe, pour toute autre personne connectée, nulle part : ni au catalogue, ni dans la recherche, ni dans
  `/llms.txt`, et l'adresse de sa page répond comme celle d'une API inexistante. Chaque use case qui lit le catalogue le
  lit tel que la personne le voit : la règle est celle du domaine, appelée dans le use case, jamais une vue écrite pour
  chaque équipe.

  Background:
    Given acme-payments v2.3.0 de payments-team, avec l'opération refunds.create, au catalogue
    And acme-ledger v1.0.0 de payments-team, avec l'opération entries.list, au catalogue
    And une passe du catalogue faite le 2026-12-20 à 08:10
    And Inès, Administratrice d'espace de payments-team, rend acme-ledger privée le 2026-12-20

  @AC-03 @walking-skeleton @happy-path
  Scenario: S1_Karim, d'une autre équipe, ne voit pas acme-ledger au catalogue
    When Karim, de checkout-team, ouvre le catalogue
    Then le catalogue liste acme-payments
    And le catalogue ne liste pas acme-ledger

  @AC-03 @error-case
  Scenario: S2_La page d'acme-ledger répond à Karim comme celle d'une API inexistante
    When Karim, de checkout-team, ouvre la page d'acme-ledger, puis celle d'acme-inexistante
    Then les deux pages sont refusées avec la même réponse, au nom demandé près

  @AC-03 @error-case
  Scenario: S3_La recherche de Karim ne trouve ni acme-ledger ni ses opérations
    When Karim, de checkout-team, cherche « entries »
    Then la recherche ne trouve rien
    When Karim, de checkout-team, cherche « acme »
    Then la recherche trouve acme-payments seule

  @AC-03 @error-case
  Scenario: S4_L'index /llms.txt de Karim ne cite pas acme-ledger
    When Karim, de checkout-team, lit /llms.txt connecté
    Then l'index cite acme-payments
    And l'index ne cite pas acme-ledger

  @AC-03 @error-case
  Scenario: S5_La visibilité d'acme-ledger répond à Karim comme celle d'une API inexistante
    When Karim, de checkout-team, ouvre la visibilité d'acme-ledger, puis celle d'acme-inexistante
    Then les deux pages sont refusées avec la même réponse, au nom demandé près

  @AC-03 @happy-path
  Scenario: S6_L'équipe propriétaire voit acme-ledger partout
    When Inès, de payments-team, ouvre le catalogue
    Then le catalogue liste acme-ledger
    And Inès, de payments-team, ouvre la page d'acme-ledger avec l'opération entries.list
    And Inès, de payments-team, lit la visibilité « Privée » d'acme-ledger

  @AC-06 @happy-path
  Scenario: S7_Revenue interne, acme-ledger réapparaît pour Karim
    Given Inès, Administratrice d'espace de payments-team, rend acme-ledger interne le 2026-12-21
    When Karim, de checkout-team, ouvre le catalogue
    Then le catalogue liste acme-ledger

  @AC-03 @error-case
  Scenario: S8_Le dépôt SDK d'acme-ledger ne se montre qu'à son équipe propriétaire
    Given payments-team/acme-ledger-sdk-dotnet, dépôt SDK .NET d'acme-ledger donné par l'administrateur
    And payments-team/acme-payments-sdk-dotnet, dépôt SDK .NET d'acme-payments donné par l'administrateur
    When Karim, de checkout-team, ouvre l'onglet « SDK » d'acme-ledger
    Then l'onglet ne montre aucun dépôt SDK, comme pour une API inexistante
    And Karim, de checkout-team, lit payments-team/acme-payments-sdk-dotnet dans l'onglet « SDK » d'acme-payments
    And Inès, de payments-team, lit payments-team/acme-ledger-sdk-dotnet dans l'onglet « SDK » d'acme-ledger
