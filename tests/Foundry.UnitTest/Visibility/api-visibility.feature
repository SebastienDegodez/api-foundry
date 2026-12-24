@api-visibility
Feature: Inès choisit qui peut consulter acme-payments, par une décision tracée

  Une API a l'une de trois visibilités : publique (tout le monde, sans connexion, personne ou agent), interne (toute
  personne connectée de l'entreprise, le niveau par défaut) et privée (la seule équipe propriétaire). L'équipe
  propriétaire la choisit par une décision tracée : qui, quand, l'ancienne et la nouvelle visibilité. Rendre une API
  publique l'expose à tout Internet : seul un administrateur de l'instance, qui gère aussi l'API, le fait.
  Dans l'équipe propriétaire, choisir demande le droit « API : Gérer », que seul l'Administrateur d'espace a.

  Background:
    Given l'administrateur lie le dépôt « acme/payments-contracts » à payments-team
    And acme-payments v2.3.0 importée dans Microcks le 2026-12-20 à 08:00 par l'importeur du dépôt « acme/payments-contracts »
    And une passe du catalogue faite le 2026-12-20 à 08:10

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Avant toute décision, acme-payments est interne
    When Karim, de checkout-team, ouvre la visibilité d'acme-payments
    Then la visibilité affichée est « Interne »
    And le journal de visibilité d'acme-payments est vide

  @AC-02 @happy-path
  Scenario: S2_Inès rend acme-payments publique et le journal trace sa décision
    When Inès, Administratrice d'espace de payments-team et administratrice de l'instance, rend acme-payments publique le 2026-12-20
    Then la visibilité affichée est « Publique »
    And le journal de visibilité d'acme-payments affiche « Inès · 2026-12-20 · visibilité : interne → publique »

  @AC-06 @happy-path
  Scenario: S3_Inès repasse acme-payments en interne et le journal garde les deux décisions
    Given Inès, Administratrice d'espace de payments-team et administratrice de l'instance, rend acme-payments publique le 2026-12-20
    When Inès, Administratrice d'espace de payments-team, rend acme-payments interne le 2026-12-22
    Then la visibilité affichée est « Interne »
    And le journal de visibilité d'acme-payments affiche « Inès · 2026-12-22 · visibilité : publique → interne »
    And le journal de visibilité d'acme-payments compte 2 décisions

  @AC-03 @happy-path
  Scenario: S4_Inès rend acme-payments privée à son équipe
    When Inès, Administratrice d'espace de payments-team, rend acme-payments privée le 2026-12-20
    Then la visibilité affichée est « Privée »
    And le journal de visibilité d'acme-payments affiche « Inès · 2026-12-20 · visibilité : interne → privée »

  @AC-03 @error-case
  Scenario: S5_Karim, d'une autre équipe, ne peut pas changer la visibilité d'acme-payments
    When Karim, de checkout-team, tente de rendre acme-payments privée le 2026-12-20
    Then le changement est refusé avec « réservé à l'équipe propriétaire »
    And la visibilité affichée est « Interne »

  @error-case
  Scenario Outline: Un membre de l'équipe propriétaire qui ne gère pas ses API voit la visibilité et ne la change pas
    When Karim, <rôle>, tente de rendre acme-payments privée le 2026-12-20
    Then le changement est refusé avec « vous ne gérez pas les API de payments-team : il vous manque le droit « API : Gérer » »
    And Karim, <rôle>, ne peut pas changer la visibilité d'acme-payments
    And la page dit à Karim, <rôle>, qu'il lui manque « API : Gérer » dans payments-team
    And la visibilité affichée est « Interne »

    Examples:
      | rôle                     |
      | de payments-team         |
      | Lecteur de payments-team |

  @error-case
  Scenario: Gérer les API d'une équipe ne vaut que pour les siennes
    When Karim, Administratrice d'espace de checkout-team, tente de rendre acme-payments privée le 2026-12-20
    Then le changement est refusé avec « réservé à l'équipe propriétaire »
    And la page ne dit à Karim, Administratrice d'espace de checkout-team, aucun droit manquant
    And la visibilité affichée est « Interne »

  @Q1 @error-case
  Scenario: S6_Inès, sans être administratrice, ne peut pas rendre acme-payments publique
    When Inès, Administratrice d'espace de payments-team, tente de rendre acme-payments publique le 2026-12-20
    Then le changement est refusé avec « seul un administrateur »
    And la visibilité affichée est « Interne »

  @edge-case
  Scenario: S7_Choisir la visibilité déjà en vigueur ne trace rien
    When Inès, Administratrice d'espace de payments-team, rend acme-payments interne le 2026-12-20
    Then la visibilité affichée est « Interne »
    And le journal de visibilité d'acme-payments est vide

  @AC-03 @happy-path
  Scenario: S8_Seule l'équipe propriétaire peut changer la visibilité depuis la page
    Then Inès, Administratrice d'espace de payments-team, peut changer la visibilité d'acme-payments pour payments-team
    And Karim, de checkout-team, ne peut pas changer la visibilité d'acme-payments

  @error-case
  Scenario: S9_La visibilité d'une API que le catalogue ne connaît pas est refusée
    When Karim, de checkout-team, ouvre la visibilité d'acme-inexistante
    Then la lecture est refusée avec « aucune API de ce nom dans le catalogue »
