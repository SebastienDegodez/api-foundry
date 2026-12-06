Feature: Parcours de commande

  Scenario: Payer une commande
    When Claire crée une commande
    And Claire paie la commande
    And Claire relit la commande au statut PAID
    And Claire relit le paiement

  Scenario: Annuler une commande payée
    When Claire crée une commande
    And Claire paie la commande
    And Claire annule la commande
