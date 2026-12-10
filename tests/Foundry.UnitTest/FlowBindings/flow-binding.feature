@flow-binding
Feature: Rattacher chaque flux à son contrat

  Inès, propriétaire du contrat Order API, voit chaque flux observé rattaché au bon contrat, et la seule source primaire
  désignée comme modifiable, afin de comparer chaque flux au bon contrat sans que la source secondaire soit jamais
  modifiée (E2.4). Un flux, le trafic d'un service, se rattache par son service.name, sinon par le label
  foundry-service-name de l'APIMetadata de l'API dans Microcks, sinon par une ligne de la section traffic de
  .foundry/mappings.yaml (§14) ; jamais à l'API d'une autre équipe (§11 Isolation). La lecture du service.name dans un
  export OTLP, la lecture des labels contre un Microcks en conteneur et la lecture de mappings.yaml sont prouvées par les
  tests de foundry-infrastructure et de foundry-app.

  Background:
    Given API Pastry 2.0, avec « GET /pastry/{name} », et Order API 1.3, avec « GET /orders/{id} », importées dans Microcks sans dépôt, donc communes

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Le flux api-pastry est rattaché directement à API Pastry 2.0
    When le Collector de payments-team exporte 3 lectures « GET /pastry/Eclair » du service « api-pastry »
    Then le flux « api-pastry » est rattaché à API Pastry 2.0 par son service.name, avec 3 échanges
    And le trafic non rattaché de payments-team est vide

  @AC-01 @happy-path
  Scenario: S2_Les appels d'un flux rattaché ne sont candidats que de son contrat
    Given Pastry Archive 1.0, avec « GET /pastry/{name} », importée dans Microcks sans dépôt
    When le Collector de payments-team exporte 2 lectures « GET /pastry/Eclair » du service « api-pastry »
    Then les candidats du trafic de payments-team ne concernent que API Pastry 2.0, avec 1 candidat

  @AC-02 @happy-path
  Scenario: S3_Le label APIMetadata rattache orders-svc à Order API 1.3
    Given le label « foundry-service-name=orders-svc » posé sur Order API 1.3 par son APIMetadata dans Microcks
    When le Collector de payments-team exporte 2 lectures « GET /orders/C-1042 » du service « orders-svc »
    Then le flux « orders-svc » est rattaché à Order API 1.3 par un label Microcks, avec 2 échanges
    And Order API 1.3 annonce les correspondances « service-name:order-api » et « microcks-label:orders-svc »

  @AC-02 @happy-path
  Scenario: S4_Sans label, la ligne de mappings.yaml rattache orders-svc à Order API 1.3
    Given le fichier .foundry/mappings.yaml de payments-team qui rattache « orders-svc » à Order API 1.3
    When le Collector de payments-team exporte 2 lectures « GET /orders/C-1042 » du service « orders-svc »
    Then le flux « orders-svc » est rattaché à Order API 1.3 par une correspondance de l'équipe, avec 2 échanges

  @AC-02 @rules
  Scenario: S5_Le label Microcks passe avant la ligne de mappings.yaml
    Given le label « foundry-service-name=orders-svc » posé sur Order API 1.3 par son APIMetadata dans Microcks
    And le fichier .foundry/mappings.yaml de payments-team qui rattache « orders-svc » à API Pastry 2.0
    When le Collector de payments-team exporte 2 lectures « GET /orders/C-1042 » du service « orders-svc »
    Then le flux « orders-svc » est rattaché à Order API 1.3 par un label Microcks, avec 2 échanges

  @AC-02 @edge-case
  Scenario: S6_Deux versions du même nom ne rattachent rien par le nom, la ligne de mappings.yaml choisit la version
    Given API Pastry 1.0, avec « GET /pastry/{name} », importée dans Microcks sans dépôt
    And le fichier .foundry/mappings.yaml de payments-team qui rattache « api-pastry » à API Pastry 1.0
    When le Collector de payments-team exporte 2 lectures « GET /pastry/Eclair » du service « api-pastry »
    Then le flux « api-pastry » est rattaché à API Pastry 1.0 par une correspondance de l'équipe, avec 2 échanges

  @AC-03 @happy-path
  Scenario: S7_Microcks désigné primaire, seule la copie de Microcks est corrigée
    Given Order API 1.3, avec la référence mal orthographiée, importée dans Microcks et dans « openapi.yaml » du dépôt payments/order-api de payments-team
    And la configuration de payments-team qui désigne Microcks source primaire
    And l'audit des contrats de payments-team qu'Inès lance
    When Inès demande la correction de la copie « git:openapi.yaml »
    Then la correction est refusée : « git:openapi.yaml » est une source secondaire, sa source primaire est « microcks:Order API-1.3.yaml »
    And la correction de « microcks:Order API-1.3.yaml » corrige la référence mal orthographiée
    And l'audit montre « git:openapi.yaml » secondaire et « microcks:Order API-1.3.yaml » primaire

  @AC-03 @happy-path
  Scenario: S8_La source secondaire est comparée à la primaire et jamais modifiée
    Given Order API 1.3, avec la référence mal orthographiée, importée dans Microcks et dans « openapi.yaml » du dépôt payments/order-api de payments-team
    And la copie « openapi.yaml » du dépôt qui ne déclare plus « GET /orders/{orderId} »
    And la configuration de payments-team qui désigne Microcks source primaire
    When Inès liste les sources des contrats de payments-team
    Then Order API 1.3 a pour source primaire « microcks:Order API-1.3.yaml » et pour source secondaire « git:openapi.yaml », qui en diffère sur 1 opération

  @AC-03 @rules
  Scenario: S8b_Deux copies du dépôt de la même version sont chacune secondaires quand Microcks est primaire
    Given Order API 1.3, avec la référence mal orthographiée, importée dans Microcks et dans « openapi.yaml » du dépôt payments/order-api de payments-team
    And une seconde copie « openapi-copy.yaml » de la même version dans le dépôt
    And la configuration de payments-team qui désigne Microcks source primaire
    And l'audit des contrats de payments-team qu'Inès lance
    When Inès demande la correction de la copie « git:openapi-copy.yaml »
    Then la correction est refusée : « git:openapi-copy.yaml » est une source secondaire, sa source primaire est « microcks:Order API-1.3.yaml »
    When Inès liste les sources des contrats de payments-team
    Then Order API 1.3 a pour source primaire « microcks:Order API-1.3.yaml » et pour sources secondaires « git:openapi.yaml » et « git:openapi-copy.yaml »

  @AC-03 @rules
  Scenario: S9_Sans désignation, le dépôt reste la source primaire
    Given Order API 1.3, avec la référence mal orthographiée, importée dans Microcks et dans « openapi.yaml » du dépôt payments/order-api de payments-team
    And l'audit des contrats de payments-team qu'Inès lance
    When Inès demande la correction de la copie « microcks:Order API-1.3.yaml »
    Then la correction est refusée : « microcks:Order API-1.3.yaml » est une source secondaire, sa source primaire est « git:openapi.yaml »
    When Inès liste les sources des contrats de payments-team
    Then Order API 1.3 a pour source primaire « git:openapi.yaml » et pour source secondaire « microcks:Order API-1.3.yaml », identique

  @AC-04 @happy-path
  Scenario: S10_Un flux sans correspondance est listé dans le trafic non rattaché avec son hôte
    When le Collector de payments-team exporte 2 lectures « GET /points/L-7 » du service « loyalty-svc » sur l'hôte « loyalty.preprod.local »
    Then le trafic non rattaché de payments-team liste « loyalty-svc » sur l'hôte « loyalty.preprod.local », avec 2 échanges
    And aucun flux n'est rattaché

  @AC-04 @rules
  Scenario: S10b_Un flux non rattaché n'est candidat d'aucun contrat, même quand il en emprunte les chemins
    When le Collector de payments-team exporte 2 lectures « GET /pastry/Eclair » du service « bakery-svc » sur l'hôte « bakery.preprod.local »
    Then le trafic de payments-team ne donne aucun candidat
    And le trafic non rattaché de payments-team liste « bakery-svc » sur l'hôte « bakery.preprod.local », avec 2 échanges

  @AC-04 @rules
  Scenario: S10c_Un appel exporté sans service.name n'est candidat d'aucun contrat, le trafic non rattaché le compte
    When le Collector de payments-team exporte 2 lectures « GET /pastry/Eclair » sans service.name
    Then le trafic de payments-team ne donne aucun candidat
    And le trafic non rattaché de payments-team compte 2 échanges sans service.name

  @isolation
  Scenario: S11_Un flux n'est jamais rattaché à l'API d'une autre équipe
    Given Shop API 1.0, avec « GET /baskets/{id} », importée dans Microcks depuis le dépôt shop/shop-api que l'administrateur lie à shop-team
    And le fichier .foundry/mappings.yaml de payments-team qui rattache « shop-svc » à Shop API 1.0
    When le Collector de payments-team exporte 1 lecture « GET /baskets/B-1 » du service « shop-api »
    And le Collector de payments-team exporte 1 lecture « GET /baskets/B-2 » du service « shop-svc »
    Then le trafic non rattaché de payments-team liste « shop-api » et « shop-svc »
    And le trafic non rattaché de payments-team dit que la ligne de « shop-svc » nomme Shop API 1.0, une API inconnue
    And Shop API 1.0 n'est pas parmi les contrats que payments-team voit rattachés

  @isolation
  Scenario: S11b_Quand Microcks ne répond pas, aucune ligne de mappings.yaml n'est dite nommer une API inconnue
    Given le fichier .foundry/mappings.yaml de payments-team qui rattache « shop-svc » à Shop API 1.0
    And Microcks qui ne répond plus aux lectures des flux
    When le Collector de payments-team exporte 1 lecture « GET /baskets/B-2 » du service « shop-svc » sur l'hôte « shop.preprod.local »
    Then le trafic non rattaché de payments-team liste « shop-svc » sur l'hôte « shop.preprod.local », avec 1 échanges
    And le trafic non rattaché de payments-team ne dit d'aucune ligne qu'elle nomme une API inconnue

  @bounds
  Scenario: S12_Au-delà de 100 flux non rattachés, les suivants sont seulement comptés
    When le Collector de payments-team exporte 1 lecture « GET /points/L-7 » de chacun des services « svc-1 » à « svc-102 »
    Then le trafic non rattaché de payments-team liste 100 flux, de « svc-1 » à « svc-100 », et en compte 2 de plus

  @AC-03 @edge-case
  Scenario: S13_Deux versions d'une API dans Microcks sont chacune listées avec sa source
    Given API Pastry 1.0, avec « GET /pastry/{name} », importée dans Microcks sans dépôt
    When Inès liste les sources des contrats de payments-team
    Then API Pastry 1.0 a pour seule source « microcks:API Pastry-1.0.yaml »
    And API Pastry 2.0 a pour seule source « microcks:API Pastry-2.0.yaml »

  @AC-03 @edge-case
  Scenario: S14_La copie du dépôt d'une autre version que celle de Microcks reste corrigeable
    Given Order API 1.3, avec la référence mal orthographiée, importée dans Microcks et dans « openapi.yaml » du dépôt payments/order-api de payments-team
    And la copie « openapi.yaml » du dépôt passée à Order API 2.0
    And la configuration de payments-team qui désigne Microcks source primaire
    And l'audit des contrats de payments-team qu'Inès lance
    Then la correction de « git:openapi.yaml » corrige la référence mal orthographiée
    And l'audit montre « git:openapi.yaml » sans copie dans Microcks et « microcks:Order API-1.3.yaml » primaire
    When Inès liste les sources des contrats de payments-team
    Then Order API 2.0 a pour seule source « git:openapi.yaml »
    And Order API 1.3 a pour seule source « microcks:Order API-1.3.yaml »

  @AC-01 @rules
  Scenario: S15_Les services qui s'écrivent autrement sous la même clé forment un seul flux
    When le Collector de payments-team exporte 2 lectures « GET /pastry/Eclair » du service « API_Pastry »
    And le Collector de payments-team exporte 1 lecture « GET /pastry/Eclair » du service « api-pastry »
    Then le flux « API_Pastry » est rattaché à API Pastry 2.0 par son service.name, avec 3 échanges

  @bounds
  Scenario: S16_Au-delà de 100 flux rattachés à une API, les suivants sont seulement comptés
    Given le fichier .foundry/mappings.yaml de payments-team qui rattache chacun des services « svc-1 » à « svc-102 » à Order API 1.3
    When le Collector de payments-team exporte 1 lecture « GET /orders/C-1 » de chacun des services « svc-1 » à « svc-102 »
    Then Order API 1.3 liste 100 flux rattachés, de « svc-1 » à « svc-100 », et en compte 2 de plus

  @AC-03 @edge-case
  Scenario: S17_Une copie que Foundry ne sait pas comparer est listée non comparée, jamais identique
    Given Order API 1.3, avec la référence mal orthographiée, importée dans Microcks et dans « openapi.yaml » du dépôt payments/order-api de payments-team
    And la copie « openapi.yaml » du dépôt dont Foundry ne sait pas lire la forme
    And la configuration de payments-team qui désigne Microcks source primaire
    When Inès liste les sources des contrats de payments-team
    Then Order API 1.3 a pour source primaire « microcks:Order API-1.3.yaml » et pour source secondaire « git:openapi.yaml », non comparée

  @AC-03 @hostile
  Scenario: S18_Un contrat que Foundry ne sait pas lire n'est pas listé et ne cache pas les autres
    Given Broken API 1.0 importée dans Microcks, que Foundry ne sait pas lire
    When Inès liste les sources des contrats de payments-team
    Then API Pastry 2.0 a pour seule source « microcks:API Pastry-2.0.yaml »
    And Order API 1.3 a pour seule source « microcks:Order API-1.3.yaml »
    And aucune source de Broken API 1.0 n'est listée
