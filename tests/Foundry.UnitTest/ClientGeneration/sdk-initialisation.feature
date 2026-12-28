@sdk-initialisation
Feature: Initialiser le dépôt SDK d'une API par un bouton

  Inès, propriétaire de l'API acme-payments dans payments-team, initialise d'un clic le dépôt SDK .NET que l'administrateur
  a donné à Foundry. Foundry fait écrire par Kiota, à la version qu'il épingle, le client de la version en vigueur du contrat
  dans Generated/, crée une fois le reste du projet (Custom/, le csproj, les tests contre le mock, la CI, README.md,
  CHANGELOG.md) et le manifeste qui dit qui possède quoi, et propose le tout dans une PR ouverte par son application depuis
  la branche foundry/init-sdk-dotnet. Une PR déjà ouverte n'est jamais ouverte une seconde fois ; une fois mergée, le dépôt
  est autonome. Seule l'équipe propriétaire de l'API initialise son dépôt SDK. L'onglet lie toujours le dépôt sur sa forge,
  même quand la forge ne dit pas où il en est. En Python, le même parcours propose un paquet décrit par pyproject.toml, que pip
  installe et teste seul ; en Java, une librairie décrite par pom.xml, que Maven compile et teste.

  Background:
    Given l'API acme-payments en version 2.3.0, avec 14 opérations, propriété de payments-team
    And payments-team/acme-payments-sdk-dotnet donné comme dépôt SDK .NET d'acme-payments
    And Kiota est installé à la version épinglée par Foundry

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Inès initialise le dépôt et une PR propose le SDK complet
    When Inès, membre de payments-team, initialise le dépôt SDK .NET d'acme-payments
    Then une PR « Initialiser le SDK .NET d'acme-payments 2.3.0 » est ouverte dans payments-team/acme-payments-sdk-dotnet depuis la branche foundry/init-sdk-dotnet
    And Kiota a lu le contrat 2.3.0 dont le seul serveur est le mock d'acme-payments
    And elle contient src/AcmePayments.Client/Generated/ écrit par Kiota pour les 14 opérations avec kiota-lock.json
    And elle contient src/AcmePayments.Client/Custom/README.md, src/AcmePayments.Client/AcmePayments.Client.csproj, tests/AcmePayments.Client.Tests/AcmePayments.Client.Tests.csproj, .github/workflows/ci.yml, .github/workflows/regenerate.yml, README.md, CHANGELOG.md et .foundry/manifest.json
    And le manifeste classe src/AcmePayments.Client/Generated/ et contract/acme-payments.yaml en « généré » et les autres fichiers en « créé une fois »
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
    Then l'onglet montre .NET à jour du contrat 2.3.0 dans payments-team/acme-payments-sdk-dotnet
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
    And le dépôt est un lien vers https://github.com/payments-team/acme-payments-sdk-dotnet
    And l'initialisation ne lui est pas proposée
    When Karim, membre de checkout-team, initialise le dépôt SDK .NET d'acme-payments
    Then Foundry refuse : seule l'équipe propriétaire d'acme-payments initialise son dépôt SDK
    And aucune nouvelle PR n'est ouverte

  @AC-05 @error-case
  Scenario: Un Lecteur de l'équipe propriétaire voit le dépôt mais n'initialise pas
    When Karim, Lecteur de payments-team, ouvre l'onglet « SDK » d'acme-payments
    Then il voit .NET à initialiser dans payments-team/acme-payments-sdk-dotnet
    And l'initialisation ne lui est pas proposée
    When Karim, Lecteur de payments-team, initialise le dépôt SDK .NET d'acme-payments
    Then Foundry refuse : seule l'équipe propriétaire d'acme-payments initialise son dépôt SDK
    And aucune nouvelle PR n'est ouverte

  @AC-01 @edge-case
  Scenario: S6_L'onglet propose l'initialisation à l'équipe propriétaire tant que le dépôt est à initialiser
    When Inès, membre de payments-team, ouvre l'onglet « SDK » d'acme-payments
    Then il voit .NET à initialiser dans payments-team/acme-payments-sdk-dotnet
    And l'initialisation lui est proposée

  @Q1 @error-case
  Scenario: S7_Sans Kiota à la version épinglée, aucune PR n'est ouverte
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

  @AC-05 @error-case
  Scenario: S9_Quand GitHub ne répond pas, Karim voit encore le dépôt, dans un état inconnu
    Given GitHub ne répond pas
    When Karim, membre de checkout-team, ouvre l'onglet « SDK » d'acme-payments
    Then il voit .NET dans un état inconnu dans payments-team/acme-payments-sdk-dotnet
    And le dépôt est un lien vers https://github.com/payments-team/acme-payments-sdk-dotnet
    And l'initialisation ne lui est pas proposée

  @AC-03 @error-case
  Scenario: S10_Quand GitHub ne dit pas où en est le dépôt, aucune PR n'est ouverte
    Given GitHub ne répond pas
    When Inès, membre de payments-team, initialise le dépôt SDK .NET d'acme-payments
    Then Foundry refuse : il ne sait pas où en est payments-team/acme-payments-sdk-dotnet
    And aucune nouvelle PR n'est ouverte

  @error-case
  Scenario: S11_Une API dont le contrat n'est que proposé n'est pas initialisée
    Given l'API acme-ledger, propriété de payments-team, dont le contrat n'est que proposé d'après son trafic
    And payments-team/acme-ledger-sdk-dotnet donné comme dépôt SDK .NET d'acme-ledger
    When Inès, membre de payments-team, initialise le dépôt SDK .NET d'acme-ledger
    Then Foundry refuse : acme-ledger n'a pas de contrat en vigueur dont initialiser son SDK
    And aucune nouvelle PR n'est ouverte

  @Q3 @edge-case
  Scenario: S12_Dependabot ne monte jamais Kiota : seule la régénération par Foundry change sa version
    When Inès, membre de payments-team, initialise le dépôt SDK .NET d'acme-payments
    Then Dependabot, dans le dépôt, ne propose aucune version de l'outil Kiota de .config/dotnet-tools.json
    And il propose ensemble les versions mineures et correctives des paquets Microsoft.Kiota du client, jamais une majeure
    And il propose toute version des autres paquets NuGet

  @AC-01 @AC-03 @happy-path
  Scenario: S13_La CI du dépôt porte le contrôle « Code généré intact », qui régénère comme Foundry a généré
    When Inès, membre de payments-team, initialise le dépôt SDK .NET d'acme-payments
    Then la CI du dépôt porte le contrôle « Code généré intact », qui ne fait que lire le dépôt
    And il régénère src/AcmePayments.Client/Generated/ depuis contract/acme-payments.yaml avec les options que Foundry a données à Kiota
    And il indique src/AcmePayments.Client/Custom/ pour les ajouts de l'équipe

  @AC-01 @python @happy-path
  Scenario: S14_Inès initialise le dépôt Python et une PR propose le SDK complet
    Given payments-team/acme-payments-sdk-python donné comme dépôt SDK Python d'acme-payments
    When Inès, membre de payments-team, initialise le dépôt SDK Python d'acme-payments
    Then une PR « Initialiser le SDK Python d'acme-payments 2.3.0 » est ouverte dans payments-team/acme-payments-sdk-python depuis la branche foundry/init-sdk-python
    And elle contient src/acme_payments_client/generated/ que Kiota écrit en Python sous l'espace de noms acme_payments_client.generated
    And elle contient src/acme_payments_client/__init__.py, src/acme_payments_client/custom/README.md, pyproject.toml, tests/test_mock.py, .github/workflows/ci.yml, .github/workflows/regenerate.yml, README.md, CHANGELOG.md et .foundry/manifest.json
    And elle ne contient aucun projet .NET
    And le manifeste classe src/acme_payments_client/generated/ et contract/acme-payments.yaml en « généré » et les autres fichiers en « créé une fois »
    And Dependabot propose ensemble les versions mineures et correctives des paquets microsoft-kiota du client Python, jamais une majeure

  @AC-02 @AC-03 @python @happy-path
  Scenario: S15_La CI du dépôt Python installe le client, l'essaie sur le mock et porte le contrôle « Code généré intact »
    Given payments-team/acme-payments-sdk-python donné comme dépôt SDK Python d'acme-payments
    When Inès, membre de payments-team, initialise le dépôt SDK Python d'acme-payments
    Then la CI du dépôt installe le client par pip puis lance ses tests, sur Python 3.10 et 3.13
    And les tests appellent payments.by_payment_id("pay_31Fz9c").refunds.post(body) sur le mock et attendent 201
    And la CI du dépôt porte le contrôle « Code généré intact », qui ne fait que lire le dépôt
    And il régénère src/acme_payments_client/generated/ depuis contract/acme-payments.yaml avec les options que Foundry a données à Kiota
    And il indique src/acme_payments_client/custom/ pour les ajouts de l'équipe

  @AC-06 @java @happy-path
  Scenario: S16_Inès initialise le dépôt Java et une PR propose le SDK complet
    Given payments-team/acme-payments-sdk-java donné comme dépôt SDK Java d'acme-payments
    When Inès, membre de payments-team, initialise le dépôt SDK Java d'acme-payments
    Then une PR « Initialiser le SDK Java d'acme-payments 2.3.0 » est ouverte dans payments-team/acme-payments-sdk-java depuis la branche foundry/init-sdk-java
    And elle contient src/main/java/acmepayments/client/generated/ que Kiota écrit en Java sous l'espace de noms acmepayments.client.generated
    And elle contient src/main/java/acmepayments/client/custom/README.md, pom.xml, src/test/java/acmepayments/client/MockTest.java, .github/workflows/ci.yml, .github/workflows/regenerate.yml, README.md, CHANGELOG.md et .foundry/manifest.json
    And elle ne contient aucun projet .NET
    And le manifeste classe src/main/java/acmepayments/client/generated/ et contract/acme-payments.yaml en « généré » et les autres fichiers en « créé une fois »
    And Dependabot propose ensemble les versions mineures et correctives des librairies com.microsoft.kiota du client Java, jamais une majeure

  @AC-06 @java @happy-path
  Scenario: S17_La CI du dépôt Java compile le client par Maven, l'essaie sur le mock et porte le contrôle « Code généré intact »
    Given payments-team/acme-payments-sdk-java donné comme dépôt SDK Java d'acme-payments
    When Inès, membre de payments-team, initialise le dépôt SDK Java d'acme-payments
    Then la CI du dépôt compile le client et lance son test par Maven, sur Java 8 et 21
    And le test Java appelle payments().byPaymentId("pay_31Fz9c").refunds().post(sentBody) sur le mock et attend 201
    And la CI du dépôt porte le contrôle « Code généré intact », qui ne fait que lire le dépôt
    And il régénère src/main/java/acmepayments/client/generated/ depuis contract/acme-payments.yaml avec les options que Foundry a données à Kiota
    And il indique src/main/java/acmepayments/client/custom/ pour les ajouts de l'équipe
