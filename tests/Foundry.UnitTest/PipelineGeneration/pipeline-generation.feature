@pipeline-generation
Feature: Lancer Foundry dans son pipeline en CLI

  Karim, développeur de l'Order API, lance génération et contrôles depuis la CLI de son pipeline, avec un code de
  retour et un rapport de couverture, afin de garder exemples et contrats à jour à chaque build, sans ouvrir l'IHM
  (story #31, EP-002-S05). Le code de retour reflète la validité des artefacts produits par Foundry, jamais la
  conformité de l'implémentation.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim obtient la génération et le rapport de couverture par opération sans ouvrir l'IHM
    Given le contrat « Order API 1.0 » de six opérations dont quatre déclarent une réponse d'erreur, modifié sur la branche principale
    When le pipeline de Karim lance la génération
    # #626 : la 409 de « POST /orders » (une référence déjà prise) ne tient à aucune requête du contrat : elle n'est pas générée.
    Then le rapport de couverture par opération indique « 6/6 opérations avec un nominal, 3/6 avec une erreur »
    And le fichier « examples/order-api-1.0.examples.yaml » est produit

  @AC-02 @error-case
  Scenario: S2_Le pipeline de Karim échoue en nommant le contrôle quand un fichier APIExamples produit est invalide
    Given une génération de « Order API 1.0 » qui produit un fichier APIExamples avec la propriété « comment » en trop
    When le pipeline de Karim lance la génération
    Then le contrôle en échec « APIExamples valides contre v1alpha1 » est nommé
    And aucun fichier n'est produit

  @AC-03 @happy-path
  Scenario: S3_Le pipeline de Karim réussit sur des artefacts valides malgré une implémentation non conforme
    Given le contrat valide « Order API 1.0 » et une implémentation que Microcks juge non conforme
    When le pipeline de Karim lance la génération
    Then la génération est livrable
    And le fichier « examples/order-api-1.0.examples.yaml » est produit

  @AC-06 @expected-errors @edge-case
  Scenario: S4_Le rapport du pipeline de Karim rappelle l'erreur attendue que le contrat ne déclare pas, sans l'inventer
    Given le contrat « Customer Accounts 1.0 » dont GET /customers/by-siren/{siren} ne déclare que 200 et 400
    When le pipeline de Karim lance la génération
    Then le rapport liste « 404 attendue, non déclarée » pour « GET /customers/by-siren/{siren} »
    And la proposition ne contient aucun exemple 404 pour « GET /customers/by-siren/{siren} »
