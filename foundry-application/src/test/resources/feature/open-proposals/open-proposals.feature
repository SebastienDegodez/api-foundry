@open-proposals
Feature: Voir ce qui attend une décision dans l'espace de l'équipe

  Claire, QA de l'équipe paiements, ouvre Foundry depuis Microcks et voit combien d'exemples attendent une décision
  dans toutes les propositions encore ouvertes de son espace, même après avoir rechargé la page (E5.6 ; PRD §19,
  Vue d'ensemble, zones 1 et 5).

  @AC-01 @happy-path
  Scenario: S1_Claire voit les exemples en attente de toutes les propositions ouvertes de son espace
    Given l'espace « payments-team » tient la proposition ouverte « API Pastry 2.0 » de 4 exemples à 2 valeurs dont 1 accepté
    And l'espace « payments-team » tient la proposition ouverte « Order API 1.3 » de 2 exemples à 2 valeurs
    And l'espace « payments-team » tient la proposition approuvée « Payment API 2.1 » de 3 exemples à 2 valeurs
    And l'espace « claims-team » tient la proposition ouverte « Claims API 1.0 » de 5 exemples à 2 valeurs
    When Claire ouvre la vue d'ensemble de l'espace « payments-team »
    Then la vue d'ensemble compte 5 exemples à revoir dans 2 propositions ouvertes
    And elle compte 12 valeurs posées dans ces propositions

  @AC-01 @edge-case
  Scenario: S2_Un espace sans proposition ouverte n'a rien à revoir
    Given l'espace « payments-team » tient la proposition approuvée « Payment API 2.1 » de 3 exemples à 2 valeurs
    When Claire ouvre la vue d'ensemble de l'espace « payments-team »
    Then la vue d'ensemble compte 0 exemples à revoir dans 0 propositions ouvertes
    And elle compte 0 valeurs posées dans ces propositions

  @AC-01 @ai
  Scenario: S3_La vue d'ensemble compte les valeurs posées par l'IA
    Given l'espace « openai-team » tient la proposition ouverte « API Pastry 2.0 » de 2 exemples à 3 valeurs dont 1 par l'IA
    And l'espace « openai-team » tient la proposition approuvée « Payment API 2.1 » de 1 exemples à 2 valeurs dont 2 par l'IA
    When Claire ouvre la vue d'ensemble de l'espace « openai-team »
    Then elle compte 6 valeurs posées dans ces propositions
    And elle compte 2 valeurs posées par l'IA
