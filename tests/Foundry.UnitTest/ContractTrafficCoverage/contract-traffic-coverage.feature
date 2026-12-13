@contract-traffic-coverage
Feature: Mesurer la couverture du contrat par le trafic

  Inès, propriétaire du contrat Order API, voit les opérations documentées que personne n'a appelées et les opérations
  ou paramètres que les appelants utilisent sans que le contrat les documente, afin de voir ce que son contrat ne
  documente pas et ce que le trafic n'a pas encore exercé (E2.18). Une opération que personne n'a appelée est affichée
  « non observée », jamais signalée absente (E2.10). Le trafic d'un flux rattaché à l'API compte pour elle seule ; celui
  d'un flux non rattaché, ou d'un span sans service.name, ne compte pour aucune API tant qu'une personne ne l'a pas
  rattaché, car il peut emprunter les chemins de plusieurs contrats (E2.4) ; un fichier HAR importé compte pour les
  opérations dont il emprunte le chemin (E2.17). La réception OTLP, la lecture du
  contrat par swagger-parser et la page sont prouvées par les tests de foundry-app.

  Background:
    Given Order API 1.3, commune, importée dans Microcks avec « GET /orders » qui déclare le paramètre « status », « GET /orders/{orderId} » et « DELETE /orders/{orderId} »

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Le paramètre size, appelé 52 fois et absent du contrat, est listé non documenté
    When le Collector de payments-team exporte 52 appels « GET /orders » avec la requête « status=PAID&size=20 » du service « order-api »
    Then la couverture de Order API 1.3 liste le paramètre « size » de « GET /orders », non documenté, dans 52 appels sur 52
    And la couverture de Order API 1.3 ne liste aucun autre paramètre

  @AC-02 @happy-path
  Scenario: S2_L'opération /orders/{orderId}/history, appelée 8 fois et absente du contrat, est listée avec l'action « proposer l'ajout »
    When le Collector de payments-team exporte 8 appels « GET /orders/C-1042/history » du service « order-api »
    Then la couverture de Order API 1.3 liste l'opération « GET /orders/{orderId}/history », non documentée, appelée 8 fois, avec l'action « proposer l'ajout » et le paramètre de chemin « orderId »

  @AC-03 @happy-path
  Scenario: S3_La suppression d'une commande, non appelée depuis 7 jours, est affichée « non observée », sans alerte
    Given le Collector de payments-team qui a exporté il y a 8 jours 3 appels « DELETE /orders/C-1 » du service « order-api »
    When le Collector de payments-team exporte 2 appels « GET /orders/C-1 » du service « order-api »
    Then la couverture de Order API 1.3 affiche « DELETE /orders/{orderId} » non observée depuis 7 jours, sans alerte
    And la couverture de Order API 1.3 affiche « GET /orders » non observée depuis 7 jours, sans alerte
    And la couverture de Order API 1.3 n'affiche pas « GET /orders/{orderId} » non observée

  @AC-03 @rules
  Scenario: S4_Sans aucun trafic, Order API n'a observé aucun appel et rien n'est signalé
    Then la couverture de Order API 1.3 n'a observé aucun appel, sur une fenêtre vide, sans alerte
    And la couverture de Order API 1.3 ne liste aucune opération ni aucun paramètre non documentés

  @AC-03 @rules
  Scenario: S11_Après un redémarrage ou le premier jour d'une équipe, la fenêtre est ce qui a été observé, jamais 7 jours
    Given le Collector de payments-team qui a exporté il y a 2 jours 1 appel « GET /orders/C-1 » du service « order-api »
    Then la couverture de Order API 1.3 affiche « DELETE /orders/{orderId} » non observée depuis 2 jours, sans alerte

  @AC-02 @rules
  Scenario: S5_Un flux non rattaché ne compte pour aucun contrat tant qu'une personne ne l'a pas rattaché
    When le Collector de payments-team exporte 2 appels « GET /orders » avec la requête « status=PAID&page=2 » du service « basket-svc »
    And le Collector de payments-team exporte 3 appels « GET /baskets/B-1 » du service « basket-svc »
    Then la couverture de Order API 1.3 n'a observé aucun appel, sans alerte
    And la couverture de Order API 1.3 ne liste aucune opération ni aucun paramètre non documentés

  @AC-02 @rules
  Scenario: S5b_Un appel exporté sans service.name ne compte pour aucun contrat non plus
    When le Collector de payments-team exporte 2 appels « GET /orders » avec la requête « status=PAID&page=2 » sans service.name
    And le Collector de payments-team exporte 3 appels « GET /baskets/B-1 » sans service.name
    Then la couverture de Order API 1.3 n'a observé aucun appel, sans alerte
    And la couverture de Order API 1.3 ne liste aucune opération ni aucun paramètre non documentés

  @AC-01 @hostile-input
  Scenario: S6_Un nom de paramètre qui se lit comme une valeur ou porte un secret n'est jamais listé, il est compté
    When le Collector de payments-team exporte 1 appel « GET /orders » avec la requête « access_token=abc&sk_live_51HxZq=1&ines%40example.com=1&size=1 » du service « order-api »
    Then la couverture de Order API 1.3 liste le paramètre « size » de « GET /orders », non documenté, dans 1 appel sur 1
    And la couverture de Order API 1.3 ne liste aucun autre paramètre
    And la couverture de Order API 1.3 compte 3 noms de paramètre jamais listés

  @AC-02 @hostile-input
  Scenario: S7_Au-delà de 100 opérations non documentées, les appels des suivantes sont comptés
    When le Collector de payments-team exporte 1 appel à chacun des 120 chemins « GET /reports/<mot> » du service « order-api »
    Then la couverture de Order API 1.3 liste 100 opérations non documentées et compte 20 appels non listés

  @AC-01 @hostile-input
  Scenario: S15_Au-delà de 100 contrats, les suivants sont comptés sans être mesurés
    Given 104 autres API communes importées dans Microcks, chacune avec « GET /items »
    Then la couverture de payments-team mesure 100 contrats et compte 5 contrats non mesurés

  @AC-01 @hostile-input
  Scenario: S8_Au-delà de 64 noms dans une requête, les suivants sont comptés sans être lus
    When le Collector de payments-team exporte 1 appel « GET /orders » dont la requête porte 80 noms différents du service « order-api »
    Then la couverture de Order API 1.3 liste 64 paramètres non documentés et compte 16 noms non lus

  @AC-01 @rules
  Scenario: S10_Une API présente dans le dépôt et dans Microcks est mesurée une fois, sa copie du dépôt d'abord, et le trafic d'une autre API ne compte jamais pour elle
    Given la copie « openapi.yaml » de Order API 1.3 dans le dépôt payments/order-api de payments-team, où « GET /orders » déclare aussi le paramètre « size »
    And Payment API 2.1, commune, importée dans Microcks avec « GET /payments »
    When le Collector de payments-team exporte 2 appels « GET /orders » avec la requête « size=1&page=2 » du service « payment-api »
    Then la couverture de payments-team mesure Order API 1.3 une seule fois, depuis le dépôt
    And la couverture de Order API 1.3 n'a observé aucun appel, sans alerte
    And la couverture de Order API 1.3 ne liste aucune opération ni aucun paramètre non documentés

  @AC-01 @hostile-input
  Scenario: S12_Le nom d'une clé d'API que le contrat déclare dans la requête n'est jamais listé non documenté
    Given Order API 1.3 qui déclare la clé d'API « partner_key » dans la requête
    When le Collector de payments-team exporte 1 appel « GET /orders » avec la requête « partner_key=abc&size=1 » du service « order-api »
    Then la couverture de Order API 1.3 liste le paramètre « size » de « GET /orders », non documenté, dans 1 appel sur 1
    And la couverture de Order API 1.3 ne liste aucun autre paramètre
    And la couverture de Order API 1.3 compte 1 noms de paramètre jamais listés

  @AC-02 @rules
  Scenario: S13_OPTIONS et HEAD d'une opération GET documentée sont comptés, jamais listés non documentés
    When le Collector de payments-team exporte 2 appels « OPTIONS /orders » du service « order-api »
    And le Collector de payments-team exporte 3 appels « HEAD /orders/C-1 » du service « order-api »
    Then la couverture de Order API 1.3 ne liste aucune opération non documentée
    And la couverture de Order API 1.3 compte 5 appels implicites jamais listés

  @hostile-input
  Scenario: S14_Un contrat dont la mesure échoue est listé non mesuré, sans rien d'autre
    Given la lecture des clés d'API de Order API 1.3 qui échoue
    When le Collector de payments-team exporte 2 appels « GET /orders » du service « order-api »
    Then la couverture de Order API 1.3 dit qu'elle n'a pas pu être mesurée, sans rien lister d'autre

  @isolation
  Scenario: S9_L'API d'une autre équipe n'est jamais mesurée, et le trafic d'un espace n'est jamais lu par un autre
    Given Shop API 1.0, avec « GET /baskets/{basketId} », importée dans Microcks depuis le dépôt shop/shop-api, lié par l'administrateur à shop-team
    When le Collector de payments-team exporte 3 appels « GET /baskets/B-1 » du service « shop-api »
    And le Collector de payments-team exporte 8 appels « GET /orders/C-1042/history » du service « order-api »
    Then la couverture de payments-team ne mesure pas Shop API 1.0
    And la couverture de shop-team affiche les 3 opérations de Order API 1.3 non observées et ne liste aucune opération non documentée

  @AC-02 @hostile-input
  Scenario: S15_Une opération dont la méthode n'est pas d'OpenAPI n'est jamais listée, ses appels sont comptés
    When le Collector de payments-team exporte 3 appels « PURGE /reports » du service « order-api »
    Then la couverture de Order API 1.3 liste 0 opérations non documentées et compte 3 appels d'opérations jamais listées

  @AC-02 @hostile-input
  Scenario Outline: S16_Une opération dont un segment de chemin dépasse 128 caractères n'est jamais listée, ses appels sont comptés
    When le Collector de payments-team exporte 3 appels « GET /reports/<mot> » dont le mot fait <lettres> lettres, du service « order-api »
    Then la couverture de Order API 1.3 liste <listées> opérations non documentées et compte <retenus> appels d'opérations jamais listées

    Examples:
      | lettres | listées | retenus |
      | 128     | 1       | 0       |
      | 129     | 0       | 3       |

  @AC-01 @rules
  Scenario: S17_Un nom de requête entre crochets, comme filter[status], est listé sous le nom du paramètre qui le porte
    When le Collector de payments-team exporte 7 appels « GET /orders » avec la requête « filter[status]=PAID&filter[total][gte]=10 » du service « order-api »
    Then la couverture de Order API 1.3 liste le paramètre « filter » de « GET /orders », non documenté, dans 7 appels sur 7
    And la couverture de Order API 1.3 ne liste aucun autre paramètre

  @AC-03 @hostile-input
  Scenario: S18_Au-delà de 100 opérations non observées, les suivantes sont comptées sans être listées
    Given Order API 1.3 qui déclare aussi 117 opérations « GET /reports/<mot> »
    When le Collector de payments-team exporte 1 appel « GET /orders » du service « order-api »
    Then la couverture de Order API 1.3 affiche 100 opérations non observées et compte 19 opérations non observées non listées

  @AC-01 @hostile-input
  Scenario: S19_Au-delà de 100 paramètres non documentés, les usages des suivants sont comptés sans être listés
    When le Collector de payments-team exporte 2 appels « GET /orders » dont chaque requête porte 60 noms différents du service « order-api »
    Then la couverture de Order API 1.3 liste 100 paramètres non documentés et compte 20 usages de paramètre non listés

  @AC-02 @hostile-input
  Scenario Outline: S20_Une opération dont un segment de chemin se lit comme une valeur n'est jamais listée, ses appels sont comptés
    When le Collector de payments-team exporte 3 appels « <appel> » du service « order-api »
    Then la couverture de Order API 1.3 liste 0 opérations non documentées et compte 3 appels d'opérations jamais listées

    Examples:
      | appel                            |
      | GET /users/bob@example.com       |
      | GET /keys/sk_live_abcdefghijkl   |

  @AC-02 @rules
  Scenario: S21_Un appel d'un fichier HAR importé qui ne correspond à aucune opération n'est jamais listé non documenté
    When payments-team importe un fichier HAR de 2 appels « GET /orders » et 3 appels « GET /baskets/B-1 »
    Then la couverture de Order API 1.3 compte 2 appels, ceux dont le chemin correspond à une opération
    And la couverture de Order API 1.3 ne liste aucune opération non documentée
