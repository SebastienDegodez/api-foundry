@value-resolution
Feature: Valeurs réalistes résolues dans l'ordre du §9 et tracées à leur origine

  Karim, développeur de l'Order API, obtient des valeurs résolues dans l'ordre du §9 : d'abord le contrat, puis les
  générateurs déterministes generators.format v1 tirés de la graine de son équipe. Chaque valeur cite son origine, et
  son équipe choisit des exemples minimaux ou complets (story #16, EP-001-S04).

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim obtient le prix déclaré par le contrat plutôt qu'un prix généré, avec l'origine « contrat »
    Given l'équipe de Karim a la graine 4211
    And l'API Pastry 2.0 où « lire une pâtisserie » répond un « price » d'exemple 4.4, compris entre 0.01 et 999.99
    And le dictionnaire « prices.csv » de l'équipe de Karim donne 9.90 pour « price »
    When Karim génère
    Then « price » vaut 4.4 dans l'exemple de « lire une pâtisserie »
    And l'origine affichée de « price » est « contrat »

  @AC-02 @happy-path
  Scenario: S2_Karim obtient sans IA un email example.com et un IBAN à clé valide des générateurs
    Given l'équipe de Karim a la graine 4211
    And l'Order API 1.3 où « créer une commande » reçoit « customer.email » au format email et « payment.iban », sans exemple
    When Karim génère
    Then « customer.email » est une adresse du domaine example.com
    And « payment.iban » est un IBAN dont la clé de contrôle mod 97 est valide
    And l'origine de « customer.email » et de « payment.iban » cite « generators.format v1 »

  @AC-03 @happy-path
  Scenario Outline: S3_Karim obtient des exemples minimaux ou complets selon le mode choisi par son équipe
    Given l'équipe de Karim a la graine 4211 et le mode « <mode> »
    And l'API Pastry 2.0 où les champs obligatoires de la pâtisserie sont « <obligatoires> » parmi name, price, description, size et status
    When Karim génère
    Then chaque exemple de pâtisserie contient exactement les champs « <champs> »
    And le rapport signale « <rapport> »

    Examples:
      | mode                      | obligatoires | champs                                 | rapport                                |
      | champs obligatoires seuls | name, price  | name, price                            | rien                                   |
      | complet                   | name, price  | name, price, description, size, status | rien                                   |
      | champs obligatoires seuls | aucun        | aucun                                  | {} faute de champ obligatoire          |

  @AC-04 @happy-path
  Scenario: S4_Karim retrouve les mêmes valeurs générées en relançant avec la graine 4211 inchangée
    Given l'équipe de Karim a la graine 4211
    And l'Order API 1.3 où « créer une commande » reçoit « customer.email » au format email et « payment.iban », sans exemple
    When Karim relance la génération
    Then chaque valeur générée est identique au run précédent
