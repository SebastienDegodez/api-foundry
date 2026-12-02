Feature: Couverture des scénarios de paiement

  Douze scénarios : neuf tagués vers une opération du contrat Pastry Orders 1.0, trois que rien ne relie (story #62, AC-03).

  @operation:GET_/pastry/{name}
  Scenario: Consulter un millefeuille
    When Claire consulte le millefeuille

  @operation:GET_/pastry/{name}
  Scenario: Consulter un éclair
    When Claire consulte l'éclair

  @operation:GET_/pastry/{name}
  Scenario: Consulter un chou
    When Claire consulte le chou

  @operation:POST_/orders
  Scenario: Commander un croissant
    When Claire commande un Croissant taille S

  @operation:POST_/orders
  Scenario: Commander un éclair
    When Claire commande un Eclair taille M

  @operation:POST_/orders
  Scenario: Commander une tarte
    When Claire commande une Tarte taille L

  @operation:POST_/orders
  Scenario: Commander un macaron
    When Claire commande un Macaron taille S

  @operation:POST_/orders
  Scenario: Commander un flan
    When Claire commande un Flan taille M

  @operation:POST_/orders
  Scenario: Commander un opéra
    When Claire commande un Opera taille L

  Scenario: Suivre une livraison
    When Claire suit sa livraison

  Scenario: Annuler une commande
    When Claire annule sa commande

  Scenario: Rembourser une commande
    When Claire demande un remboursement
