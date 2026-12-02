Feature: Pâtisseries

  Scenario: Commander un millefeuille
    Given la carte des pâtisseries
    When Claire consulte le millefeuille
    Then elle voit sa taille et son prix

  Scenario Outline: Commander une pâtisserie
    Given la carte des pâtisseries
    When Claire commande un <name> taille <size>
    Then la commande est enregistrée

    Examples:
      | name         | size |
      | Millefeuille | L    |
      | Eclair       | M    |
      | Paris-Brest  | XL   |
