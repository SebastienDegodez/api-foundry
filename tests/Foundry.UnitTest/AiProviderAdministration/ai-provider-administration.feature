@ai-provider-administration
Feature: Nadia active les fournisseurs IA par espace, chaque équipe choisit parmi eux ou aucun, chaque appel est journalisé

  Nadia, ingénieure plateforme, active des fournisseurs IA pour l'instance et laisse chaque équipe choisir l'un de ceux
  activés pour son espace, ou aucun, afin de maîtriser quels fournisseurs sont utilisés, par quelle équipe, et de tracer
  chaque appel (story #57, EP-006-S02 ; E4.5, §11 Audit, §11 Isolation).

  Background:
    Given l'instance active Copilot CLI avec le modèle « gpt-4.1 » pour tous les espaces
    And l'instance active l'endpoint compatible OpenAI avec le modèle « gpt-4o-mini » pour payments-team seulement
    And l'API Pastry 2.0 dont le « price » de « créer une pâtisserie » n'a ni exemple, ni maximum, ni dictionnaire
    And chaque fournisseur propose 12.50 pour « price »

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Nadia active Copilot CLI pour tous les espaces et chaque espace peut le choisir
    When Nadia consulte les fournisseurs IA
    Then « copilot-cli » est activé pour tous les espaces
    And « openai » est activé pour « payments-team » seulement
    And un membre de payments-team peut choisir « copilot-cli »
    And un membre de claims-team peut choisir « copilot-cli »

  @AC-01 @error-path
  Scenario: S2_Un espace qui nomme un fournisseur que l'administration ne lui a pas activé n'obtient aucune IA
    Given l'espace claims-team a la graine 217 et choisit l'IA « openai »
    When un membre de claims-team génère les exemples de son espace
    Then aucun fournisseur IA n'est appelé
    And la génération reste complète : « price » = 42.50, d'origine « generators.format v1 »
    And claims-team ne voit aucun moteur choisi

  @AC-02 @happy-path
  Scenario: S3_Un membre de claims-team ne voit pas l'endpoint OpenAI activé pour payments-team seulement
    When un membre de claims-team ouvre les moteurs
    Then il voit les moteurs « copilot-cli »
    When un membre de payments-team ouvre les moteurs
    Then il voit les moteurs « copilot-cli, openai »

  @AC-03 @happy-path
  Scenario: S4_Nadia voit l'appel IA de payments-team avec l'entrée, le skill, le score et le modèle
    Given l'espace payments-team a la graine 4211 et choisit l'IA « openai »
    When un membre de payments-team génère les exemples de son espace
    And Nadia consulte l'usage des 30 derniers jours
    Then l'usage compte 1 appel pour « openai »
    And le dernier appel est celui de payments-team, au modèle « gpt-4o-mini », au skill « gap-filling », au score « 1.00 »
    And l'entrée de cet appel est « POST /pastry request.body.price (price) », sans aucune valeur
    And le journal de claims-team ne tient aucun appel

  @AC-03 @error-path
  Scenario: S5_Un appel auquel le fournisseur ne répond pas est journalisé avec un score nul
    Given l'espace payments-team a la graine 4211 et choisit l'IA « openai »
    And le fournisseur « openai » ne répond pas
    When un membre de payments-team génère les exemples de son espace
    And Nadia consulte l'usage des 30 derniers jours
    Then le dernier appel est celui de payments-team, au modèle « gpt-4o-mini », au skill « gap-filling », au score « 0.00 »

  @AC-03 @error-path
  Scenario: S6_Un appel que le journal ne peut garder n'apporte aucune valeur IA et la génération reste complète
    Given l'espace claims-team a la graine 217 et choisit l'IA « copilot-cli »
    And le journal de claims-team ne peut rien garder
    When un membre de claims-team génère les exemples de son espace
    Then la génération reste complète : « price » = 42.50, d'origine « generators.format v1 »

  @AC-01 @error-path
  Scenario: S7_Un membre qui n'administre pas l'instance ne lit ni les fournisseurs ni l'usage de l'IA
    When un membre de payments-team consulte les fournisseurs IA
    Then il est refusé car il n'administre pas l'instance
    When un membre de payments-team consulte l'usage des 30 derniers jours
    Then il est refusé car il n'administre pas l'instance

  @AC-02 @error-path
  Scenario: S8_Un membre de claims-team ne lit pas les moteurs de payments-team
    When un membre de claims-team ouvre les moteurs de payments-team
    Then il est refusé car il n'est pas membre de payments-team
