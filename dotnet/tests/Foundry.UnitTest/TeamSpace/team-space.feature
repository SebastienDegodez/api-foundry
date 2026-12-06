@team-space
Feature: Espace d'équipe isolé, configuré par .foundry/config.yaml

  Karim, développeur de l'Order API, travaille dans l'espace de son équipe : ses dictionnaires sont invisibles
  des autres équipes, et la graine lue dans .foundry/config.yaml rend ses générations reproductibles
  (story #32, EP-001-S03).

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Un membre de claims-team ne voit pas le dictionnaire de payments-team
    Given le dictionnaire « iban-fr.csv » dans l'espace « payments-team »
    And l'espace « claims-team » sur la même instance
    When un membre de « claims-team » liste ses dictionnaires
    Then le dictionnaire « iban-fr.csv » n'apparaît pas
    And un membre de « payments-team » voit le dictionnaire « iban-fr.csv »

  @AC-02 @happy-path
  Scenario: S2_Karim obtient des fichiers identiques en générant deux fois avec la graine 4211
    Given la graine 4211 dans la configuration de « payments-team »
    When Karim génère deux fois les exemples d'API Pastry 2.0 dans « payments-team »
    Then les deux jeux de fichiers sont identiques octet pour octet
    And la graine retenue pour la génération est 4211

  @AC-03 @error-case
  Scenario: S3_Karim est refusé quand il génère sans graine dans la configuration
    Given une configuration de « payments-team » sans graine
    When Karim génère les exemples d'API Pastry 2.0 dans « payments-team »
    Then la génération est refusée
    And le refus nomme le fichier « .foundry/config.yaml » et la clé manquante « seed »
