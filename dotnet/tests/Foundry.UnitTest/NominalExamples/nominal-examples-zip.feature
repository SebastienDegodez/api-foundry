@nominal-examples
Feature: ZIP d'exemples nominaux depuis un contrat OpenAPI

  Karim, développeur de l'Order API, charge un contrat OpenAPI et télécharge, après approbation,
  un ZIP d'exemples nominaux pour chaque opération (story #23, EP-001-S01).

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim obtient un exemple nominal pour chaque opération du contrat
    Given le contrat « API Pastry 2.0 » de 3 opérations :
      | opération               |
      | lister les pâtisseries  |
      | lire une pâtisserie     |
      | modifier une pâtisserie |
    When Karim génère les exemples
    Then chaque opération reçoit un exemple nominal conforme à son schéma de réponse
    And chaque exemple porte la technique « nominal »

  @AC-02 @happy-path
  Scenario: S2_Karim télécharge l'archive des exemples une fois la proposition approuvée
    Given une proposition d'exemples du contrat « API Pastry 2.0 » où :
      | opération               | décision |
      | lister les pâtisseries  | acceptée |
      | lire une pâtisserie     | acceptée |
      | modifier une pâtisserie | acceptée |
    When Karim approuve puis télécharge les exemples
    Then l'archive « api-pastry-2.0-examples.zip » contient un fichier APIExamples « examples/api-pastry-2.0.examples.yaml » valide contre le schéma v1alpha1
    And avant l'approbation, aucun téléchargement n'est proposé

  @AC-03 @error-case
  Scenario: S3_Karim est refusé quand il approuve alors qu'un exemple attend une décision
    Given une proposition d'exemples du contrat « Order API 1.3 » où :
      | opération          | décision   |
      | créer une commande | acceptée   |
      | lire une commande  | en attente |
    When Karim approuve la proposition
    Then l'approbation est refusée avec la raison « 1 exemple en attente »
    And aucun ZIP n'est proposé

  @AC-04 @error-case
  Scenario Outline: S4_Karim est refusé quand il charge un contrat qui n'est pas REST
    Given le contrat <sorte de contrat> « <document> »
    When Karim le charge
    Then le chargement est refusé avec un message qui cite les contrats REST pris en charge

    Examples:
      | sorte de contrat | document                |
      | AsyncAPI 2.6     | order-events.yaml       |
      | Swagger 2.0      | pastry-swagger-2.0.yaml |
