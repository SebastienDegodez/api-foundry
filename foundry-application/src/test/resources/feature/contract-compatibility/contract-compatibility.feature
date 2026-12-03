@contract-compatibility
Feature: Être alerté d'un changement cassant

  Inès, propriétaire du contrat Order API, voit tout changement cassant d'un contrat proposé par Foundry, avec la version
  majeure suggérée, afin de ne jamais casser un consommateur sans l'avoir décidé en connaissance de cause (E1.14).
  L'algorithme versionné diff.classifier v1 compare le contrat tel qu'il est au contrat proposé et classe chaque
  différence : cassante, compatible ou risquée pour les clients (E1.12, PRD §8). Les contrats de référence sont ceux de
  « reference/order-api-1.3-compatibility/ » : Order API 1.3.0, dont la création de commande exige customer.id et
  customer.email, et dont l'enum status des réponses vaut PENDING, PAID. La lecture de leur forme par swagger-parser est
  prouvée sur les mêmes fichiers par les tests de foundry-infrastructure ; l'écran par ceux de foundry-app.

  Background:
    Given Order API 1.3.0 dans « openapi.yaml » du dépôt payments/order-api de payments-team, auditée

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Retirer une valeur d'enum est cassant et appelle une version majeure
    Given la version que Foundry propose retire PAID de l'enum status
    When Inès ouvre la prévisualisation de « git:openapi.yaml »
    Then « diff.classifier v1 » marque le contrat cassant
    And les changements sont :
      | opération              | partie | emplacement | changement      | valeur | verdict |
      | POST /orders           | 201    | body.status | enum-value      | PAID   | breaking |
      | GET /orders/{orderId}  | 200    | body.status | enum-value      | PAID   | breaking |
    And la version 2.0.0 est suggérée à la place de 1.3.0

  @AC-02 @happy-path
  Scenario: S2_Rendre un champ de requête facultatif est compatible
    Given la version que Foundry propose rend customer.email facultatif dans la requête de création de commande
    When Inès ouvre la prévisualisation de « git:openapi.yaml »
    Then « diff.classifier v1 » marque le contrat compatible
    And les changements sont :
      | opération    | partie  | emplacement         | changement | valeur | verdict    |
      | POST /orders | request | body.customer.email | required   |        | compatible |
    And la version 1.4.0 est suggérée à la place de 1.3.0

  @AC-03 @happy-path
  Scenario: S3_Ajouter une valeur d'enum dans une réponse est risqué pour les clients
    Given la version que Foundry propose ajoute SHIPPED à l'enum status des réponses
    When Inès ouvre la prévisualisation de « git:openapi.yaml »
    Then « diff.classifier v1 » marque le contrat risqué pour les clients, en avertissement
    And les changements sont :
      | opération             | partie | emplacement | changement | valeur  | verdict |
      | POST /orders          | 201    | body.status | enum-value | SHIPPED | risky   |
      | GET /orders/{orderId} | 200    | body.status | enum-value | SHIPPED | risky   |
    And la version 1.4.0 est suggérée à la place de 1.3.0

  @rules
  Scenario: S4_Une propriété requise ajoutée à la requête est un seul changement, cassant
    Given la version que Foundry propose exige customer.phone dans la requête de création de commande
    When Inès ouvre la prévisualisation de « git:openapi.yaml »
    Then « diff.classifier v1 » marque le contrat cassant
    And les changements sont :
      | opération    | partie  | emplacement         | changement | valeur | verdict  |
      | POST /orders | request | body.customer.phone | property   |        | breaking |

  @rules
  Scenario: S5_Une opération retirée est un seul changement, sans le détail de ses champs
    Given la version que Foundry propose retire l'opération GET /orders/{orderId}
    When Inès ouvre la prévisualisation de « git:openapi.yaml »
    Then « diff.classifier v1 » marque le contrat cassant
    And les changements sont :
      | opération             | partie | emplacement | changement | valeur | verdict  |
      | GET /orders/{orderId} |        |             | operation  |        | breaking |

  @rules
  Scenario: S6_Une forme inchangée appelle une version de correctif
    Given la version que Foundry propose ne change que la description de la création de commande
    When Inès ouvre la prévisualisation de « git:openapi.yaml »
    Then « diff.classifier v1 » marque le contrat inchangé
    And aucun changement n'est listé
    And la version 1.3.1 est suggérée à la place de 1.3.0

  @rules
  Scenario: S7_Une version non numérotée n'a pas de suggestion
    Given Order API « v1 » dans « openapi.yaml » du dépôt payments/order-api de payments-team, auditée
    And la version que Foundry propose retire PAID de l'enum status
    When Inès ouvre la prévisualisation de « git:openapi.yaml »
    Then « diff.classifier v1 » marque le contrat cassant
    And aucune version n'est suggérée à la place de « v1 »

  @error-case
  Scenario: S9_Un contrat trop grand pour être comparé est signalé non classé, sans bloquer la prévisualisation
    Given la version que Foundry propose est trop grande pour être comparée
    When Inès ouvre la prévisualisation de « git:openapi.yaml »
    Then « diff.classifier v1 » marque le contrat non classé
    And aucun changement n'est listé
    And aucune version n'est suggérée

  @delivery
  Scenario: S8_La pull request reprend la compatibilité que la prévisualisation montre
    Given la version que Foundry propose retire PAID de l'enum status
    When Inès ouvre la pull request de la prévisualisation de « git:openapi.yaml »
    Then la description de la pull request dit le contrat cassant, par « diff.classifier v1 », avec la version 2.0.0 suggérée
