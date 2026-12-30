@disabled-techniques
Feature: L'écran « Générer » montre la technique désactivée par l'équipe

  @AC-03 @visual @happy-path
  Scenario: S3_Inès voit à l'ouverture de « Générer » que « Valeurs limites » est désactivée par son équipe
    Given l'espace « payments-team » qui a désactivé « boundary.values »
    When Inès ouvre « Générer »
    Then « Valeurs limites » n'est ni cochée ni sélectionnable
    And « Valeurs limites » porte « désactivée par votre équipe »
