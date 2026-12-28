@kiota-languages-client-generation
Feature: Générer avec Kiota le client TypeScript, Go, PHP, Ruby ou Dart d'une API

  Karim génère le client d'acme-payments dans le langage de son dépôt (FR-410), par la même commande qu'en .NET. Chaque
  langage range le client où ses projets l'attendent. En Go, les paquets d'un projet s'importent par le chemin de son module :
  Foundry le lit dans go.mod, et refuse d'écrire un code qui ne compilerait pas quand il n'y est pas.

  Background:
    Given le catalogue tient acme-payments en vigueur en version 2.3.0
    And Kiota est installé à la version épinglée par Foundry
    And le go.mod du dépôt checkout contient « module github.com/acme/checkout »

  @AC-02 @walking-skeleton @happy-path
  Scenario Outline: S1_Chaque langage a son dossier, son paquet et sa classe
    When Karim prépare le client « acme-payments » en « <langage> » avec les opérations « refunds.create »
    Then Kiota reçoit le contrat 2.3.0 d'acme-payments
    And Kiota ne génère que « /payments/{paymentId}/refunds#POST »
    And Kiota écrit en « <langage> » la classe « AcmePaymentsClient » du paquet « <paquet> » dans « <dossier>/<paquet> »
    And l'espace de noms confié à Kiota est « <espace de noms> »
    And Kiota lit le contrat dans « <dossier>/acme-payments-2.3.0.openapi.yaml »

    Examples:
      | langage    | paquet        | dossier            | espace de noms                                            |
      | typescript | acmePayments  | src/api/generated  | src.api.generated.acmePayments                            |
      | go         | acmepayments  | internal/generated | github.com/acme/checkout/internal/generated/acmepayments  |
      | php        | AcmePayments  | generated          | Generated\AcmePayments                                    |
      | ruby       | acme_payments | lib/generated      | Generated.AcmePayments                                    |
      | dart       | acme_payments | lib/src/generated  | lib.src.generated.acme_payments                           |

  @AC-02 @happy-path
  Scenario Outline: S2_Les paquets à installer sont ceux que Kiota liste pour le langage
    When Karim prépare le client « acme-payments » en « <langage> »
    Then les paquets à installer sont ceux que Kiota liste pour « <langage> », dont « <paquet> »

    Examples:
      | langage    | paquet                                |
      | typescript | @microsoft/kiota-bundle               |
      | go         | github.com/microsoft/kiota-bundle-go  |
      | php        | microsoft/kiota-bundle                |
      | ruby       | microsoft_kiota_faraday               |
      | dart       | microsoft_kiota_bundle                |

  @AC-02 @error-path
  Scenario: S3_En Go, sans go.mod, la préparation le dit et rien n'est confié à Kiota
    Given le dépôt checkout n'a pas de go.mod
    When Karim prépare le client « acme-payments » en « go »
    Then la préparation est refusée : aucun go.mod ne nomme le module du projet
    And rien n'est confié à Kiota

  @AC-02 @edge-case
  Scenario Outline: S4_Le module est lu dans go.mod tel que Go l'écrit
    Given le go.mod du dépôt checkout contient « <ligne> »
    When Karim prépare le client « acme-payments » en « go »
    Then l'espace de noms confié à Kiota est « <module>/internal/generated/acmepayments »

    Examples:
      | ligne                                       | module                         |
      | module checkout                             | checkout                       |
      | module gitlab.acme.dev/c++/checkout         | gitlab.acme.dev/c++/checkout   |
      | module (⏎ github.com/acme/checkout ⏎)       | github.com/acme/checkout       |
      | module "github.com/Acme/checkout-api/v2"    | github.com/Acme/checkout-api/v2 |
      | module  gopkg.in/acme/checkout.v1 // public | gopkg.in/acme/checkout.v1      |

  @AC-02 @error-path
  Scenario Outline: S5_Un go.mod qui ne nomme aucun module valable est refusé comme s'il manquait
    Given le go.mod du dépôt checkout contient « <ligne> »
    When Karim prépare le client « acme-payments » en « go »
    Then la préparation est refusée : aucun go.mod ne nomme le module du projet
    And rien n'est confié à Kiota

    Examples:
      | ligne                       |
      | // module checkout          |
      | module --language           |
      | module github.com//checkout |

  @AC-02 @happy-path
  Scenario Outline: S6_Le verrou du client reprend sa version et ses opérations
    Given le verrou <nom> du dépôt checkout désigne « ../acme-payments-2.3.0.openapi.yaml » avec le filtre « /payments/{paymentId}/refunds#POST »
    And le contrat en vigueur d'acme-payments est passé en version 2.4.0, qui ajoute refundReference à refunds.create
    When Karim prépare le client « acme-payments » en « <langage> »
    Then Kiota reçoit le contrat 2.3.0 d'acme-payments
    And Kiota ne génère que « /payments/{paymentId}/refunds#POST »

    Examples:
      | nom        | langage    |
      | TypeScript | typescript |
      | Go         | go         |
      | PHP        | php        |
      | Ruby       | ruby       |
      | Dart       | dart       |
