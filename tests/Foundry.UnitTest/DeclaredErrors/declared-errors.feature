@declared-errors
Feature: Exemples des réponses d'erreur déclarées et négatifs par contrainte

  Claire, QA de l'équipe paiements, obtient un exemple pour chaque réponse d'erreur déclarée et un exemple
  négatif par contrainte, afin de couvrir les cas d'erreur que ses consommateurs rencontreront, sans réponse
  d'erreur inventée (story #10, EP-001-S05).

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Claire obtient un exemple pour la réponse « non trouvée » déclarée
    Given le contrat « API Pastry 2.0 » dont l'opération « lire une pâtisserie » déclare une réponse « non trouvée »
    When Claire génère les exemples
    Then un exemple de « lire une pâtisserie » reproduit la réponse « non trouvée » avec une valeur absente du contrat
    And cet exemple porte la technique « erreur déclarée »

  @AC-02 @happy-path
  Scenario: S2_Claire obtient un négatif par contrainte du champ obligatoire au format email
    Given le contrat « Order API 1.3 » dont l'opération « créer une commande » exige « customer.email » au format email et déclare une réponse d'erreur de validation
    When Claire génère les exemples
    Then un exemple de « créer une commande » viole le format de « customer.email » avec « claire.martin »
    And un exemple de « créer une commande » omet « customer.email »
    And chacun de ces exemples est associé à la réponse d'erreur de validation déclarée

  @AC-03 @edge-case
  Scenario: S3_Claire n'obtient aucune erreur inventée pour une opération qui n'en déclare pas
    Given le contrat « Payment API 2.1 » dont l'opération « supprimer un paiement » ne déclare aucune réponse d'erreur
    When Claire génère les exemples
    Then « supprimer un paiement » n'a aucun exemple d'erreur
    And le rapport signale « aucune réponse d'erreur déclarée » pour « supprimer un paiement »
