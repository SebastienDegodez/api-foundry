@recette-address
Feature: L'équipe propriétaire déclare l'adresse de recette de son API dans le catalogue

  La CLI ne vise la recette d'une API qu'à l'adresse que son équipe propriétaire a déclarée sur la page de l'API : la
  personne qui appelle n'en tape jamais (FR-502, FR-605). L'équipe la déclare, la change ou la retire par une décision
  tracée : qui, quand, l'ancienne et la nouvelle adresse. Dans l'équipe propriétaire, cela demande le droit « API : Gérer »,
  que seul l'Administrateur d'espace a. Une adresse est absolue, en https, sans identifiants, ni
  paramètres, ni ancre : le secret d'accès de la personne y sera envoyé.

  Background:
    Given acme-payments de payments-team dans la vue interne du catalogue

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Inès déclare l'adresse de recette d'acme-payments et Karim la lit
    When Inès, Administratrice d'espace de payments-team, déclare « https://recette.acme-payments.example/v2 » le 2026-12-20
    Then Karim, de checkout-team, lit l'adresse de recette « https://recette.acme-payments.example/v2 » sans pouvoir la changer
    And le journal de la recette affiche « Inès · 2026-12-20 · aucune → https://recette.acme-payments.example/v2 »

  @AC-01 @happy-path
  Scenario: S2_Inès change l'adresse puis la retire, et le journal garde les trois décisions
    Given Inès, Administratrice d'espace de payments-team, déclare « https://recette.acme-payments.example/v2 » le 2026-12-20
    When Inès, Administratrice d'espace de payments-team, déclare « https://recette.acme-payments.example/v3/ » le 2026-12-21
    Then Karim, de checkout-team, lit l'adresse de recette « https://recette.acme-payments.example/v3 » sans pouvoir la changer
    When Inès, Administratrice d'espace de payments-team, retire l'adresse le 2026-12-22
    Then acme-payments n'a pas d'adresse de recette
    And le journal de la recette affiche « Inès · 2026-12-22 · https://recette.acme-payments.example/v3 → aucune »
    And le journal de la recette compte 3 décisions

  @AC-01 @error-case
  Scenario: S3_Karim, d'une autre équipe, ne déclare ni ne retire l'adresse d'acme-payments
    Given Inès, Administratrice d'espace de payments-team, déclare « https://recette.acme-payments.example/v2 » le 2026-12-20
    When Karim, de checkout-team, tente de déclarer « https://pirate.example/v2 » le 2026-12-21
    Then la déclaration est refusée avec « réservé à l'équipe propriétaire »
    When Karim, de checkout-team, tente de retirer l'adresse le 2026-12-21
    Then la déclaration est refusée avec « réservé à l'équipe propriétaire »
    And Karim, de checkout-team, lit l'adresse de recette « https://recette.acme-payments.example/v2 » sans pouvoir la changer

  @AC-01 @error-case
  Scenario Outline: Un membre de l'équipe propriétaire qui ne gère pas ses API voit l'adresse et ne la déclare, ne la change ni ne la retire
    When Karim, <rôle>, tente de déclarer « https://pirate.example/v2 » le 2026-12-19
    Then la déclaration est refusée avec « vous ne gérez pas les API de payments-team : il vous manque le droit « API : Gérer » »
    And le journal de la recette compte 0 décisions
    Given Inès, Administratrice d'espace de payments-team, déclare « https://recette.acme-payments.example/v2 » le 2026-12-20
    When Karim, <rôle>, tente de déclarer « https://pirate.example/v2 » le 2026-12-21
    Then la déclaration est refusée avec « vous ne gérez pas les API de payments-team : il vous manque le droit « API : Gérer » »
    When Karim, <rôle>, tente de retirer l'adresse le 2026-12-21
    Then la déclaration est refusée avec « vous ne gérez pas les API de payments-team : il vous manque le droit « API : Gérer » »
    And Karim, <rôle>, lit l'adresse de recette « https://recette.acme-payments.example/v2 » sans pouvoir la changer
    And la page dit à Karim, <rôle>, qu'il lui manque « API : Gérer » dans payments-team
    And le journal de la recette compte 1 décisions

    Examples:
      | rôle                     |
      | de payments-team         |
      | Lecteur de payments-team |

  @AC-01 @error-case
  Scenario Outline: Gérer les API d'une autre équipe, ou administrer l'instance, ne donne aucun droit sur l'adresse d'acme-payments
    Given Inès, Administratrice d'espace de payments-team, déclare « https://recette.acme-payments.example/v2 » le 2026-12-20
    When Karim, <rôle>, tente de déclarer « https://pirate.example/v2 » le 2026-12-21
    Then la déclaration est refusée avec « réservé à l'équipe propriétaire »
    When Karim, <rôle>, tente de retirer l'adresse le 2026-12-21
    Then la déclaration est refusée avec « réservé à l'équipe propriétaire »
    And Karim, <rôle>, lit l'adresse de recette « https://recette.acme-payments.example/v2 » sans pouvoir la changer
    And la page ne dit à Karim, <rôle>, aucun droit manquant

    Examples:
      | rôle                                      |
      | Administratrice d'espace de checkout-team |
      | administrateur de l'instance              |

  @AC-01 @edge-case
  Scenario: Une API de deux équipes a l'adresse de l'équipe dont la personne gère les API, et elle ne vaut qu'avec cette équipe
    Given acme-payments passe à billing-team et payments-team
    When Inès, de billing-team et Administratrice d'espace de payments-team, déclare « https://recette.acme-payments.example/v2 » le 2026-12-20
    Then Karim, de checkout-team, lit l'adresse de recette « https://recette.acme-payments.example/v2 » sans pouvoir la changer
    When acme-payments passe à billing-team
    Then acme-payments n'a plus d'adresse de recette, celle de payments-team ne valant plus

  @AC-01 @edge-case
  Scenario: Un Lecteur de l'équipe propriétaire lit l'adresse d'une API privée
    Given acme-payments est privée à payments-team
    And Inès, Administratrice d'espace de payments-team, déclare « https://recette.acme-payments.example/v2 » le 2026-12-20
    Then Karim, Lecteur de payments-team, lit l'adresse de recette « https://recette.acme-payments.example/v2 » sans pouvoir la changer

  @AC-01 @error-case
  Scenario Outline: S4_Une adresse à laquelle un secret ne doit pas partir est refusée, sans être répétée
    When Inès, Administratrice d'espace de payments-team, tente de déclarer « <adresse> » le 2026-12-20
    Then la déclaration est refusée avec « l'adresse de recette doit être une adresse https absolue »
    And le refus ne répète pas « <adresse> »
    And acme-payments n'a pas d'adresse de recette

    Examples:
      | adresse                                             |
      | http://recette.acme-payments.example/v2             |
      | /v2                                                 |
      | recette.acme-payments.example/v2                    |
      | https://ines:motdepasse@recette.acme.example/v2     |
      | https://@recette.acme.example/v2                    |
      | https://recette.acme-payments.example/v2?cle=abc    |
      | https://recette.acme-payments.example/v2?           |
      | https://recette.acme-payments.example/v2#ancre      |
      | https://recette.acme-payments.example/v2#           |
      | https:\\recette.acme-payments.example\v2            |
      | https://recette.acme-payments.example/a b           |
      | file:///etc/passwd                                  |

  @AC-01 @edge-case
  Scenario: S5_Déclarer l'adresse en vigueur, ou retirer ce qui n'est pas déclaré, ne trace rien
    When Inès, Administratrice d'espace de payments-team, retire l'adresse le 2026-12-19
    Then le journal de la recette compte 0 décisions
    Given Inès, Administratrice d'espace de payments-team, déclare « https://recette.acme-payments.example/v2 » le 2026-12-20
    When Inès, Administratrice d'espace de payments-team, déclare « https://RECETTE.acme-payments.example/v2/ » le 2026-12-21
    Then le journal de la recette compte 1 décisions

  @AC-01 @error-case
  Scenario: S6_L'adresse d'une API privée d'une autre équipe se lit comme celle d'une API qui n'existe pas
    Given acme-payments est privée à payments-team
    When Karim, de checkout-team, ouvre la recette d'acme-payments
    Then la lecture est refusée avec « aucune API de ce nom dans le catalogue »

  @AC-01 @happy-path
  Scenario: S7_Le journal de payments-team porte la déclaration, celui d'une autre équipe non
    Given Inès, Administratrice d'espace de payments-team, déclare « https://recette.acme-payments.example/v2 » le 2026-12-20
    Then le journal de décisions de payments-team porte la recette d'acme-payments déclarée par Inès le 2026-12-20
    And le journal de décisions de checkout-team ne porte aucune recette
    When Inès, Administratrice d'espace de payments-team, retire l'adresse le 2026-12-22
    Then le journal de décisions de payments-team compte, le plus récent d'abord, « retrait 2026-12-22, déclaration 2026-12-20 »

  @AC-01 @error-case
  Scenario: S8_Quand l'API change de propriétaire, l'adresse de l'ancienne équipe n'est plus servie avant une nouvelle déclaration
    Given Inès, Administratrice d'espace de payments-team, déclare « https://recette.acme-payments.example/v2 » le 2026-12-20
    When acme-payments passe à billing-team
    Then acme-payments n'a plus d'adresse de recette, celle de payments-team ne valant plus
    When Omar, Administratrice d'espace de billing-team, retire l'adresse le 2026-12-21
    Then le journal de la recette compte 1 décisions
    When Omar, Administratrice d'espace de billing-team, déclare « https://recette.acme-payments.example/v2 » le 2026-12-22
    Then Karim, de checkout-team, lit l'adresse de recette « https://recette.acme-payments.example/v2 » sans pouvoir la changer
    And le journal de la recette affiche « Omar · 2026-12-22 · aucune → https://recette.acme-payments.example/v2 »
    And le journal de la recette compte 2 décisions

  @AC-01 @edge-case
  Scenario: S9_L'adresse vaut tant que l'équipe qui l'a déclarée est l'une des équipes propriétaires
    Given Inès, Administratrice d'espace de payments-team, déclare « https://recette.acme-payments.example/v2 » le 2026-12-20
    When acme-payments passe à billing-team et payments-team
    Then Karim, de checkout-team, lit l'adresse de recette « https://recette.acme-payments.example/v2 » sans pouvoir la changer
    When acme-payments n'a plus de propriétaire connu
    Then acme-payments n'a plus d'adresse de recette, celle de payments-team ne valant plus

  @AC-01 @edge-case
  Scenario: S10_Une adresse retirée avant le changement de propriétaire n'est pas dite caduque
    Given Inès, Administratrice d'espace de payments-team, déclare « https://recette.acme-payments.example/v2 » le 2026-12-20
    When Inès, Administratrice d'espace de payments-team, retire l'adresse le 2026-12-21
    And acme-payments passe à billing-team
    Then acme-payments n'a pas d'adresse de recette
