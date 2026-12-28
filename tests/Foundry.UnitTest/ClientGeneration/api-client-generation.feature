@client-generation
Feature: Générer par une commande, avec Kiota, le client .NET typé d'une API

  Karim, développeur du service checkout, génère dans son dépôt le client .NET typé d'acme-payments, tiré du contrat en
  vigueur que le catalogue lui sert (FR-401, FR-410). Avant toute écriture, Foundry vérifie le langage demandé et que
  Kiota est installé à la version qu'il épingle ; il lit le contrat tel que le catalogue le sert à Karim, dont le seul
  serveur est le mock de l'API, et nomme le client d'après l'API. Kiota écrit le code ; Foundry ne le retouche pas.

  Background:
    Given le catalogue tient acme-payments en version 2.3.0 avec 14 opérations, son mock à « https://microcks.acme.test »
    And le catalogue tient shipping-api dont le contrat n'est que proposé d'après son trafic

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Le client d'acme-payments est préparé depuis le contrat 2.3.0 que le catalogue sert à Karim
    Given Kiota est installé à la version épinglée par Foundry
    When Karim prépare le client « acme-payments » en « csharp »
    Then Kiota reçoit le contrat 2.3.0 d'acme-payments et ses 14 opérations
    And le seul serveur de ce contrat est le mock « https://microcks.acme.test/rest/acme-payments/2.3.0 »
    And le client s'appelle « AcmePaymentsClient », dans l'espace de noms « AcmePayments », écrit dans « src/Generated/AcmePayments »

  @AC-01 @error-path
  Scenario: S2_Une API que le catalogue ne sert pas à Karim est refusée comme une API inexistante
    Given Kiota est installé à la version épinglée par Foundry
    When Karim prépare le client « acme-ledger » en « csharp »
    Then la préparation est refusée comme celle du client « acme-inexistante »

  @AC-04 @error-path
  Scenario Outline: S3_Sans Kiota à la version épinglée, la préparation refuse avant de lire le contrat
    Given <kiota>
    When Karim prépare le client « acme-payments » en « csharp »
    Then la préparation est refusée en nommant la version de Kiota épinglée par Foundry
    And le contrat d'acme-payments n'est pas demandé au catalogue

    Examples:
      | kiota                                        |
      | Kiota n'est pas installé                     |
      | Kiota est installé à la version « 1.39.0 »   |

  @Q1 @error-path
  Scenario: S4_Un langage qui n'est pas encore livré est refusé
    Given Kiota est installé à la version épinglée par Foundry
    When Karim prépare le client « acme-payments » en « cobol »
    Then la préparation est refusée : le langage « cobol » n'est pas encore disponible, seuls « csharp, java, python, typescript, go, php, ruby, dart » sont livrés
    And le contrat d'acme-payments n'est pas demandé au catalogue

  @Q3 @error-path
  Scenario: S5_Une API dont le contrat n'est que proposé est refusée
    Given Kiota est installé à la version épinglée par Foundry
    When Karim prépare le client « shipping-api » en « csharp »
    Then la préparation est refusée : le contrat de « shipping-api » n'est que proposé

  @Q5 @happy-path
  Scenario Outline: S6_Le nom du client dérive du nom de l'API
    Then le client de l'API « <api> » s'appelle « <classe> » dans l'espace de noms « <espace> »

    Examples:
      | api            | classe               | espace        |
      | acme-payments  | AcmePaymentsClient   | AcmePayments  |
      | Order API      | OrderAPIClient       | OrderAPI      |
      | 3d-secure      | Api3dSecureClient    | Api3dSecure   |

  @Q5 @happy-path
  Scenario Outline: S7_Le nom du client Python est un paquet que Python sait importer
    Then le client Python de l'API « <api> » s'appelle « <classe> » dans le paquet « <paquet> »

    Examples:
      | api            | classe               | paquet         |
      | acme-payments  | AcmePaymentsClient   | acme_payments  |
      | Order API      | OrderApiClient       | order_api      |
      | 3d-secure      | Api3dSecureClient    | api_3d_secure  |
      | class          | ApiClassClient       | api_class      |
      | Import         | ApiImportClient      | api_import     |
      | None           | ApiNoneClient        | api_none       |
      | list           | ApiListClient        | api_list       |
      | class-registry | ClassRegistryClient  | class_registry |

  @Q5 @happy-path
  Scenario Outline: S8_Le nom du client Java est un paquet que Java sait compiler
    Then le client Java de l'API « <api> » s'appelle « <classe> » dans le paquet « <paquet> »

    Examples:
      | api            | classe               | paquet                   |
      | acme-payments  | AcmePaymentsClient   | generated.acmepayments   |
      | Order API      | OrderApiClient       | generated.orderapi       |
      | orders         | OrdersClient         | generated.orders         |
      | 3d-secure      | Api3dSecureClient    | generated.api3dsecure    |
      | class          | ApiClassClient       | generated.apiclass       |
      | Import         | ApiImportClient      | generated.apiimport      |
      | True           | ApiTrueClient        | generated.apitrue        |
      | map            | ApiMapClient         | generated.apimap         |
      | input stream   | ApiInputStreamClient | generated.apiinputstream |
      | class-registry | ClassRegistryClient  | generated.classregistry  |
