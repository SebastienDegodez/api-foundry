@client-migration
Feature: Lister les appels .NET que touche une nouvelle version

  Karim, développeur du service checkout, veut savoir avant de migrer ce que les changements cassants d'acme-orders 3.0.0
  touchent dans son code (FR-505). La commande lit le verrou kiota-lock.json de son client, fait générer par Kiota les mêmes
  opérations à la version visée, hors du dépôt, et compile son code contre les deux clients : une ligne qui ne compile plus
  est un appel touché, avec les changements que le portail a classés cassants (FR-301) et qui la touchent. Foundry ne classe
  rien elle-même et n'écrit rien dans le dépôt sans --apply.

  Background:
    Given le dépôt checkout tient un client d'acme-orders 2.4.1 pour orders.get et orders.create, écrit par la version de Kiota épinglée
    And le portail a comparé acme-orders 2.4.1 à la version 3.0.0, fusionnée
    And les changements classés par le portail sont
      | opération     | clé                      | partie  | place            | genre      | valeur  | signe   | classement |
      | orders.get    | GET /orders/{orderId}    | 200     | body/status      | enum-value | PENDING | removed | breaking   |
      | orders.create | POST /orders             | request | body/customerId  | required   |         | added   | breaking   |
      | orders.get    | GET /orders/{orderId}    | 200     | body/note        | property   |         | added   | compatible |
      | orders.cancel | DELETE /orders/{orderId} | 200     | body/refunded    | property   |         | removed | breaking   |
    And le compilateur refuse contre la version 3.0.0
      | ligne               | code         | message                                                              |
      | src/OrderView.cs:42 | PENDING      | 'Order_status' does not contain a definition for 'PENDING'           |
      | src/Api.cs:131      | OrderRequest | Required member 'OrderRequest.CustomerId' must be set in the object initializer |
      | src/Api.cs:118      | OrderRequest | Required member 'OrderRequest.CustomerId' must be set in the object initializer |

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim obtient chaque appel touché avec le changement cassant qui le touche
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then les appels touchés sont
      | ligne               | changement                                      |
      | src/Api.cs:118      | orders.create request body/customerId required  |
      | src/Api.cs:131      | orders.create request body/customerId required  |
      | src/OrderView.cs:42 | orders.get 200 body/status enum-value PENDING   |
    And 3 appels touchés sont annoncés

  @AC-02 @happy-path
  Scenario: S2_L'analyse ne modifie rien dans le dépôt de Karim
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then 3 appels touchés sont annoncés
    And chaque fichier du dépôt est identique à l'octet près, et aucun n'est ajouté

  @AC-03 @edge-case
  Scenario: S3_Ni un changement compatible ni celui d'une opération que Karim n'utilise pas n'apparaissent
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then ni « note » ni « orders.cancel » n'apparaissent, à aucun titre
    And le compilateur ne cherche que les changements cassants d'orders.get et d'orders.create
    And 3 appels touchés sont annoncés

  @AC-01 @edge-case
  Scenario: S4_Une ligne touchée par deux changements compte une fois
    Given le compilateur refuse aussi, contre la version 3.0.0
      | ligne          | code    | message                                                    |
      | src/Api.cs:118 | PENDING | 'Order_status' does not contain a definition for 'PENDING' |
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then l'appel « src/Api.cs:118 » est touché par 2 changements
    And 3 appels touchés sont annoncés

  @AC-01 @edge-case
  Scenario: S5_Une ligne qui ne compilait déjà pas n'est pas un appel touché
    Given le compilateur refuse déjà, contre le client actuel
      | ligne          | code       | message                                      |
      | src/Api.cs:12  | Undeclared | The name 'Undeclared' does not exist         |
    And le compilateur refuse aussi, contre la version 3.0.0
      | ligne          | code       | message                                      |
      | src/Api.cs:12  | Undeclared | The name 'Undeclared' does not exist         |
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then 3 appels touchés sont annoncés
    And 1 ligne qui ne compilait déjà pas est annoncée à part

  @AC-01 @edge-case
  Scenario: S6_Une ligne cassée qu'aucun changement cassant n'explique est dite à part, jamais tue
    Given le compilateur refuse aussi, contre la version 3.0.0
      | ligne         | code  | message                                       |
      | src/Api.cs:70 | total | Cannot implicitly convert type 'int' to 'string' |
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then 3 appels touchés sont annoncés
    And la ligne « src/Api.cs:70 » est dite à part, sans changement cassant qui l'explique

  @Q1 @edge-case
  Scenario: S7_Un changement cassant qui ne casse aucune ligne est à vérifier à la main, sans être compté
    Given le portail classe aussi cassant pour orders.create, dans la requête, « query/channel » de genre « parameter », retiré
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then « query/channel » est à vérifier à la main
    And 3 appels touchés sont annoncés

  @Q2 @error-path
  Scenario: S8_Une version seulement proposée n'est pas une cible
    Given le portail a comparé acme-orders 2.4.1 à la version 3.1.0, seulement proposée
    When Karim analyse la migration d'« acme-orders » vers « 3.1.0 »
    Then l'analyse est refusée : « MigrationOnlyProposed »
    And rien n'est compilé

  @Q2 @error-path
  Scenario Outline: S9_Sans comparaison du portail entre les deux versions, rien n'est analysé
    When Karim analyse la migration d'« acme-orders » vers « <version> »
    Then l'analyse est refusée : « <raison> »
    And rien n'est compilé

    Examples:
      | version | raison                 |
      | 4.0.0   | MigrationNotCompared   |
      | 2.4.1   | ClientAlreadyAtVersion |

  @Q2 @error-path
  Scenario: S10_Une comparaison que le portail n'a pas pu classer ne dit pas que rien ne change
    Given le portail n'a pas pu classer les changements d'acme-orders 2.4.1 à 3.0.0
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then l'analyse est refusée : « MigrationUnclassified »
    And rien n'est compilé

  @Q4 @error-path
  Scenario: S11_Un client écrit par une autre version de Kiota est refusé
    Given le client du dépôt checkout a été écrit par Kiota 1.39.0
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then l'analyse est refusée : « ClientLockOfOtherGenerator »
    And rien n'est compilé

  @Q4 @error-path
  Scenario: S12_Kiota installé dans une autre version que la version épinglée est refusé
    Given Kiota 1.39.0 est installé sur le poste de Karim
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then l'analyse est refusée : « ClientGeneratorMissing »
    And rien n'est compilé

  @refusal-AC-01 @error-path
  Scenario: S13_Un dépôt sans code .NET généré reçoit un refus qui explique quoi faire
    Given Karim travaille dans le dépôt ledger-tools, sans client d'acme-orders ni verrou de Kiota
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then l'analyse est refusée : aucun code .NET n'est généré pour « acme-orders »
    And ni Kiota ni le compilateur ne sont sollicités
    And chaque fichier du dépôt est identique à l'octet près, et aucun n'est ajouté

  @error-path
  Scenario: S14_Un projet que le compilateur n'a pas lu jusqu'au bout est nommé, la liste gardée
    Given le compilateur n'a pas lu jusqu'au bout « tests/Checkout.Tests.csproj »
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then 3 appels touchés sont annoncés
    And « tests/Checkout.Tests.csproj » est annoncé comme non lu

  @error-path
  Scenario: S15_Un projet non lu qui ne laisse rien à lister est un échec, jamais « 0 appel touché »
    Given le compilateur ne refuse rien contre la version 3.0.0
    And le compilateur n'a pas lu jusqu'au bout « checkout.csproj »
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then l'analyse est refusée : « ConsumerNotRead »

  @error-path
  Scenario: S16_Un projet non compilé pour l'une de ses versions de .NET est nommé avec elle
    Given le compilateur n'a pas lu « app/app.csproj » pour « netstandard2.0 »
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then 3 appels touchés sont annoncés
    And « app/app.csproj » est annoncé comme non lu pour « netstandard2.0 »

  @refusal-AC-02 @edge-case
  Scenario: S17_Un dépôt qui n'a généré qu'une autre API reçoit le même refus
    Given Karim travaille dans un dépôt checkout dont le verrou de Kiota ne fixe qu'acme-payments 2.3.0
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then l'analyse est refusée : aucun code .NET n'est généré pour « acme-orders »
    And ni Kiota ni le compilateur ne sont sollicités
    And chaque fichier du dépôt est identique à l'octet près, et aucun n'est ajouté

  @refusal-Q3 @edge-case
  Scenario Outline: S18a_Un client d'acme-orders dans un autre langage, dans son propre dossier, reçoit le même refus, qui le nomme
    Given le dépôt checkout ne tient que le client <langage> d'acme-orders
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then l'analyse est refusée : aucun code .NET n'est généré pour « acme-orders », le client trouvé dans « <dossier> » est en <langage>
    And ni Kiota ni le compilateur ne sont sollicités
    And chaque fichier du dépôt est identique à l'octet près, et aucun n'est ajouté

    Examples:
      | langage | dossier                            |
      | Python  | src/generated/acme_orders          |
      | Java    | src/main/java/generated/acmeorders |

  @refusal-Q3 @edge-case
  Scenario Outline: S18b_Un verrou d'un autre langage qui n'est pas celui d'acme-orders ne change rien au refus, qui ne le nomme pas
    Given le dépôt checkout tient seulement <verrou>
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then l'analyse est refusée : aucun code .NET n'est généré pour « acme-orders »
    And ni Kiota ni le compilateur ne sont sollicités

    Examples:
      | verrou                                                   |
      | le client Python d'« Acme Orders », qui a le même paquet |
      | le client Java d'« Acme Orders », qui a le même paquet   |
      | un verrou Python qu'une fusion a laissé en conflit       |
      | un verrou Java qu'une fusion a laissé en conflit         |

  @refusal-Q3 @edge-case
  Scenario: S18c_Un verrou Python illisible ne cache pas le client Java, que le refus nomme
    Given le dépôt checkout ne tient que le client Java d'acme-orders
    And le dépôt checkout tient aussi un verrou Python qu'une fusion a laissé en conflit
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then l'analyse est refusée : aucun code .NET n'est généré pour « acme-orders », le client trouvé dans « src/main/java/generated/acmeorders » est en Java

  @refusal-Q3 @edge-case
  Scenario: S18d_Quand le dépôt tient un client Python et un client Java, le refus nomme le client Java, premier des langages
    Given le dépôt checkout ne tient que les clients Java et Python d'acme-orders
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then l'analyse est refusée : aucun code .NET n'est généré pour « acme-orders », le client trouvé dans « src/main/java/generated/acmeorders » est en Java

  @refusal-Q3 @edge-case
  Scenario: S18_Un client d'acme-orders généré dans un autre langage reçoit le même refus, qui le nomme
    Given le client d'acme-orders du dépôt checkout est généré en Python
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then l'analyse est refusée : aucun code .NET n'est généré pour « acme-orders », le client trouvé est en Python
    And ni Kiota ni le compilateur ne sont sollicités
    And chaque fichier du dépôt est identique à l'octet près, et aucun n'est ajouté

  # Les correctifs (part de FR-505) : tirés du guide de migration publié, montrés en diff, jamais écrits sans demande.

  @fix-AC-01 @happy-path
  Scenario: S19_Chaque appel touché reçoit le diff de ses propres lignes, selon le guide publié
    Given un guide est publié pour chaque changement cassant d'orders.create, dont « body/coupon », retiré
    And les guides s'appliquent à ces appels
      | ligne          | changement      | après            | devient                  |
      | src/Api.cs:118 | body/customerId | Amount = amount  | , CustomerId = customerId |
      | src/Api.cs:131 | body/customerId | Amount = amount  | , CustomerId = customerId |
    And le guide de « body/coupon » retire « Coupon = coupon, » de la ligne « src/Api.cs:140 »
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then le correctif de « src/Api.cs:118 » remplace « new OrderRequest { Amount = amount } » par « new OrderRequest { Amount = amount, CustomerId = customerId } »
    And le correctif de « src/Api.cs:131 » remplace « new OrderRequest { Amount = amount } » par « new OrderRequest { Amount = amount, CustomerId = customerId } »
    And le correctif de « src/Api.cs:140 » remplace « Coupon = coupon, Amount » par « Amount »
    And 3 correctifs sont proposés
    And chaque fichier du dépôt est identique à l'octet près, et aucun n'est ajouté

  @fix-AC-03 @edge-case
  Scenario: S20_Un appel dont le changement n'a pas de guide publié est signalé sans correctif
    Given un guide est publié pour chaque changement cassant d'orders.create
    And le portail classe aussi cassant pour orders.create, dans la requête, « body/coupon » de genre « property », retiré
    And le compilateur refuse aussi, contre la version 3.0.0
      | ligne          | code   | message                                                 |
      | src/Api.cs:140 | Coupon | 'OrderRequest' does not contain a definition for 'Coupon' |
    And les guides s'appliquent à ces appels
      | ligne          | changement      | après            | devient                  |
      | src/Api.cs:118 | body/customerId | Amount = amount  | , CustomerId = customerId |
      | src/Api.cs:131 | body/customerId | Amount = amount  | , CustomerId = customerId |
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then « src/Api.cs:140 » est sans correctif : aucun guide de migration publié
    And 2 correctifs sont proposés

  @fix-Q2 @edge-case
  Scenario: S21_Un guide publié dont la transformation ne s'applique pas à l'appel ne propose rien
    Given un guide est publié pour chaque changement cassant d'orders.create
    And les guides s'appliquent à ces appels
      | ligne          | changement      | après            | devient                  |
      | src/Api.cs:118 | body/customerId | Amount = amount  | , CustomerId = customerId |
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then « src/Api.cs:131 » est sans correctif : transformation du guide inapplicable
    And 1 correctif est proposé

  @fix-Q2 @edge-case
  Scenario: S22_Un guide qui montre deux fois le même appel n'a rien à appliquer
    Given le guide publié de « body/status » montre le même appel avant et après
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then « src/OrderView.cs:42 » est sans correctif : transformation du guide inapplicable

  @fix-AC-01 @error-path
  Scenario: S23_Un correctif qui ne compile pas contre la nouvelle version n'est pas proposé
    Given un guide est publié pour chaque changement cassant d'orders.create
    And les guides s'appliquent à ces appels
      | ligne          | changement      | après            | devient                  |
      | src/Api.cs:118 | body/customerId | Amount = amount  | , CustomerId = customerId |
      | src/Api.cs:131 | body/customerId | Amount = amount  | , CustomerId = customerId |
    And avec ces correctifs, le compilateur refuse « src/Api.cs:131 »
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then « src/Api.cs:131 » est sans correctif : transformation du guide inapplicable
    And 1 correctif est proposé
    And 3 appels touchés sont annoncés

  @fix-AC-01 @edge-case
  Scenario: S24_Un appel touché par deux changements n'est corrigé que si chacun l'est
    Given un guide est publié pour chaque changement cassant d'orders.create
    And le compilateur refuse aussi, contre la version 3.0.0
      | ligne          | code    | message                                                    |
      | src/Api.cs:118 | PENDING | 'Order_status' does not contain a definition for 'PENDING' |
    And les guides s'appliquent à ces appels
      | ligne          | changement      | après            | devient                  |
      | src/Api.cs:118 | body/customerId | Amount = amount  | , CustomerId = customerId |
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then « src/Api.cs:118 » est sans correctif : aucun guide de migration publié
    And 0 correctif est proposé

  @fix-AC-02 @edge-case
  Scenario: S25_Un appel d'un fichier que Foundry ne modifie pas est signalé sans correctif
    Given un guide est publié pour chaque changement cassant d'orders.create
    And les guides s'appliquent à ces appels
      | ligne          | changement      | après            | devient                  |
      | src/Api.cs:118 | body/customerId | Amount = amount  | , CustomerId = customerId |
    And « src/Api.cs » est un fichier que Foundry ne modifie pas
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then « src/Api.cs:118 » est sans correctif : fichier que Foundry ne modifie pas
    And 0 correctif est proposé

  @fix-Q2 @edge-case
  Scenario: S26_Un appel où rien ne porte le nom du champ à ajouter le dit
    Given un guide est publié pour chaque changement cassant d'orders.create
    And les guides s'appliquent à ces appels
      | ligne          | changement      | après            | devient                  |
      | src/Api.cs:118 | body/customerId | Amount = amount  | , CustomerId = customerId |
    And rien, à la ligne « src/Api.cs:131 », ne porte le nom de « body/customerId »
    When Karim analyse la migration d'« acme-orders » vers « 3.0.0 »
    Then « src/Api.cs:131 » est sans correctif : transformation du guide inapplicable (rien à cet endroit ne porte le nom du champ à ajouter)
    And 1 correctif est proposé
