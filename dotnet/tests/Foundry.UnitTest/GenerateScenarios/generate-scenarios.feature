@generate-scenarios
Feature: Scénarios Gherkin joints à l'étape 2 de Générer

  Lina, QA, joint ses fichiers .feature à l'étape 2 « Scénarios » de Générer, comme l'API le permet : chaque fichier
  est lu contre le contrat choisi avant d'être envoyé, un fichier illisible comme Gherkin est refusé avec sa cause, et
  la proposition reprend les exemples des scénarios avec leur origine (story #197, EP-008-S02, E1.3, PRD §19 Générer
  zone 5). Les zones 2 et 3 de l'écran ne passent par aucun cas d'utilisation : le parcours navigateur
  GenerateScenariosJourneyIT les vérifie (AC-03).

  Background:
    Given l'équipe de Lina a la graine 4211
    And Lina a choisi le contrat Claims API 0.9 avec « lire un sinistre », « déclarer un sinistre » et « clore un sinistre »

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Lina joint claims.feature et la proposition reprend les exemples de ses 3 scénarios avec leur origine
    Given le fichier « features/claims.feature » de Lina avec 3 scénarios, chacun tagué d'une opération du contrat
    When Lina joint « features/claims.feature » à l'étape 2 puis génère
    Then le fichier est accepté avec 3 scénarios reliés à 3 opérations
    And la proposition contient 3 exemples d'origine « gherkin », chacun citant son scénario de « features/claims.feature »

  @AC-02 @error-case
  Scenario: S2_Lina joint un fichier qui n'est pas du Gherkin et la cause lui est donnée
    Given le fichier « features/claims.yaml » de Lina, qui n'est pas du Gherkin
    When Lina joint « features/claims.yaml » à l'étape 2
    Then le fichier est refusé faute de scénario Gherkin lisible, le refus nommant « features/claims.yaml »
