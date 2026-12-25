@java-client-generation
Feature: Générer et régénérer avec Kiota le client Java des opérations utilisées

  Karim, qui code en Java, génère dans le dépôt du service checkout le client des seules opérations d'acme-payments qu'il
  appelle (FR-401, FR-405, FR-410), par la même commande qu'en .NET et en Python : mêmes noms d'opération, même
  reproduction depuis le verrou kiota-lock.json, même --update. Le code est le paquet Java generated.acmepayments, dans
  src/main/java/generated/. Un dépôt peut tenir les clients .NET, Python et Java d'une API : chacun a son dossier et son
  verrou, et aucun n'est jamais lu ni remplacé pour un autre.

  Background:
    Given le catalogue tient acme-payments en vigueur en version 2.3.0
    And Kiota est installé à la version épinglée par Foundry

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Sans verrou, seule l'opération demandée est confiée à Kiota, avec le contrat 2.3.0
    Given le dépôt checkout n'a pas de verrou Java pour acme-payments
    When Karim prépare le client « acme-payments » en « java » avec les opérations « refunds.create »
    Then Kiota reçoit le contrat 2.3.0 d'acme-payments
    And Kiota ne génère que « /payments/{paymentId}/refunds#POST »
    And Kiota écrit en « java » la classe « AcmePaymentsClient » du paquet « acmepayments » dans « src/main/java/generated/acmepayments »
    And l'espace de noms confié à Kiota est « generated.acmepayments »
    And Kiota lit le contrat dans « src/main/java/generated/acme-payments-2.3.0.openapi.yaml »

  @AC-01 @error-path
  Scenario: S2_Une opération inconnue est refusée en la nommant, comme dans les autres langages
    Given le dépôt checkout n'a pas de verrou Java pour acme-payments
    When Karim prépare le client « acme-payments » en « java » avec les opérations « refunds.archive »
    Then la préparation est refusée en nommant les opérations inconnues « refunds.archive »
    And rien n'est confié à Kiota

  @AC-01 @happy-path
  Scenario: S3_Les paquets à installer sont ceux que Kiota liste pour Java
    Given le dépôt checkout n'a pas de verrou Java pour acme-payments
    When Karim prépare le client « acme-payments » en « java »
    Then les paquets à installer sont ceux que Kiota liste pour « java », dont « com.microsoft.kiota:microsoft-kiota-bundle »

  @AC-03 @happy-path
  Scenario: S4_Avec --update, les opérations du verrou passent au contrat en vigueur
    Given le verrou Java du dépôt checkout désigne « ../acme-payments-2.3.0.openapi.yaml » avec le filtre « /payments/{paymentId}/refunds#POST »
    And le contrat en vigueur d'acme-payments est passé en version 2.4.0, qui ajoute refundReference à refunds.create
    When Karim met à jour le client « acme-payments » en « java »
    Then Kiota reçoit le contrat 2.4.0 d'acme-payments, avec refundReference
    And Kiota ne génère que « /payments/{paymentId}/refunds#POST »
    And Kiota lit le contrat dans « src/main/java/generated/acme-payments-2.4.0.openapi.yaml »

  @AC-04 @happy-path
  Scenario: S5_Sans --update, la version et les filtres du verrou sont repris alors qu'un contrat plus récent est en vigueur
    Given le verrou Java du dépôt checkout désigne « ../acme-payments-2.3.0.openapi.yaml » avec le filtre « /payments/{paymentId}/refunds#POST »
    And le contrat en vigueur d'acme-payments est passé en version 2.4.0, qui ajoute refundReference à refunds.create
    When Karim prépare le client « acme-payments » en « java »
    Then Kiota reçoit le contrat 2.3.0 d'acme-payments, sans refundReference
    And Kiota ne génère que « /payments/{paymentId}/refunds#POST »
    And Kiota lit le contrat dans « src/main/java/generated/acme-payments-2.3.0.openapi.yaml »

  @AC-04 @error-path
  Scenario: S6_Une version du verrou qui n'est plus servie est refusée en la nommant
    Given le verrou Java du dépôt checkout désigne « ../acme-payments-2.2.0.openapi.yaml » avec le filtre « /payments/{paymentId}/refunds#POST »
    When Karim prépare le client « acme-payments » en « java »
    Then la préparation est refusée : acme-payments 2.2.0 n'est plus servie
    And rien n'est confié à Kiota

  @Q3 @happy-path
  Scenario Outline: S7_Un dépôt qui tient les trois clients régénère chacun depuis son propre verrou
    Given le verrou du dépôt checkout désigne « ../AcmePayments-2.4.0.openapi.yaml » avec le filtre « /refunds/{refundId}#GET »
    And le verrou Python du dépôt checkout désigne « ../acme-payments-2.4.0.openapi.yaml » avec le filtre « /payments#GET »
    And le verrou Java du dépôt checkout désigne « ../acme-payments-2.3.0.openapi.yaml » avec le filtre « /payments/{paymentId}/refunds#POST »
    And le contrat en vigueur d'acme-payments est passé en version 2.4.0, qui ajoute refundReference à refunds.create
    When Karim prépare le client « acme-payments » en « <langage> »
    Then Kiota reçoit le contrat <version> d'acme-payments
    And Kiota ne génère que « <filtre> »

    Examples:
      | langage | version | filtre                             |
      | java    | 2.3.0   | /payments/{paymentId}/refunds#POST |
      | python  | 2.4.0   | /payments#GET                      |
      | csharp  | 2.4.0   | /refunds/{refundId}#GET            |

  @Q3 @error-path
  Scenario Outline: S8_Un dossier Java qui tient un client d'un autre langage n'est pas remplacé, même avec --update
    Given le dossier « src/main/java/generated/acmepayments » tient un client écrit par Kiota en « <trouvé> »
    When Karim met à jour le client « acme-payments » en « java »
    Then la préparation est refusée : le dossier « src/main/java/generated/acmepayments » tient un client en « <trouvé> »
    And rien n'est confié à Kiota

    Examples:
      | trouvé |
      | CSharp |
      | Python |

  @Q1 @error-path
  Scenario Outline: S9_Le paquet d'une autre API qui donne le même nom n'est pas remplacé
    Given le verrou Java du dépôt checkout désigne « <contrat> » avec le filtre « /payments/{paymentId}/refunds#POST »
    When Karim <demande> le client « acme-payments » en « java »
    Then la préparation est refusée : « src/main/java/generated/acmepayments » tient le client d'une autre API, « <contrat> »
    And rien n'est confié à Kiota

    Examples:
      | demande    | contrat                                    |
      | prépare    | ../Acme%20Payments-1.0.0.openapi.yaml      |
      | met à jour | ../Acme%20Payments-1.0.0.openapi.yaml      |
      | met à jour | ../Acme%20Payments-1.0.0-rc.1.openapi.yaml |
      | met à jour | ../acmepayments-1.0.0.openapi.yaml         |
      | met à jour | ../AcmePayments-1.0.0.openapi.yaml         |

  @Q1 @error-path
  Scenario Outline: S10_Un verrou Java écrit à la main, qui ne nomme aucun contrat servi, est refusé sans --update
    Given le verrou Java du dépôt checkout désigne « <contrat> » avec le filtre « /payments/{paymentId}/refunds#POST »
    When Karim prépare le client « acme-payments » en « java »
    Then la préparation est refusée : le verrou « src/main/java/generated/acmepayments/kiota-lock.json » ne désigne pas un contrat servi par Foundry
    And rien n'est confié à Kiota

    Examples:
      | contrat                             |
      | ../acme-payments.openapi.yaml       |
      | ../../contract/acme-payments.yaml   |

  @Q1 @happy-path
  Scenario Outline: S11_Avec --update, un tel verrou passe au contrat en vigueur avec ses filtres
    Given le verrou Java du dépôt checkout désigne « <contrat> » avec le filtre « /payments/{paymentId}/refunds#POST »
    When Karim met à jour le client « acme-payments » en « java »
    Then Kiota reçoit le contrat 2.3.0 d'acme-payments
    And Kiota ne génère que « /payments/{paymentId}/refunds#POST »

    Examples:
      | contrat                             |
      | ../acme-payments.openapi.yaml       |
      | ../../contract/acme-payments.yaml   |
