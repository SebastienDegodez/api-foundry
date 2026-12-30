@disabled-techniques
Feature: Dire qu'une technique est désactivée par l'équipe

  Inès, QA, demande des exemples d'un contrat. Quand son équipe a désactivé une technique choisie dans
  ses réglages, la proposition le dit au lieu de l'écarter sans rien dire (E1.2, E1.12).

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Inès lit dans la proposition que « valeurs limites » n'a pas tourné
    Given l'espace « payments-team » qui a désactivé « boundary.values »
    And un contrat dont une opération déclare une réponse de succès, une réponse d'erreur de validation et un champ « price » entre 1.00 et 100.00
    When Inès demande des exemples « valeurs limites » et « nominal »
    Then la proposition contient les exemples nominaux
    And elle dit que « valeurs limites » n'a pas tourné, car l'équipe l'a désactivée

  @AC-02 @edge-case
  Scenario: S2_Inès ne lit rien de plus quand son équipe n'a rien désactivé
    Given l'espace « orders-team » qui n'a rien désactivé
    And un contrat dont une opération déclare une réponse de succès, une réponse d'erreur de validation et un champ « price » entre 1.00 et 100.00
    When Inès demande des exemples « valeurs limites » et « nominal »
    Then la proposition ne dit d'aucune technique qu'elle a été écartée
