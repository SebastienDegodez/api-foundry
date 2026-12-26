@local-client-generation
Feature: Générer le code client depuis le fichier d'un contrat, sans instance Foundry

  Karim, développeur du service checkout, a le contrat d'acme-payments dans un fichier et aucune instance Foundry à
  portée (FR-401, FR-405, FR-410). Le fichier fait foi : le code est nommé d'après le titre du contrat ou le nom que Karim
  donne, à la version du contrat, et ses serveurs sont gardés, puisqu'il n'y a pas de mock à viser. Le verrou de Kiota
  garde les opérations choisies. Un contrat qui ne se suffit pas à lui-même est refusé avant toute écriture.

  Background:
    Given Kiota est installé à la version épinglée par Foundry
    And Karim a le contrat acme-payments 2.3.0 dans un fichier

  @AC-01 @walking-skeleton @happy-path
  Scenario Outline: S1_Le code est préparé depuis le fichier, nommé d'après le titre du contrat
    When Karim prépare le code en « <langage> » depuis son fichier
    Then Kiota reçoit le contrat du fichier, avec ses 14 opérations et son serveur
    And le code d'« acme-payments » « 2.3.0 » est écrit dans « <dossier> »

    Examples:
      | langage | dossier                              |
      | csharp  | src/Generated/AcmePayments           |
      | python  | src/generated/acme_payments          |
      | java    | src/main/java/generated/acmepayments |

  @AC-01 @happy-path
  Scenario: S2_Karim donne lui-même le nom quand le titre du contrat ne lui convient pas
    Given le titre du contrat est « Acme Payments API (public) »
    When Karim prépare le code d'« acme-payments » en « csharp » depuis son fichier
    Then le code d'« acme-payments » « 2.3.0 » est écrit dans « src/Generated/AcmePayments »

  @AC-02 @happy-path
  Scenario: S3_Seule l'opération demandée est confiée à Kiota
    When Karim prépare le code en « csharp » depuis son fichier avec les opérations « refunds.create »
    Then Kiota ne génère que « /payments/{paymentId}/refunds#POST »

  @AC-02 @happy-path
  Scenario: S4_Le verrou garde les opérations choisies, le fichier donne la version
    Given le verrou du dépôt tient la version « 2.3.0 » et le filtre « /payments/{paymentId}/refunds#POST »
    And Karim a le contrat acme-payments 2.4.0 dans un fichier
    When Karim prépare le code en « csharp » depuis son fichier
    Then le code d'« acme-payments » « 2.4.0 » est écrit dans « src/Generated/AcmePayments »
    And Kiota ne génère que « /payments/{paymentId}/refunds#POST »

  @AC-02 @error-path
  Scenario: S5_Le code d'une autre API, dans le même dossier, n'est pas remplacé
    Given le dossier « src/generated/acme_payments » tient le code Python de l'API « Acme%20Payments »
    When Karim prépare le code en « python » depuis son fichier
    Then la préparation est refusée : le dossier tient le code d'une autre API

  @AC-02 @happy-path
  Scenario: S6_Un verrou écrit par une autre version de Kiota est signalé
    Given le verrou du dépôt a été écrit par Kiota « 1.39.0 »
    When Karim prépare le code en « csharp » depuis son fichier
    Then Karim est averti que Kiota « 1.39.0 » a écrit le verrou

  @AC-03 @happy-path
  Scenario: S7_L'adresse que le code appelle est celle du premier serveur du contrat
    When Karim prépare le code en « csharp » depuis son fichier
    Then le code appelle « https://payments.acme.internal/v2 »

  @AC-03 @happy-path
  Scenario Outline: S8_Un contrat sans adresse utilisable laisse Karim la donner
    Given le serveur du contrat est « <serveur> »
    When Karim prépare le code en « csharp » depuis son fichier
    Then l'adresse de l'API reste à donner

    Examples:
      | serveur                    |
      |                            |
      | /v2                        |
      | https://{env}.acme.test/v2 |
      | ftp://payments.acme.test   |

  @AC-04 @error-path
  Scenario Outline: S9_Un texte qui n'est pas un contrat OpenAPI 3 avec un titre et une version est refusé
    Given le fichier de Karim contient « <texte> »
    When Karim prépare le code en « csharp » depuis son fichier
    Then la préparation est refusée : ce n'est pas un contrat OpenAPI 3

    Examples:
      | texte                                                              |
      | bonjour                                                            |
      | {swagger: "2.0", info: {title: a, version: "1"}, paths: {}}        |
      | {openapi: 3.0.3, info: {title: "", version: "1"}, paths: {}}       |
      | {openapi: 3.0.3, info: {title: a, version: ""}, paths: {}}         |
      | {openapi: 3.0.3                                                    |
      | [openapi, 3.0.3]                                                   |

  @AC-04 @error-path
  Scenario: S10_Un contrat qui renvoie à un autre fichier est refusé en nommant le renvoi
    Given un schéma du contrat est dans « ./common.yaml#/components/schemas/Money »
    When Karim prépare le code en « csharp » depuis son fichier
    Then la préparation est refusée : le contrat renvoie à « ./common.yaml#/components/schemas/Money »

  @AC-04 @happy-path
  Scenario: S13_Un contrat qui nomme ses schémas à sa façon ou garde un exemple ailleurs se suffit à lui-même
    Given un discriminant du contrat nomme le schéma « com.acme.Card »
    And un exemple du contrat est gardé à « https://acme.test/refund.json »
    When Karim prépare le code en « csharp » depuis son fichier
    Then le code d'« acme-payments » « 2.3.0 » est écrit dans « src/Generated/AcmePayments »

  @AC-01 @happy-path
  Scenario: S14_Un contrat qui factorise son YAML est confié à Kiota déplié, sous une forme qu'il sait lire
    Given le fichier de Karim commence par une marque d'ordre des octets et contient
      """
      openapi: 3.1.0
      x-common: &common { version: 1.2.0 }
      x-list: &list
        get: { operationId: orders.list, responses: { "200": { description: ok } } }
      info: { <<: *common, title: orders }
      servers: [{ url: https://orders.acme.test/v1, description: production }]
      paths:
        /orders: { <<: *list }
      """
    When Karim prépare le code en « csharp » depuis son fichier avec les opérations « orders.list »
    Then le code d'« orders » « 1.2.0 » est écrit dans « src/Generated/Orders »
    And Kiota ne génère que « /orders#GET »
    And le code appelle « https://orders.acme.test/v1 »
    And Kiota lit un contrat sans alias, sans clé de fusion ni accolades

  @AC-04 @error-path
  Scenario: S11_Une opération que le contrat ne nomme pas est refusée
    When Karim prépare le code en « csharp » depuis son fichier avec les opérations « refunds.archive »
    Then la préparation est refusée en nommant l'opération « refunds.archive »

  @AC-04 @error-path
  Scenario: S12_Sans Kiota à la version épinglée, la préparation est refusée
    Given Kiota n'est pas installé
    When Karim prépare le code en « csharp » depuis son fichier
    Then la préparation est refusée en nommant la version de Kiota épinglée
