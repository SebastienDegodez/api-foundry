@agent-team-context
Feature: L'agent de Karim lit le contexte de sa propre équipe, jamais celui d'une autre

  Karim, membre de checkout-team, connecte son agent au serveur MCP du portail et lui laisse lire les dictionnaires, la
  mémoire, les règles et les skills de l'espace qu'il lui a consenti, afin que son agent code et teste avec les valeurs et
  les conventions de son équipe sans jamais lire le contexte privé d'une autre (FR-203, FR-205, NFR-02). Un seul outil
  d'API Foundry MCP, get_team_context, renvoie tout le contexte en un appel (Q1) ; il n'existe qu'au serveur MCP (Q2).
  Les espaces checkout-team, loyalty et payments-team sont ceux de tests/Resources/team-context. L'espace consenti est
  porté par le jeton de l'agent ; le serveur MCP, la page « Connecter un agent » (AC-03) et la lecture de chaque outil,
  Markdown et page du portail (AC-05) sont prouvés aussi par le test d'intégration d'API Foundry MCP, le test de l'API et
  le parcours Playwright.

  Background:
    Given checkout-team a le dictionnaire « devises » (EUR, GBP, CHF), la règle « montants en centimes », l'entrée de mémoire « le panier expire après 30 minutes » et le skill « écrire un test de paiement »
    And la règle « remboursement plafonné à 5 000 € » est dans le contexte de payments-team

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_L'agent connecté par Karim pour checkout-team lit le dictionnaire, la règle, la mémoire et le skill de checkout-team
    Given l'agent de Karim, membre de checkout-team, connecté par Karim pour checkout-team
    When l'agent demande le contexte de checkout-team
    Then il reçoit le dictionnaire « devises » (EUR, GBP, CHF) de checkout-team
    And il reçoit la règle « montants en centimes » de checkout-team
    And il reçoit l'entrée de mémoire « le panier expire après 30 minutes » de checkout-team
    And il reçoit le skill « écrire un test de paiement » de checkout-team

  @AC-02 @happy-path
  Scenario: S2_L'agent de Karim, membre de checkout-team et de loyalty et administrateur, ne peut lire que le contexte de checkout-team
    Given l'agent de Karim, membre de checkout-team et de loyalty, administrateur de la plateforme, connecté par Karim pour checkout-team
    When l'agent demande la liste des contextes d'équipe qu'il peut lire
    Then la liste contient checkout-team seul
    And l'agent ne reçoit le contexte ni de loyalty ni d'aucune autre équipe

  @AC-04 @error-case
  Scenario: S3_Le contexte de payments-team répond à l'agent de Karim comme celui de l'équipe inexistante « equipe-fantome »
    Given l'agent de Karim, membre de checkout-team, connecté par Karim pour checkout-team
    When l'agent demande le contexte de payments-team, puis celui de « equipe-fantome »
    Then les deux réponses sont identiques
    And aucun dictionnaire, mémoire, règle ni skill de payments-team n'est renvoyé

  @AC-05 @error-case
  Scenario: S4_Aucune réponse à l'agent de Karim ne contient la règle « remboursement plafonné à 5 000 € » de payments-team
    Given l'agent de Karim, membre de checkout-team, connecté par Karim pour checkout-team
    When l'agent demande son contexte, puis celui de payments-team, puis la liste des contextes qu'il peut lire
    Then le texte « remboursement plafonné à 5 000 € » n'apparaît dans aucune réponse
