@sdk-initialisation
Feature: Initialiser le dépôt SDK .NET d'une API par un bouton

  Inès, propriétaire de l'API acme-payments dans payments-team, initialise d'un clic le dépôt SDK .NET que l'administrateur
  a donné à Foundry. Foundry fait écrire par Kiota, à la version qu'il épingle, le client de la version en vigueur du contrat
  dans Generated/, crée une fois le reste du projet (Custom/, le csproj, les tests contre le mock, la CI, README.md,
  CHANGELOG.md) et le manifeste qui dit qui possède quoi, et propose le tout dans une PR ouverte par son application depuis
  la branche foundry/init-sdk-dotnet. Une PR déjà ouverte n'est jamais ouverte une seconde fois ; une fois mergée, le dépôt
  est autonome. Seule l'équipe propriétaire de l'API initialise son dépôt SDK.

  Background:
    Given l'API acme-payments en version 2.3.0, avec 14 opérations, propriété de payments-team
    And payments-team/acme-payments-sdk-dotnet donné comme dépôt SDK .NET d'acme-payments
    And Kiota est installé à la version épinglée par Foundry

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Inès initialise le dépôt et une PR propose le SDK complet
    When Inès, membre de payments-team, initialise le dépôt SDK .NET d'acme-payments
    Then une PR « Initialiser le SDK .NET d'acme-payments 2.3.0 » est ouverte dans payments-team/acme-payments-sdk-dotnet depuis la branche foundry/init-sdk-dotnet
    And elle contient src/AcmePayments.Client/Generated/ écrit par Kiota pour les 14 opérations avec kiota-lock.json
    And elle contient src/AcmePayments.Client/Custom/README.md, src/AcmePayments.Client/AcmePayments.Client.csproj, tests/AcmePayments.Client.Tests/AcmePayments.Client.Tests.csproj, .github/workflows/ci.yml, README.md, CHANGELOG.md et .foundry/manifest.json
    And le manifeste classe src/AcmePayments.Client/Generated/ en « généré » et les autres fichiers en « créé une fois »
    And l'onglet « SDK » d'acme-payments montre .NET en cours d'initialisation avec le lien vers la PR

  @AC-03 @edge-case
  Scenario: S2_Un second clic pendant que la PR est ouverte n'ouvre pas une seconde PR
    Given la PR d'initialisation ouverte et non mergée
    When Inès, membre de payments-team, initialise le dépôt SDK .NET d'acme-payments
    Then aucune nouvelle PR n'est ouverte
    And l'onglet « SDK » d'acme-payments montre .NET en cours d'initialisation avec le lien vers la PR

  @AC-04 @happy-path
  Scenario: S3_Le dépôt devient autonome après le merge de la PR
    Given la PR d'initialisation mergée
    When Inès, membre de payments-team, ouvre l'onglet « SDK » d'acme-payments
    Then l'onglet montre .NET autonome sur le contrat 2.3.0 dans payments-team/acme-payments-sdk-dotnet
    And l'initialisation ne lui est plus proposée

  @AC-04 @error-case
  Scenario: S4_Un dépôt déjà initialisé n'est pas initialisé de nouveau
    Given la PR d'initialisation mergée
    When Inès, membre de payments-team, initialise le dépôt SDK .NET d'acme-payments
    Then Foundry refuse : le dépôt payments-team/acme-payments-sdk-dotnet est déjà initialisé sur le contrat 2.3.0
    And aucune nouvelle PR n'est ouverte

  @AC-05 @error-case
  Scenario: S5_Karim, consommateur d'une autre équipe, voit le dépôt mais n'initialise pas
    When Karim, membre de checkout-team, ouvre l'onglet « SDK » d'acme-payments
    Then il voit .NET à initialiser dans payments-team/acme-payments-sdk-dotnet
    And l'initialisation ne lui est pas proposée
    When Karim, membre de checkout-team, initialise le dépôt SDK .NET d'acme-payments
    Then Foundry refuse : seule l'équipe propriétaire d'acme-payments initialise son dépôt SDK
    And aucune nouvelle PR n'est ouverte

  @AC-01 @edge-case
  Scenario: S6_L'onglet propose l'initialisation à l'équipe propriétaire tant que le dépôt est à initialiser
    When Inès, membre de payments-team, ouvre l'onglet « SDK » d'acme-payments
    Then il voit .NET à initialiser dans payments-team/acme-payments-sdk-dotnet
    And l'initialisation lui est proposée

  @Q1 @error-case
  Scenario: S7_Sans Kiota à la version épinglée, rien n'est proposé
    Given Kiota n'est pas installé
    When Inès, membre de payments-team, initialise le dépôt SDK .NET d'acme-payments
    Then Foundry refuse en nommant la version de Kiota épinglée
    And aucune nouvelle PR n'est ouverte

  @error-case
  Scenario: S8_Une API sans dépôt SDK .NET donné n'est pas initialisée
    Given l'API acme-ledger en version 1.0.0, propriété de payments-team, sans dépôt SDK
    When Inès, membre de payments-team, initialise le dépôt SDK .NET d'acme-ledger
    Then Foundry refuse : acme-ledger n'a pas de dépôt SDK .NET donné à Foundry
    And aucune nouvelle PR n'est ouverte
