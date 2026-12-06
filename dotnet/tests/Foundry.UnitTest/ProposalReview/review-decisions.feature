@proposal-review
Feature: Accepter, corriger ou rejeter les exemples d'une proposition

  Claire, QA de l'équipe paiements, accepte, corrige ou rejette chaque exemple d'une proposition par les mêmes cas
  d'usage que l'écran Revue et la commande « foundry review » de la CLI, afin de valider une PR d'exemples sans
  ouvrir git (E5.1, E5.4).

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Claire accepte « Millefeuille found » en un clic
    Given la revue de « API Pastry 2.0 » propose les exemples « Millefeuille found » et « Unknown pastry » en attente
    And l'horloge de la revue marque 10:42 le 2026-12-02
    When Claire accepte « Millefeuille found » dans la revue
    Then « Millefeuille found » est accepté par Claire à 10:42 le 2026-12-02
    And « Unknown pastry » reste en attente

  @AC-02 @happy-path
  Scenario: S2_Claire corrige le prix de « Price at minimum » de 0.01 à 0.10
    Given la revue de « API Pastry 2.0 » propose les exemples « Price at minimum » et « Unknown pastry » en attente
    And « Price at minimum » propose « request.body.price » à « 0.01 »
    When Claire corrige « request.body.price » de « Price at minimum » à « 0.10 » dans la revue
    Then « Price at minimum » propose « request.body.price » à « 0.10 », corrigé par la relectrice
    And « Price at minimum » reste en attente
    And le journal de la revue garde la correction de Claire sur « Price at minimum » : « request.body.price: 0.01 → 0.10 »

  @AC-02 @happy-path
  Scenario: S3_L'exemple corrigé est accepté et l'exemple rejeté avec son motif ne part pas
    Given la revue de « API Pastry 2.0 » propose les exemples « Price at minimum » et « Unknown pastry » en attente
    And « Price at minimum » propose « request.body.price » à « 0.01 »
    And « Unknown pastry » propose « request.parameters.name » à « "Unknown" »
    And Claire a corrigé « request.body.price » de « Price at minimum » à « 0.10 »
    When Claire accepte « Price at minimum » dans la revue
    And Claire rejette « Unknown pastry » dans la revue avec le motif « doublon »
    And Claire approuve la revue
    Then l'archive livrée porte « Price at minimum » avec « request.body.price » à « 0.10 » et pas « Unknown pastry »
    And le journal de la revue garde le rejet de Claire sur « Unknown pastry » avec le motif « doublon »

  @AC-02 @edge-case
  Scenario: S4_Une valeur que l'exemple ne porte pas ne se corrige pas
    Given la revue de « API Pastry 2.0 » propose les exemples « Price at minimum » et « Unknown pastry » en attente
    And « Price at minimum » propose « request.body.price » à « 0.01 »
    When Claire corrige « response.body.size » de « Price at minimum » à « "XL" » dans la revue
    Then la correction est refusée : « Price at minimum » ne porte pas « response.body.size »
    And le journal de la revue ne garde aucune décision

  @AC-02 @edge-case
  Scenario: S5_Un exemple accepté puis corrigé attend de nouveau une décision
    Given la revue de « API Pastry 2.0 » propose les exemples « Price at minimum » et « Unknown pastry » en attente
    And « Price at minimum » propose « request.body.price » à « 0.01 »
    And Claire a accepté « Price at minimum »
    When Claire corrige « request.body.price » de « Price at minimum » à « 0.10 » dans la revue
    Then « Price at minimum » reste en attente
