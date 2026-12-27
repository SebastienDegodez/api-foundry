@sdk-regeneration-azure-devops
Feature: Régénérer le SDK d'un dépôt Azure DevOps par une PR de son pipeline quand un nouveau contrat est en vigueur

  Inès, propriétaire de l'API acme-payments dans payments-team, merge un nouveau contrat dans payments/acme-payments-contract, sur
  Azure Repos. Les règles sont celles de GitHub : Foundry lance une fois par version le pipeline de régénération du dépôt SDK en
  nommant le dépôt et le commit du contrat, et une vérification planifiée rattrape un lancement perdu. Le pipeline présente le jeton
  qu'Azure DevOps signe pour son organisation. Foundry ne le croit que si un administrateur a déclaré cette organisation et ne l'a
  pas retirée, et ne lui donne que le contrat de l'API de son dépôt, depuis sa branche par défaut.

  Background:
    Given l'API acme-payments en version 2.3.0, propriété de payments-team, importée de contoso/payments/acme-payments-contract
    And contoso/payments/acme-payments-sdk-dotnet donné comme dépôt SDK .NET d'acme-payments, autonome sur le contrat 2.3.0
    And Thomas a déclaré l'organisation contoso
    And Foundry a déjà suivi le contrat 2.3.0

  @AC-01 @AC-02 @walking-skeleton @happy-path
  Scenario: Z1_Le contrat 2.4.0 mergé sur Azure Repos lance le pipeline du dépôt SDK avec son dépôt et son commit
    Given le contrat 2.4.0 mergé dans contoso/payments/acme-payments-contract au commit 3f9c2a1
    When Foundry importe acme-payments 2.4.0
    Then Foundry lance une fois le pipeline de contoso/payments/acme-payments-sdk-dotnet pour acme-payments 2.4.0 avec « contoso/payments/acme-payments-contract @ 3f9c2a1 »

  @AC-01 @edge-case
  Scenario: Z2_Une version déjà suivie ne lance pas le pipeline une seconde fois
    Given le contrat 2.4.0 mergé dans contoso/payments/acme-payments-contract au commit 3f9c2a1
    And Foundry importe acme-payments 2.4.0
    When Foundry relit les APIs importées
    Then Foundry lance une fois le pipeline de contoso/payments/acme-payments-sdk-dotnet pour acme-payments 2.4.0 avec « contoso/payments/acme-payments-contract @ 3f9c2a1 »

  @AC-03 @error-case
  Scenario: Z3_Un lancement perdu n'empêche pas l'import, et le contrôle nocturne lit quand même la nouvelle version
    Given le contrat 2.4.0 mergé dans contoso/payments/acme-payments-contract au commit 3f9c2a1
    And Azure DevOps refuse les lancements
    When Foundry importe acme-payments 2.4.0
    Then Foundry ne lance aucun pipeline
    And le pipeline de payments/acme-payments-sdk-dotnet lit que la dernière version importée est 2.4.0, de contoso/payments/acme-payments-contract @ 3f9c2a1

  @AC-02 @happy-path
  Scenario: Z4_Le pipeline reçoit le contrat du commit octet pour octet
    Given Foundry a suivi le contrat 2.4.0 de contoso/payments/acme-payments-contract au commit 3f9c2a1
    When le pipeline de payments/acme-payments-sdk-dotnet demande le contrat du commit 3f9c2a1
    Then il reçoit les octets du fichier de ce commit

  @AC-04 @error-case
  Scenario Outline: Z5_Un pipeline qui n'est pas celui du dépôt SDK sur sa branche par défaut est refusé sans contenu
    Given Foundry a suivi le contrat 2.4.0 de contoso/payments/acme-payments-contract au commit 3f9c2a1
    When le pipeline de <pipeline> demande le contrat du commit 3f9c2a1
    Then Foundry refuse : le contrat d'acme-payments est réservé au pipeline de son dépôt SDK et à son équipe
    And il ne reçoit aucun octet du contrat
    And le journal de Foundry garde ce que son jeton nommait, à côté du dépôt attendu

    Examples:
      | pipeline                                                               |
      | checkout/order-web                                                     |
      | payments/acme-payments-sdk-dotnet, sur une autre branche               |
      | payments/acme-payments-sdk-dotnet, sur un tag du nom de sa branche par défaut |
      | payments/acme-payments-sdk-dotnet, pour une pull request               |

  @AC-05 @error-case
  Scenario: Z6_L'organisation retirée ferme à l'appel suivant, et la déclarer de nouveau rouvre
    Given Foundry a suivi le contrat 2.4.0 de contoso/payments/acme-payments-contract au commit 3f9c2a1
    And le pipeline de payments/acme-payments-sdk-dotnet a reçu le contrat du commit 3f9c2a1
    When Thomas retire l'organisation contoso
    And le même jeton demande de nouveau le contrat du commit 3f9c2a1
    Then Foundry refuse : l'organisation de ce pipeline n'est pas déclarée
    And il ne reçoit aucun octet du contrat
    When Thomas déclare de nouveau l'organisation contoso
    And le même jeton demande de nouveau le contrat du commit 3f9c2a1
    Then il reçoit les octets du fichier de ce commit

  @AC-04 @error-case
  Scenario: Z7_Le pipeline d'une organisation que personne n'a déclarée est refusé
    When le pipeline du même dépôt, d'une autre organisation, demande le contrat du commit 3f9c2a1
    Then Foundry refuse : l'organisation de ce pipeline n'est pas déclarée
    And il ne reçoit aucun octet du contrat

  @AC-04 @AC-05 @error-case
  Scenario: Z7b_Une autre organisation déclarée ne vaut pas pour le dépôt de contoso, même s'il y a le même identifiant
    Given Foundry a suivi le contrat 2.4.0 de contoso/payments/acme-payments-contract au commit 3f9c2a1
    And Thomas a déclaré l'organisation fabrikam
    When le pipeline du même dépôt, d'une autre organisation, demande le contrat du commit 3f9c2a1
    Then Foundry refuse : le contrat d'acme-payments est réservé au pipeline de son dépôt SDK et à son équipe
    And il ne reçoit aucun octet du contrat

  @AC-04 @error-case
  Scenario: Z7c_Un autre pipeline du dépôt SDK ne lit rien
    Given Foundry a suivi le contrat 2.4.0 de contoso/payments/acme-payments-contract au commit 3f9c2a1
    When le pipeline de payments/acme-payments-sdk-dotnet, créé à la main sur sa branche par défaut, demande le contrat du commit 3f9c2a1
    Then Foundry refuse : le contrat d'acme-payments est réservé au pipeline de son dépôt SDK et à son équipe
    And il ne reçoit aucun octet du contrat

  @error-case
  Scenario: Z8_Le pipeline révoqué ne lit rien et n'est pas lancé, jusqu'à ce que son dépôt soit donné de nouveau
    Given Foundry a suivi le contrat 2.4.0 de contoso/payments/acme-payments-contract au commit 3f9c2a1
    And Inès a révoqué le pipeline de contoso/payments/acme-payments-sdk-dotnet pour acme-payments
    When le pipeline de payments/acme-payments-sdk-dotnet demande le contrat du commit 3f9c2a1
    Then Foundry refuse : le contrat d'acme-payments est réservé au pipeline de son dépôt SDK et à son équipe
    And il ne reçoit aucun octet du contrat
    And le journal de Foundry garde ce que son jeton nommait, sans dépôt attendu
    Given le contrat 2.5.0 mergé dans contoso/payments/acme-payments-contract au commit 4a0d3b2
    When Foundry importe acme-payments 2.5.0
    Then Foundry lance une fois le pipeline de contoso/payments/acme-payments-sdk-dotnet pour acme-payments 2.4.0 avec « contoso/payments/acme-payments-contract @ 3f9c2a1 »
    Given Thomas donne de nouveau contoso/payments/acme-payments-sdk-dotnet comme dépôt SDK d'acme-payments
    When Foundry relit les APIs importées
    Then le pipeline de payments/acme-payments-sdk-dotnet lit que la dernière version importée est 2.5.0, de contoso/payments/acme-payments-contract @ 4a0d3b2

  @error-case
  Scenario: Z9_Un dépôt SDK recréé sous le même nom ne lit rien
    Given Foundry a suivi le contrat 2.4.0 de contoso/payments/acme-payments-contract au commit 3f9c2a1
    And contoso/payments/acme-payments-sdk-dotnet est supprimé, puis recréé sous le même nom
    When le pipeline du nouveau dépôt demande le contrat du commit 3f9c2a1
    Then Foundry refuse : le contrat d'acme-payments est réservé au pipeline de son dépôt SDK et à son équipe
    And il ne reçoit aucun octet du contrat

  @error-case
  Scenario: Z10_Le pipeline d'une API supprimée du catalogue ne lit rien et n'est pas lancé, sans qu'Azure DevOps soit interrogé
    Given Foundry a suivi le contrat 2.4.0 de contoso/payments/acme-payments-contract au commit 3f9c2a1
    And le contrat 2.5.0 mergé dans contoso/payments/acme-payments-contract au commit 4a0d3b2
    And Nadia a supprimé acme-payments du catalogue
    When Foundry importe acme-payments 2.5.0
    And le pipeline de payments/acme-payments-sdk-dotnet demande le contrat du commit 3f9c2a1
    Then Foundry refuse : le contrat d'acme-payments est réservé au pipeline de son dépôt SDK et à son équipe
    And il ne reçoit aucun octet du contrat
    And le journal de Foundry garde ce que son jeton nommait, sans dépôt attendu
    And Azure DevOps n'a pas été interrogé depuis la suppression

  @happy-path
  Scenario: Z11_L'API rétablie, son pipeline lit de nouveau, et la version importée entre-temps le lance
    Given Foundry a suivi le contrat 2.4.0 de contoso/payments/acme-payments-contract au commit 3f9c2a1
    And le contrat 2.5.0 mergé dans contoso/payments/acme-payments-contract au commit 4a0d3b2
    And Nadia a supprimé acme-payments du catalogue
    And Foundry importe acme-payments 2.5.0
    When Nadia rétablit acme-payments
    And le pipeline de payments/acme-payments-sdk-dotnet demande le contrat du commit 3f9c2a1
    Then il reçoit les octets du fichier de ce commit
    When Foundry relit les APIs importées
    Then le pipeline de payments/acme-payments-sdk-dotnet lit que la dernière version importée est 2.5.0, de contoso/payments/acme-payments-contract @ 4a0d3b2
    And Foundry lance le pipeline de contoso/payments/acme-payments-sdk-dotnet pour acme-payments 2.5.0
