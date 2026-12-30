@disabled-techniques
Feature: L'écran « Générer » montre la technique désactivée par l'équipe

  @AC-03 @visual @happy-path
  Scenario Outline: S3_Inès voit à l'ouverture de « Générer » si son équipe a désactivé « Valeurs limites »
    Given l'espace « <espace> » qui <réglage>
    When Inès ouvre « Générer »
    Then « Valeurs limites » <sélection>
    And <mention>

    Examples:
      | espace        | réglage                         | sélection                         | mention                                                        |
      | payments-team | a désactivé « boundary.values » | n'est ni cochée ni sélectionnable | « Valeurs limites » porte « désactivée par votre équipe »      |
      | orders-team   | n'a rien désactivé              | peut être sélectionnée            | aucune technique n'est marquée « désactivée par votre équipe » |
