@decision-journal
Feature: Consulter le journal des décisions

  Claire, QA de l'équipe paiements, consulte qui a accepté, corrigé ou rejeté quoi, et quand, pour chaque
  proposition, afin de savoir qui a décidé quoi et quand pour toute proposition livrée (E1.13, §11 Audit).

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Claire voit dans le journal le rejet de Karim avec son motif
    Given une proposition « API Pastry 2.0 » dont l'exemple « prix au maximum » est en attente
    And il est 10:30 le 2026-11-16
    When Karim rejette l'exemple « prix au maximum » avec le motif « doublon »
    And Claire consulte le journal
    Then le journal montre que Karim a rejeté l'exemple « prix au maximum » de « API Pastry 2.0 » à 10:30 le 2026-11-16
    And la décision porte le motif « doublon »

  @AC-02 @happy-path
  Scenario: S2_Claire filtre le journal sur une proposition livrée et voit ses 14 acceptations
    Given une proposition « API Pastry 2.0 » de 14 exemples en attente
    And une autre proposition « API Order 1.3 » dont Karim a rejeté l'exemple « commande vide »
    And il est 10:42 le 2026-11-16
    When Claire accepte les 14 exemples de « API Pastry 2.0 »
    And Claire approuve la proposition « API Pastry 2.0 »
    And Claire filtre le journal sur la proposition « API Pastry 2.0 »
    Then le journal montre 14 acceptations de Claire à 10:42 le 2026-11-16
    And chacune pointe vers la livraison « api-pastry-2.0-examples.zip »

  @AC-03 @edge-case
  Scenario: S3_Le journal n'invente aucune entrée pour une proposition sans décision
    Given une proposition « API Pastry 2.0 » dont l'exemple « prix au maximum » est en attente
    And une autre proposition « API Order 1.3 » dont Karim a rejeté l'exemple « commande vide »
    When Claire consulte le journal
    Then aucune entrée n'apparaît pour la proposition « API Pastry 2.0 »

  @reject-delivery @edge-case
  Scenario: S4_Un exemple rejeté ne part pas dans l'archive livrée
    Given une proposition « API Pastry 2.0 » dont les exemples « prix au maximum » et « prix au minimum » sont en attente
    When Karim rejette l'exemple « prix au maximum » avec le motif « doublon »
    And Claire accepte l'exemple « prix au minimum » de « API Pastry 2.0 »
    And Claire approuve la proposition « API Pastry 2.0 »
    Then l'archive livrée de « API Pastry 2.0 » contient l'exemple « prix au minimum » et pas l'exemple « prix au maximum »
