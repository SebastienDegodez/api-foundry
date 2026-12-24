@contract-correction
Feature: Corriger son contrat par un patch minimal

  Inès, propriétaire du contrat Order API, applique la correction que l'audit propose en un patch qui ne change que les
  lignes en cause, afin de relire une correction limitée à ces lignes sans perdre ses $ref, ses commentaires ni ses
  extensions (E1.9, E1.15). La correction se prévisualise, puis part en pull request dans le dépôt de l'équipe, sa source
  primaire, et nulle part ailleurs (E2.4), telle qu'elle a été prévisualisée. Le contrat de référence est « reference/order-api-1.3-correction/openapi.yaml » :
  75 lignes commentées, une extension x-microcks-operation, quatre $ref vers common.yaml, une référence mal orthographiée
  à la ligne 24 et une création de commande sans réponse 4xx. L'éditeur YAML qui applique le patch au texte d'origine est
  prouvé ligne à ligne par les tests de foundry-infrastructure ; l'écran par ceux de foundry-app.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_La référence mal orthographiée est corrigée sur sa seule ligne
    Given Order API 1.3 dans « openapi.yaml » du dépôt payments/order-api de payments-team, dont seule la ligne 24 référence « #/components/schemas/Adress » alors que le contrat déclare « Address »
    And l'audit des contrats de payments-team
    When Inès demande la correction de « git:openapi.yaml »
    Then le constat « audit.references v1 » est corrigé en « #/components/schemas/Address » à la ligne 24
    And la prévisualisation ne modifie que la ligne 24 : 1 ligne retirée, 1 ligne ajoutée, les 76 autres identiques

  @AC-02 @happy-path
  Scenario: S2_La réponse d'erreur ajoutée laisse les commentaires à l'identique
    Given Order API 1.3 dans « openapi.yaml » du dépôt payments/order-api de payments-team, commentée, dont la création de commande ne déclare aucune réponse 4xx
    And l'audit des contrats de payments-team
    When Inès demande la correction de « git:openapi.yaml »
    Then le constat « audit.error-responses v1 » est corrigé en « 400 » à l'opération « POST /orders »
    And la prévisualisation ajoute 2 lignes après la ligne 36 et n'en retire aucune
    And chaque commentaire du contrat d'origine est présent à l'identique dans le contrat corrigé

  @AC-03 @happy-path
  Scenario: S3_Les extensions et les références restent inchangées
    Given Order API 1.3 dans « openapi.yaml » du dépôt payments/order-api de payments-team, avec son extension x-microcks-operation, ses quatre $ref vers common.yaml, la référence mal orthographiée et la création de commande sans réponse 4xx
    And l'audit des contrats de payments-team
    When Inès demande la correction de « git:openapi.yaml »
    Then les 2 constats sont corrigés
    And les lignes de l'extension x-microcks-operation et des quatre $ref vers common.yaml sont inchangées dans la prévisualisation

  @rules
  Scenario: S4_Un constat que Foundry ne sait pas corriger est laissé tel quel, avec sa raison
    Given Order API 1.3 importée dans Microcks, dont la référence « #/components/schemas/Parcel » ne ressemble à aucun schéma déclaré, avec un exemple absent et un nommage incohérent
    And l'audit des contrats de payments-team
    When Inès demande la correction de « microcks:Order API-1.3.yaml »
    Then chaque constat a cette issue :
      | règle                    | raison             |
      | audit.references v1      | no-close-component |
      | audit.error-responses v1 | corrected          |
      | audit.examples v1        | rule-not-corrected |
      | audit.naming v1          | rule-not-corrected |

  @error-case
  Scenario: S5_Un contrat modifié depuis l'audit n'est pas corrigé à l'aveugle
    Given Order API 1.3 dans « openapi.yaml » du dépôt payments/order-api de payments-team, avec son extension x-microcks-operation, ses quatre $ref vers common.yaml, la référence mal orthographiée et la création de commande sans réponse 4xx
    And l'audit des contrats de payments-team
    And deux lignes ajoutées en tête de « openapi.yaml » depuis l'audit
    When Inès demande la correction de « git:openapi.yaml »
    Then les constats « audit.references v1 » et « audit.error-responses v1 » ne sont pas corrigés : le contrat a changé depuis l'audit

  @delivery
  Scenario: S6_La pull request de la correction part dans le dépôt d'où vient le contrat
    Given Order API 1.3 dans « openapi.yaml » du dépôt payments/order-api de payments-team, avec son extension x-microcks-operation, ses quatre $ref vers common.yaml, la référence mal orthographiée et la création de commande sans réponse 4xx
    And l'audit des contrats de payments-team
    When Inès ouvre la pull request de la correction de « git:openapi.yaml »
    Then la forge reçoit, sur la branche main de payments/order-api, le seul fichier « openapi.yaml » corrigé, sur la branche de la prévisualisation
    And la forge n'écrit que si main contient encore « openapi.yaml » tel que Foundry l'a lu

  @delivery @journal
  Scenario: S10_La pull request de la correction est tracée au journal avec son auteur et son adresse
    Given Order API 1.3 dans « openapi.yaml » du dépôt payments/order-api de payments-team, avec son extension x-microcks-operation, ses quatre $ref vers common.yaml, la référence mal orthographiée et la création de commande sans réponse 4xx
    And l'audit des contrats de payments-team
    When Inès ouvre la pull request de la correction de « git:openapi.yaml »
    Then le journal de payments-team garde l'ouverture de la pull request https://github.com/payments/order-api/pull/1 par Inès pour « openapi.yaml »

  @primary-source @journal
  Scenario: S11_Une pull request refusée ne laisse aucune trace au journal
    Given Order API 1.3 importée dans Microcks, avec la référence mal orthographiée
    And l'audit des contrats de payments-team
    When Inès ouvre la pull request de la correction de « microcks:Order API-1.3.yaml »
    Then le journal de payments-team ne garde aucune ouverture de pull request

  @primary-source
  Scenario: S7_Un contrat lu dans Microcks se prévisualise mais n'est jamais écrit
    Given Order API 1.3 importée dans Microcks, avec la référence mal orthographiée
    And l'audit des contrats de payments-team
    When Inès ouvre la pull request de la correction de « microcks:Order API-1.3.yaml »
    Then la pull request est refusée : le contrat n'est pas dans le dépôt de l'équipe
    And la prévisualisation de « microcks:Order API-1.3.yaml » ne peut pas être livrée
    And la forge n'a rien reçu

  @isolation
  Scenario: S8_Le contrat d'une autre équipe reste introuvable
    Given Order API 1.3 dans « openapi.yaml » du dépôt payments/order-api de payments-team, avec son extension x-microcks-operation, ses quatre $ref vers common.yaml, la référence mal orthographiée et la création de commande sans réponse 4xx
    And l'audit des contrats de payments-team
    When Karim de claims-team demande la correction de « git:openapi.yaml »
    Then la correction est refusée : aucun audit de « git:openapi.yaml » pour claims-team
    And Karim n'a jamais lu le dépôt payments/order-api

  @isolation
  Scenario: S9_Un dépôt que la configuration de l'équipe n'autorise pas ne reçoit rien
    Given Order API 1.3 dans « openapi.yaml » du dépôt payments/order-api de payments-team, avec son extension x-microcks-operation, ses quatre $ref vers common.yaml, la référence mal orthographiée et la création de commande sans réponse 4xx
    And l'audit des contrats de payments-team
    And la configuration de payments-team qui n'autorise plus le dépôt payments/order-api
    When Inès ouvre la pull request de la correction de « git:openapi.yaml »
    Then la pull request est refusée : Foundry n'atteint pas la branche main de payments/order-api
    And la prévisualisation de « git:openapi.yaml » corrige ses constats mais ne peut pas être livrée
    And la forge n'a rien reçu

  @error-case
  Scenario: S10_Un contrat supprimé depuis l'audit ne se corrige plus
    Given Order API 1.3 dans « openapi.yaml » du dépôt payments/order-api de payments-team, avec son extension x-microcks-operation, ses quatre $ref vers common.yaml, la référence mal orthographiée et la création de commande sans réponse 4xx
    And l'audit des contrats de payments-team
    And « openapi.yaml » supprimé du dépôt depuis l'audit
    When Inès demande la correction de « git:openapi.yaml »
    Then la correction est refusée : « git:openapi.yaml » n'est plus dans sa source

  @error-case
  Scenario: S11_Un contrat modifié entre la prévisualisation et la pull request n'est pas livré
    Given Order API 1.3 dans « openapi.yaml » du dépôt payments/order-api de payments-team, avec son extension x-microcks-operation, ses quatre $ref vers common.yaml, la référence mal orthographiée et la création de commande sans réponse 4xx
    And l'audit des contrats de payments-team
    And Inès a prévisualisé la correction de « git:openapi.yaml »
    And une ligne ajoutée à la fin de « openapi.yaml » depuis la prévisualisation
    When Inès ouvre la pull request qu'elle a prévisualisée
    Then la pull request est refusée : la correction a changé depuis sa prévisualisation
    And la forge n'a rien reçu

  @checks
  Scenario: S9_La prévisualisation montre les contrôles avant ouverture, lus sur le contrat corrigé
    Given Order API 1.3 dans « openapi.yaml » du dépôt payments/order-api de payments-team, avec son extension x-microcks-operation, ses quatre $ref vers common.yaml, la référence mal orthographiée et la création de commande sans réponse 4xx
    And l'audit des contrats de payments-team
    When Inès demande la correction de « git:openapi.yaml »
    Then la prévisualisation montre les 7 contrôles de livraison passés, dans l'ordre du catalogue
    And les contrôles ont lu « openapi.yaml » corrigé comme contrat, aucun fichier d'exemples, et le titre et la description de la pull request

  @checks @error-case
  Scenario: S10_Un contrôle en échec sur le contrat corrigé refuse la pull request
    Given Order API 1.3 dans « openapi.yaml » du dépôt payments/order-api de payments-team, avec son extension x-microcks-operation, ses quatre $ref vers common.yaml, la référence mal orthographiée et la création de commande sans réponse 4xx
    And l'audit des contrats de payments-team
    And un contrat corrigé que le contrôle « OpenAPI valide » refuse
    When Inès ouvre la pull request de la correction de « git:openapi.yaml »
    Then la prévisualisation montre le contrôle « openapi-valid » en échec et ne peut pas être livrée
    And la pull request est refusée : le contrôle « openapi-valid » est en échec
    And la forge n'a rien reçu

  @checks
  Scenario: S12_Les jetons d'exemple que le contrat montre déjà ne bloquent pas sa correction
    Given Order API 1.3 dans « openapi.yaml » du dépôt payments/order-api de payments-team, avec la référence mal orthographiée, la création de commande sans réponse 4xx et un schéma Login dont la propriété « password » montre en exemple un jeton JWT et une clé AWS de documentation
    And l'audit des contrats de payments-team
    When Inès demande la correction de « git:openapi.yaml »
    Then les 2 constats sont corrigés
    And la prévisualisation montre les 7 contrôles de livraison passés, dans l'ordre du catalogue

  @rules
  Scenario: S13_Seul un constat corrigé montre ce que sa correction écrit
    Given Order API 1.3 importée dans Microcks, dont la référence « #/components/schemas/Parcel » ne ressemble à aucun schéma déclaré, avec un exemple absent et un nommage incohérent
    And l'audit des contrats de payments-team
    When Inès demande la correction de « microcks:Order API-1.3.yaml »
    Then chaque constat montre cette correction :
      | règle                    | correction |
      | audit.references v1      |            |
      | audit.error-responses v1 | 400        |
      | audit.examples v1        |            |
      | audit.naming v1          |            |

  @error-case
  Scenario: S14_Microcks qui ne livre plus le contrat refuse la correction comme indisponible, pas comme introuvable
    Given Order API 1.3 importée dans Microcks, avec la référence mal orthographiée
    And l'audit des contrats de payments-team
    And Microcks qui liste encore Order API 1.3 mais ne livre plus son contrat depuis l'audit
    When Inès demande la correction de « microcks:Order API-1.3.yaml »
    Then la correction est refusée : Microcks est indisponible

  @A2.2 @error-case
  Scenario: Un Lecteur n'ouvre pas la pull request d'une correction, et une autre équipe ne la voit pas
    Given Order API 1.3 dans « openapi.yaml » du dépôt payments/order-api de payments-team, avec son extension x-microcks-operation, ses quatre $ref vers common.yaml, la référence mal orthographiée et la création de commande sans réponse 4xx
    And l'audit des contrats de payments-team
    And Inès a prévisualisé la correction de « git:openapi.yaml »
    When Karim, Lecteur de payments-team, ouvre la pull request que Inès a prévisualisée
    Then il est refusé car il lui manque « API : Modifier » dans payments-team
    And la forge n'a rien reçu
    And aucun changement de contrat n'est tracé
    When Léa, Contributrice de checkout-team, demande la correction de « git:openapi.yaml » de payments-team
    Then il est refusé car il n'est pas membre de payments-team
