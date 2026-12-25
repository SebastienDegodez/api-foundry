@locked-client-generation
Feature: Générer seulement les opérations utilisées, fixées par le verrou kiota-lock.json

  Karim, développeur du service checkout, génère dans son dépôt le code des seules opérations d'acme-payments qu'il
  appelle (FR-401, FR-405). Chaque nom d'opération est l'operationId du contrat, que Foundry traduit en filtre de Kiota
  (chemin#MÉTHODE). Kiota écrit à côté du code son verrou kiota-lock.json : l'emplacement du contrat, nommé avec sa
  version, et les filtres. Dès que ce verrou existe, la commande sans --update redemande au catalogue le contrat à la
  version du verrou et repasse les mêmes filtres ; seule --update passe au contrat en vigueur. Le catalogue ne sert que la
  version en vigueur ou une version antérieure qui l'a été, jamais une version seulement proposée par une pull request.
  Foundry relit le verrou, ne l'écrit jamais.

  Background:
    Given le catalogue tient acme-payments en vigueur en version 2.3.0
    And Kiota est installé à la version épinglée par Foundry

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Sans verrou, seule l'opération demandée est confiée à Kiota, avec le contrat 2.3.0 nommé par sa version
    Given le dépôt checkout n'a pas de verrou pour acme-payments
    When Karim prépare le client « acme-payments » en « csharp » avec les opérations « refunds.create »
    Then Kiota reçoit le contrat 2.3.0 d'acme-payments
    And Kiota ne génère que « /payments/{paymentId}/refunds#POST »
    And Kiota lit le contrat dans « src/Generated/AcmePayments-2.3.0.openapi.yaml »

  @AC-01 @happy-path
  Scenario: S2_Plusieurs opérations donnent chacune son filtre, dans l'ordre demandé
    Given le dépôt checkout n'a pas de verrou pour acme-payments
    When Karim prépare le client « acme-payments » en « csharp » avec les opérations « refunds.create,refunds.get »
    Then Kiota ne génère que « /payments/{paymentId}/refunds#POST » et « /refunds/{refundId}#GET »

  @AC-01 @happy-path
  Scenario: S3_Sans verrou ni opération demandée, tout le client est confié à Kiota
    Given le dépôt checkout n'a pas de verrou pour acme-payments
    When Karim prépare le client « acme-payments » en « csharp »
    Then Kiota reçoit le contrat 2.3.0 d'acme-payments
    And Kiota génère toutes les opérations

  @AC-02 @happy-path
  Scenario: S4_Avec un verrou, la commande sans --update reprend la version et les filtres du verrou
    Given le verrou du dépôt checkout désigne « ../AcmePayments-2.3.0.openapi.yaml » avec le filtre « /payments/{paymentId}/refunds#POST »
    And le contrat en vigueur d'acme-payments est passé en version 2.4.0, qui ajoute refundReference à refunds.create
    When Sofia prépare le client « acme-payments » en « csharp »
    Then Kiota reçoit le contrat 2.3.0 d'acme-payments, sans refundReference
    And Kiota ne génère que « /payments/{paymentId}/refunds#POST »
    And Kiota lit le contrat dans « src/Generated/AcmePayments-2.3.0.openapi.yaml »
    And Sofia n'est avertie de rien sur la version de Kiota

  @AC-03 @happy-path
  Scenario: S5_Avec --update, les opérations du verrou passent au contrat en vigueur
    Given le verrou du dépôt checkout désigne « ../AcmePayments-2.3.0.openapi.yaml » avec le filtre « /payments/{paymentId}/refunds#POST »
    And le contrat en vigueur d'acme-payments est passé en version 2.4.0, qui ajoute refundReference à refunds.create
    When Karim met à jour le client « acme-payments » en « csharp »
    Then Kiota reçoit le contrat 2.4.0 d'acme-payments, avec refundReference
    And Kiota ne génère que « /payments/{paymentId}/refunds#POST »
    And Kiota lit le contrat dans « src/Generated/AcmePayments-2.4.0.openapi.yaml »

  @AC-04 @error-path
  Scenario Outline: S6_Une opération que le contrat ne nomme pas est refusée avant Kiota, nommée
    Given le dépôt checkout n'a pas de verrou pour acme-payments
    When Karim prépare le client « acme-payments » en « csharp » avec les opérations « <demandées> »
    Then la préparation est refusée en nommant les opérations inconnues « <inconnues> »
    And rien n'est confié à Kiota

    Examples:
      | demandées                                        | inconnues                       |
      | refunds.archive                                  | refunds.archive                 |
      | refunds.create,refunds.archive                   | refunds.archive                 |
      | refunds.archive,payments.archive                 | refunds.archive,payments.archive |

  @Q3 @error-path
  Scenario: S7_Une opération se nomme par son operationId, jamais par son chemin et sa méthode
    Given le dépôt checkout n'a pas de verrou pour acme-payments
    When Karim prépare le client « acme-payments » en « csharp » avec les opérations « POST /payments/{paymentId}/refunds »
    Then la préparation est refusée en nommant les opérations inconnues « POST /payments/{paymentId}/refunds »

  @Q1 @error-path
  Scenario: S8_Une version du verrou que le catalogue ne sert plus est refusée en la nommant
    Given le verrou du dépôt checkout désigne « ../AcmePayments-2.2.0.openapi.yaml » avec le filtre « /payments/{paymentId}/refunds#POST »
    When Sofia prépare le client « acme-payments » en « csharp »
    Then la préparation est refusée : acme-payments 2.2.0 n'est plus servie
    And rien n'est confié à Kiota

  @Q2 @happy-path
  Scenario: S9_Avec un verrou, --ops remplace les opérations et garde la version du verrou
    Given le verrou du dépôt checkout désigne « ../AcmePayments-2.3.0.openapi.yaml » avec le filtre « /payments/{paymentId}/refunds#POST »
    And le contrat en vigueur d'acme-payments est passé en version 2.4.0, qui ajoute refundReference à refunds.create
    When Karim prépare le client « acme-payments » en « csharp » avec les opérations « refunds.get »
    Then Kiota reçoit le contrat 2.3.0 d'acme-payments, sans refundReference
    And Kiota ne génère que « /refunds/{refundId}#GET »

  @Q2 @happy-path
  Scenario: S10_Avec --update et --ops, les opérations demandées passent au contrat en vigueur
    Given le verrou du dépôt checkout désigne « ../AcmePayments-2.3.0.openapi.yaml » avec le filtre « /payments/{paymentId}/refunds#POST »
    And le contrat en vigueur d'acme-payments est passé en version 2.4.0, qui ajoute refundReference à refunds.create
    When Karim met à jour le client « acme-payments » en « csharp » avec les opérations « refunds.get »
    Then Kiota reçoit le contrat 2.4.0 d'acme-payments, avec refundReference
    And Kiota ne génère que « /refunds/{refundId}#GET »

  @Q4 @error-path
  Scenario: S11_Un verrou qui ne désigne pas un contrat servi par Foundry est refusé sans --update
    Given le verrou du dépôt checkout désigne « ../../../../tmp/foundry-client-x1/openapi.yaml » avec le filtre « /payments/{paymentId}/refunds#POST »
    When Sofia prépare le client « acme-payments » en « csharp »
    Then la préparation est refusée : le verrou « src/Generated/AcmePayments/kiota-lock.json » ne désigne pas un contrat servi par Foundry
    And rien n'est confié à Kiota

  @Q4 @happy-path
  Scenario: S12_Avec --update, un tel verrou passe au contrat en vigueur avec ses filtres
    Given le verrou du dépôt checkout désigne « ../../../../tmp/foundry-client-x1/openapi.yaml » avec le filtre « /payments/{paymentId}/refunds#POST »
    When Karim met à jour le client « acme-payments » en « csharp »
    Then Kiota reçoit le contrat 2.3.0 d'acme-payments
    And Kiota ne génère que « /payments/{paymentId}/refunds#POST »

  @Q4 @happy-path
  Scenario: S13_Les chemins que le verrou exclut sont repassés à Kiota tels quels
    Given le verrou du dépôt checkout désigne « ../AcmePayments-2.3.0.openapi.yaml » avec le filtre « /payments/** » et l'exclusion « /payments/{paymentId}/refunds#GET »
    When Sofia prépare le client « acme-payments » en « csharp »
    Then Kiota inclut « /payments/** » et exclut « /payments/{paymentId}/refunds#GET »

  @Q1 @error-path
  Scenario: S14_Une version seulement proposée par une pull request n'est pas servie, même si Microcks la tient
    Given une pull request ouverte propose acme-payments en version 2.4.0, que Microcks tient
    And le verrou du dépôt checkout désigne « ../AcmePayments-2.4.0.openapi.yaml » avec le filtre « /payments/{paymentId}/refunds#POST »
    When Sofia prépare le client « acme-payments » en « csharp »
    Then la préparation est refusée : acme-payments 2.4.0 n'est plus servie
    And rien n'est confié à Kiota

  @Q4 @happy-path
  Scenario: S15_Un verrou écrit par une autre version de Kiota est repris, avec un avertissement
    Given le verrou du dépôt checkout, écrit par Kiota 1.39.0, désigne « ../AcmePayments-2.3.0.openapi.yaml » avec le filtre « /payments/{paymentId}/refunds#POST »
    When Sofia prépare le client « acme-payments » en « csharp »
    Then Kiota reçoit le contrat 2.3.0 d'acme-payments
    And Sofia est avertie que le verrou a été écrit par Kiota 1.39.0, que la version épinglée réécrit

  @AC-03 @error-path
  Scenario Outline: S16_Une opération du verrou que le contrat n'a plus est refusée, au lieu de disparaître du client
    Given le verrou du dépôt checkout désigne « ../AcmePayments-2.3.0.openapi.yaml » avec le filtre « <filtre> »
    And le contrat en vigueur d'acme-payments est passé en version 2.4.0, qui ajoute refundReference à refunds.create
    When Karim met à jour le client « acme-payments » en « csharp »
    Then la préparation est refusée : le contrat n'a plus « <filtre> », que garde le verrou
    And rien n'est confié à Kiota

    Examples:
      | filtre                         |
      | /payments/{paymentId}/refunds#DELETE |
      | /payments/{paymentId}/chargebacks#POST |
      | /chargebacks/**                      |

  @AC-03 @happy-path
  Scenario: S17_Avec --ops, le client repart des opérations nommées quand le contrat n'a plus celles du verrou
    Given le verrou du dépôt checkout désigne « ../AcmePayments-2.3.0.openapi.yaml » avec le filtre « /payments/{paymentId}/chargebacks#POST »
    And le contrat en vigueur d'acme-payments est passé en version 2.4.0, qui ajoute refundReference à refunds.create
    When Karim met à jour le client « acme-payments » en « csharp » avec les opérations « refunds.create »
    Then Kiota reçoit le contrat 2.4.0 d'acme-payments, avec refundReference
    And Kiota ne génère que « /payments/{paymentId}/refunds#POST »

  @Q4 @error-path
  Scenario: S18_Un verrou laissé en conflit par une fusion est refusé même avec --update
    Given une fusion a laissé des marques de conflit dans le verrou du dépôt checkout
    When Karim met à jour le client « acme-payments » en « csharp »
    Then la préparation est refusée : le verrou « src/Generated/AcmePayments/kiota-lock.json » est illisible
    And rien n'est confié à Kiota

  @AC-03 @happy-path
  Scenario: S19_Un paramètre de chemin renommé dans le contrat laisse l'opération du verrou dans le client
    Given le verrou du dépôt checkout désigne « ../AcmePayments-2.3.0.openapi.yaml » avec le filtre « /payments/{id}/refunds#POST »
    And le contrat en vigueur d'acme-payments est passé en version 2.4.0, qui ajoute refundReference à refunds.create
    When Karim met à jour le client « acme-payments » en « csharp »
    Then Kiota reçoit le contrat 2.4.0 d'acme-payments, avec refundReference
    And Kiota ne génère que « /payments/{id}/refunds#POST »

  @Q1 @happy-path
  Scenario: S20_Une version qui a été en vigueur reste servie, même si une pull request encore ouverte porte son numéro
    Given le verrou du dépôt checkout désigne « ../AcmePayments-2.3.0.openapi.yaml » avec le filtre « /payments/{paymentId}/refunds#POST »
    And une pull request ouverte et oubliée propose encore acme-payments en version 2.3.0
    And le contrat en vigueur d'acme-payments est passé en version 2.4.0, qui ajoute refundReference à refunds.create
    When Sofia prépare le client « acme-payments » en « csharp »
    Then Kiota reçoit le contrat 2.3.0 d'acme-payments, sans refundReference

  @AC-03 @edge-case
  Scenario Outline: S21_Avec --update, un verrou que Karim a fait écrire à la main par Kiota passe au contrat en vigueur
    Given le verrou du dépôt checkout désigne « <contrat> » avec le filtre « /payments/{paymentId}/refunds#POST »
    When Karim met à jour le client « acme-payments » en « csharp »
    Then Kiota reçoit le contrat 2.3.0 d'acme-payments
    And Kiota ne génère que « /payments/{paymentId}/refunds#POST »

    Examples:
      | contrat                               |
      | ../acme-payments.openapi.yaml         |
      | ../acme-payments-2.3.0.openapi.yaml   |
      | ../Acme%20Payments-1.0.0.openapi.yaml |
