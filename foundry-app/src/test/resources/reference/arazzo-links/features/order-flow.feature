Feature: Parcours de commande

  Scenario: Relire la commande créée
    When Claire crée une commande
    And Claire relit la commande au statut CREATED

  Scenario: Relire le paiement
    When Claire crée une commande
    And Claire paie la commande
    And Claire relit le paiement
