@languages
Feature: Utiliser Foundry en français ou en anglais

  Claire, QA de l'équipe paiements, lit l'IHM, les explications et les descriptions de PR en français ou en
  anglais, et livre dans la langue de son équipe ; les artefacts ne sont jamais traduits (story #30, EP-001-S10).

  @AC-02 @walking-skeleton @happy-path
  Scenario: S1_Karim prépare une description de PR dans la langue de son équipe
    Given l'espace « payments-team » réglé en français
    And une proposition d'exemples du contrat « API Pastry 2.0 » dans l'espace « payments-team »
    And Karim a choisi l'anglais
    When Karim prépare une description de PR
    Then la description est en français quelle que soit la langue de Karim
    And elle cite le fichier « examples/api-pastry-2.0.examples.yaml » sans le traduire

  @AC-01 @happy-path
  Scenario: S2_Claire et Karim lisent le même message chacun dans sa langue
    Given Claire a choisi le français et Karim l'anglais
    When le même message, « 1 exemple en attente » à l'approbation, est affiché à chacun
    Then Claire le lit en français
    And Karim le lit en anglais

  @AC-03 @happy-path
  Scenario: S3_Les artefacts générés en anglais puis en français sont identiques
    Given le contrat « API Pastry 2.0 »
    When Claire génère les exemples en anglais puis en français
    Then les fichiers APIExamples sont identiques
