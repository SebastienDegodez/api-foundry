@dictionaries
Feature: Valeurs métier tirées des dictionnaires de l'équipe

  Claire, QA de l'équipe paiements, fournit des dictionnaires CSV ou YAML sous .foundry/dictionaries : ils alimentent
  les valeurs des exemples au rang 3 du §9, après le contrat et avant les générateurs, et chaque valeur cite le
  fichier dont elle vient. Un dictionnaire qui vise un champ absent du contrat est signalé (story #55, EP-001-S08).

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Claire obtient des noms de pâtisserie tirés de pastry-names.csv, avec l'origine qui nomme le fichier
    Given l'équipe de Claire a la graine 4211 pour ses dictionnaires
    And son dictionnaire « pastry-names.csv » vise le champ « name » avec Millefeuille, Eclair, Paris-Brest
    And l'API Pastry 2.0 où « lire une pâtisserie » répond un « name » sans exemple
    When Claire génère
    Then « name » vaut Millefeuille, Eclair ou Paris-Brest dans l'exemple de « lire une pâtisserie »
    And l'origine de « name » est « dictionnaire pastry-names.csv »

  @AC-02 @happy-path
  Scenario: S2_Claire obtient le code postal 59140 à la génération qui suit son ajout à postal-codes-fr.csv
    Given l'équipe de Claire a la graine 4211 pour ses dictionnaires
    And son dictionnaire « postal-codes-fr.csv » vise le champ « postalCode » avec 75011
    And l'Order API 1.3 où « créer une commande » reçoit un « customer.postalCode » sans exemple
    And Claire a déjà généré une fois
    When l'équipe remplace 75011 par 59140 dans « postal-codes-fr.csv » et Claire relance la génération
    Then « customer.postalCode » passe de 75011 à 59140 dans l'exemple de « créer une commande »

  @AC-03 @edge-case
  Scenario: S3_Claire voit vat-numbers.yaml signalé inutilisé car l'Order API 1.3 n'a pas de champ vatNumber
    Given l'équipe de Claire a la graine 4211 pour ses dictionnaires
    And son dictionnaire « vat-numbers.yaml » vise le champ « vatNumber » avec 35 numéros de TVA
    And l'Order API 1.3, sans champ « vatNumber »
    When Claire génère
    Then 1 dictionnaire est signalé inutilisé
    And « vat-numbers.yaml » est signalé inutilisé avec le champ visé « vatNumber »
