Feature: Parcours de commande

  Scenario: Commander un croissant
    When Claire commande un Croissant taille S

  Scenario: Commander un éclair
    When Claire commande un Eclair taille M

  Scenario: Commander une tarte
    When Claire commande un Tarte taille L

  Scenario: Commander un chou
    When Claire commande un Chou taille S

  Scenario: Commander un macaron
    When Claire commande un Macaron taille S

  Scenario: Commander un flan
    When Claire commande un Flan taille M

  Scenario: Commander un opéra
    When Claire commande un Opera taille L

  @operation:GET_/pastry/{name}
  Scenario: Consulter un millefeuille
    When Claire commande un Millefeuille taille L

  Scenario: Annuler la commande
    When Claire annule sa commande

  Scenario: Suivre une livraison
    When Claire suit sa livraison
