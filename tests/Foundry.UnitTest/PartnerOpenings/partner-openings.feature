@partner-openings
Feature: Inès ouvre acme-payments à Lumen Bank et Léa la voit seule au « Portail partenaires »

  Chaque API est interne par défaut : son équipe propriétaire l'ouvre à une entreprise partenaire nommée, ou la referme, par
  une décision tracée (qui, quand, quelle entreprise) (FR-601). Un administrateur de l'espace de l'équipe propriétaire décide (« Partenaires : Gérer ») ; ses autres membres voient l'onglet (Q1). Une
  personne d'une entreprise partenaire, connectée par l'identité de son entreprise (FR-603), ne voit au « Portail
  partenaires » que les API ouvertes à son entreprise, par le document de vue « partenaire:<entreprise> » qu'écrit la passe
  suivante de la projection, au plus tard 5 minutes après la décision (Q4) ; toute API non ouverte y répond exactement comme
  une API inexistante (NFR-07, Q5). Lumen Bank et sa connexion fédérée sont des données de test amorcées par la plateforme (Q2).
  Chaque ouverture ou fermeture figure au journal de décisions de l'équipe propriétaire, que seuls ses membres lisent, en plus
  du journal de l'onglet « Partenaires » de l'API.

  Background:
    Given Lumen Bank et sa connexion « Se connecter avec Lumen Bank » sont amorcées comme données de test par la plateforme
    And une passe du catalogue faite le 2026-12-10 à 09:00 garde acme-payments v2.3.0 de payments-team et acme-ledger v1.4.0 de ledger-team
    And Inès est Administratrice d'espace de payments-team, et Karim de ledger-team

  @AC-01 @happy-path
  Scenario: S1_Avant toute décision, le « Portail partenaires » de Lumen Bank n'a aucune API
    Given une passe des vues des partenaires faite le 2026-12-10 à 09:05
    When Léa, connectée par « Se connecter avec Lumen Bank », ouvre le « Portail partenaires »
    Then la liste des API de Lumen Bank est vide

  @AC-02 @walking-skeleton @happy-path
  Scenario: S2_Inès ouvre acme-payments à Lumen Bank : la décision est tracée et Léa voit le seul acme-payments
    When Inès, de payments-team, ouvre acme-payments à Lumen Bank le 2026-12-10 à 10:00
    And une passe des vues des partenaires faite le 2026-12-10 à 10:04
    Then Inès voit dans le journal de décisions de payments-team la ligne « Inès a ouvert acme-payments à Lumen Bank · 2026-12-10 »
    And Inès voit dans le journal de décisions d'acme-payments la ligne « Inès · 2026-12-10 · Lumen Bank · ouverture »
    And Léa voit au « Portail partenaires » le seul acme-payments, version 2.3.0, « vérifiée le 2026-12-10 »

  @AC-03 @error-case
  Scenario: S3_Une API non ouverte à Lumen Bank répond exactement comme une API inexistante
    Given Inès, de payments-team, a ouvert acme-payments à Lumen Bank le 2026-12-10 à 10:00
    And une passe des vues des partenaires faite le 2026-12-10 à 10:04
    When Léa ouvre l'adresse de la page d'acme-inexistante, puis celle d'acme-ledger
    Then les deux adresses répondent la même page « Page introuvable », sans aucun nom
    And Léa cherche « ledger » au « Portail partenaires » et ne trouve rien, comme pour « xyzzy »

  @AC-04 @error-case
  Scenario: S4_Léa, dont le compte porte aussi « payments-team », n'est jamais prise pour un membre de l'équipe interne
    Given le compte de Léa chez Lumen Bank porte aussi le groupe « payments-team »
    When Léa ouvre le catalogue interne
    Then elle est refusée comme personne d'une entreprise partenaire
    And elle n'appartient à aucune équipe interne
    And Léa ne peut pas ouvrir acme-payments à Lumen Bank, réservé à l'équipe propriétaire

  @AC-05 @happy-path
  Scenario: S5_Inès referme acme-payments : la décision est tracée et Léa ne la voit plus
    Given Inès, de payments-team, a ouvert acme-payments à Lumen Bank le 2026-12-10 à 10:00
    And une passe des vues des partenaires faite le 2026-12-10 à 10:04
    When Inès, de payments-team, referme acme-payments à Lumen Bank le 2026-12-12 à 10:00
    And une passe des vues des partenaires faite le 2026-12-12 à 10:04
    Then Inès voit dans le journal de décisions de payments-team la ligne « Inès a refermé acme-payments à Lumen Bank · 2026-12-12 »
    And Inès voit dans le journal de décisions d'acme-payments la ligne « Inès · 2026-12-12 · Lumen Bank · fermeture »
    And la liste des API de Lumen Bank est vide
    And l'adresse de la page d'acme-payments répond la même page « Page introuvable » que celle d'acme-inexistante

  @Q1 @error-case
  Scenario: S6_Karim de checkout-team ne peut ni ouvrir ni refermer acme-payments
    When Karim, de checkout-team, tente d'ouvrir acme-payments à Lumen Bank le 2026-12-10 à 10:00
    Then l'ouverture est refusée avec « réservé à l'équipe propriétaire »
    And le journal de décisions d'acme-payments est vide

  @error-case
  Scenario Outline: Un autre membre de l'équipe propriétaire voit l'onglet et n'ouvre pas acme-payments
    Given un administrateur a fait de payments-team un <rôle> de son espace
    When Lucas, de payments-team, tente d'ouvrir acme-payments à Lumen Bank le 2026-12-10 à 10:00
    Then l'ouverture est refusée avec « il vous manque le droit « Partenaires : Gérer » »
    And l'onglet d'acme-payments dit à Lucas que ce droit lui manque dans payments-team
    And le journal de décisions d'acme-payments est vide

    Examples:
      | rôle         |
      | Lecteur      |
      | Contributeur |

  @Q2 @error-case
  Scenario: S7_Une entreprise que la plateforme ne déclare pas ne peut pas être nommée
    When Inès, de payments-team, tente d'ouvrir acme-payments à Orion Credit le 2026-12-10 à 10:00
    Then l'ouverture est refusée avec « aucune entreprise partenaire orion-credit n'est déclarée »
    And le journal de décisions d'acme-payments est vide

  @Q1 @edge-case
  Scenario: S8_Ouvrir deux fois acme-payments ne trace qu'une décision
    Given Inès, de payments-team, a ouvert acme-payments à Lumen Bank le 2026-12-10 à 10:00
    When Inès, de payments-team, ouvre acme-payments à Lumen Bank le 2026-12-10 à 11:00
    Then le journal de décisions d'acme-payments ne garde que la ligne « Inès · 2026-12-10 · Lumen Bank · ouverture »

  @AC-02 @error-case
  Scenario: S9_Le journal d'une autre équipe ne montre pas les ouvertures d'acme-payments
    Given Inès, de payments-team, a ouvert acme-payments à Lumen Bank le 2026-12-10 à 10:00
    When Karim, de ledger-team, ouvre acme-ledger à Lumen Bank le 2026-12-10 à 11:00
    Then le journal de décisions de payments-team ne garde que la ligne « Inès a ouvert acme-payments à Lumen Bank · 2026-12-10 »
    And le journal de décisions de ledger-team ne garde que la ligne « Karim a ouvert acme-ledger à Lumen Bank · 2026-12-10 »

  @AC-02 @error-case
  Scenario: S10_Seul un membre de l'équipe lit son journal de décisions
    Given Inès, de payments-team, a ouvert acme-payments à Lumen Bank le 2026-12-10 à 10:00
    Then Karim, de checkout-team, ne peut pas lire le journal de décisions de payments-team
    And Léa ne peut pas lire le journal de décisions de payments-team
