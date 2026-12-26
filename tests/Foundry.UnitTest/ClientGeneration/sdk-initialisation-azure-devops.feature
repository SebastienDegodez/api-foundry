@sdk-initialisation
Feature: Initialiser le dépôt SDK .NET d'une API sur Azure DevOps

  Inès, propriétaire de l'API acme-payments, initialise d'un clic le dépôt Azure Repos que l'administrateur a donné à
  Foundry. La PR a la même structure que sur GitHub, avec azure-pipelines.yml à la place de .github/workflows/. Foundry crée
  le pipeline et le lance lui-même sur la branche de la PR, avant de l'ouvrir : un pipeline refusé ne laisse aucune PR
  ouverte sans contrôle, et le bouton reste proposé. Il crée aussi le pipeline qui régénérera le client, sans le lancer : son contrôle
  nocturne existe dès le merge.

  Background:
    Given l'API acme-payments en version 2.3.0, avec 14 opérations, propriété de payments-team
    And contoso/payments/acme-payments-sdk-dotnet, sur Azure DevOps, donné comme dépôt SDK .NET d'acme-payments
    And Kiota est installé à la version épinglée par Foundry

  @AC-02 @walking-skeleton @happy-path
  Scenario: A1_Inès initialise le dépôt Azure Repos et une PR propose le SDK complet avec un pipeline Azure
    When Inès, membre de payments-team, initialise le dépôt SDK .NET d'acme-payments
    Then une PR « Initialiser le SDK .NET d'acme-payments 2.3.0 » est ouverte dans contoso/payments/acme-payments-sdk-dotnet depuis la branche foundry/init-sdk-dotnet
    And elle contient src/AcmePayments.Client/Custom/README.md, src/AcmePayments.Client/AcmePayments.Client.csproj, tests/AcmePayments.Client.Tests/AcmePayments.Client.Tests.csproj, azure-pipelines.yml, azure-pipelines-regenerate.yml, README.md, CHANGELOG.md et .foundry/manifest.json
    And elle ne contient rien de GitHub
    And l'onglet « SDK » d'acme-payments montre la PR ouverte sur Azure DevOps

  @AC-02 @happy-path
  Scenario: A2_Le pipeline publie en Native AOT, appelle le mock et porte le contrôle « Code généré intact »
    When Inès, membre de payments-team, initialise le dépôt SDK .NET d'acme-payments
    Then le pipeline lance les mêmes commandes de publication et de test que la CI de GitHub
    And il porte le contrôle « Code généré intact », avec les options que Foundry a données à Kiota

  @AC-02 @edge-case
  Scenario: A3_La PR dit quel pipeline régénérera le client et nomme les trois droits de l'identité de build
    When Inès, membre de payments-team, initialise le dépôt SDK .NET d'acme-payments
    Then la PR dit que azure-pipelines-regenerate.yml régénérera le client quand un nouveau contrat est en vigueur
    And elle nomme, pour l'identité de build du projet payments, les droits d'écrire le code, de créer une branche et de contribuer aux PR

  @AC-02 @error-case
  Scenario: A4_Un pipeline qu'Azure DevOps refuse n'ouvre aucune PR, et le bouton reste proposé
    Given Azure DevOps refuse le pipeline
    When Inès, membre de payments-team, initialise le dépôt SDK .NET d'acme-payments
    Then Foundry refuse : Azure DevOps n'a pas pris le pipeline de contoso/payments/acme-payments-sdk-dotnet
    And aucune nouvelle PR n'est ouverte
    When Inès, membre de payments-team, ouvre l'onglet « SDK » d'acme-payments
    Then l'initialisation lui est proposée

  @AC-02 @happy-path
  Scenario: A5_La PR mène à l'exécution du pipeline qui la contrôle
    When Inès, membre de payments-team, initialise le dépôt SDK .NET d'acme-payments
    Then la PR donne le lien de l'exécution du pipeline
