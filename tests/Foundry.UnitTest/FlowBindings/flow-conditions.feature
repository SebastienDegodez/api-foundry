@flow-conditions
Feature: Rattacher un flux par son hôte ou sa version

  Karim, de checkout, rattache à leur contrat des services qui envoient leur trafic sous le même service.name : le label
  foundry-service-host de l'APIMetadata dit l'hôte de l'API, le label foundry-service-version la version (service.version)
  du service qui la sert, à côté du label foundry-service-name (E2.4). Tout ce qu'un contrat déclare doit correspondre à
  l'appel ; un appel auquel correspondent les labels de deux contrats n'est jamais deviné, il attend qu'une personne le
  rattache. Sans ces deux labels, rien ne change. La lecture de service.version dans un export OTLP est prouvée par les
  tests des lecteurs OTLP.

  Background:
    Given API Paiement 1.0, avec « GET /payments/{id} », importée dans Microcks sans dépôt
    And API Paiement 2.0, avec « GET /payments/{id} », importée dans Microcks sans dépôt
    And API Commande 1.3, avec « GET /orders/{id} », importée dans Microcks sans dépôt

  @AC-01 @happy-path
  Scenario: S1_Les appels d'un hôte déclaré vont au contrat qui le déclare, les autres du même service attendent
    Given le label « foundry-service-host » posé avec « orders.recette.example » sur API Commande 1.3
    When « gateway » reçoit 2 lectures « GET /orders/C-1 » sur l'hôte « orders.recette.example »
    And « gateway » reçoit 3 lectures « GET /invoices/F-1 » sur l'hôte « billing.recette.example »
    Then le flux « gateway » est rattaché à API Commande 1.3 par un label Microcks, avec 2 échanges
    And les candidats du trafic de payments-team ne concernent que API Commande 1.3, avec 1 candidat
    And le trafic non rattaché de payments-team liste « gateway » sur l'hôte « billing.recette.example », avec 3 échanges

  @AC-01 @rules
  Scenario: S2_Un même service.name se répartit entre les contrats de ses hôtes
    Given le label « foundry-service-host » posé avec « orders.recette.example » sur API Commande 1.3
    And le label « foundry-service-host » posé avec « pay.recette.example » sur API Paiement 2.0
    When « gateway » reçoit 2 lectures « GET /orders/C-1 » sur l'hôte « orders.recette.example »
    And « gateway » reçoit 3 lectures « GET /payments/P-1 » sur l'hôte « pay.recette.example »
    Then le flux « gateway » est rattaché à API Commande 1.3 par un label Microcks, avec 2 échanges
    And le flux « gateway » est rattaché à API Paiement 2.0 par un label Microcks, avec 3 échanges
    And le trafic non rattaché de payments-team est vide

  @AC-01 @edge-case
  Scenario Outline: S3_Un hôte se compare sans la casse ni le port, « <déclaré> » et « <observé> »
    Given le label « foundry-service-host » posé avec « <déclaré> » sur API Commande 1.3
    When « gateway » reçoit 2 lectures « GET /orders/C-1 » sur l'hôte « <observé> »
    Then le flux « gateway » est rattaché à API Commande 1.3 par un label Microcks, avec 2 échanges

    Examples:
      | déclaré                     | observé                     |
      | Orders.Recette.Example      | orders.recette.example      |
      | orders.recette.example:8443 | orders.recette.example      |
      | orders.recette.example      | orders.recette.example:8443 |
      | orders.recette.example      | orders.recette.example.     |

  @AC-01 @edge-case
  Scenario: S4_Un appel exporté sans service.name est rattaché par son hôte et porte son nom
    Given le label « foundry-service-host » posé avec « orders.recette.example » sur API Commande 1.3
    When un service sans nom reçoit 2 lectures « GET /orders/C-1 » sur l'hôte « orders.recette.example »
    And un service sans nom reçoit 1 lectures « GET /orders/C-1 » sur l'hôte « autre.recette.example »
    Then le flux « orders.recette.example » est rattaché à API Commande 1.3 par un label Microcks, avec 2 échanges
    And le trafic non rattaché de payments-team compte 1 échanges sans service.name

  @AC-02 @happy-path
  Scenario: S5_Deux versions sous le même service.name reçoivent chacune leurs appels
    Given le label « foundry-service-version » posé avec « 1.0.0 » sur API Paiement 1.0
    And le label « foundry-service-version » posé avec « 2.0.0 » sur API Paiement 2.0
    When « api-paiement » en version « 1.0.0 » reçoit 3 lectures « GET /payments/P-1 »
    And « api-paiement » en version « 2.0.0 » reçoit 2 lectures « GET /payments/P-1 »
    Then le flux « api-paiement » est rattaché à API Paiement 1.0 par un label Microcks, avec 3 échanges
    And le flux « api-paiement » est rattaché à API Paiement 2.0 par un label Microcks, avec 2 échanges
    And API Paiement 2.0 annonce les correspondances « microcks-label:api-paiement » et « microcks-version:2.0.0 »

  @AC-02 @AC-04 @rules
  Scenario Outline: S6_La version déclarée reçoit ses appels, ceux de la version « <observée> » que rien ne déclare attendent
    Given le label « foundry-service-version » posé avec « 2.0.0 » sur API Paiement 2.0
    When « api-paiement » en version « 2.0.0 » reçoit 2 lectures « GET /payments/P-1 » sur l'hôte « pay.recette.example »
    And « api-paiement » en version « <observée> » reçoit 3 lectures « GET /payments/P-1 » sur l'hôte « pay.recette.example »
    Then le flux « api-paiement » est rattaché à API Paiement 2.0 par un label Microcks, avec 2 échanges
    And les candidats du trafic de payments-team ne concernent que API Paiement 2.0, avec 1 candidat
    And le trafic non rattaché de payments-team liste « api-paiement » sur l'hôte « pay.recette.example », avec 3 échanges

    Examples:
      | observée |
      | 2.0.1    |
      | 1.0.0    |

  @AC-02 @edge-case
  Scenario: S7_La même version d'un autre service n'est pas rattachée
    Given le label « foundry-service-version » posé avec « 2.0.0 » sur API Paiement 2.0
    When « loyalty-svc » en version « 2.0.0 » reçoit 2 lectures « GET /payments/P-1 » sur l'hôte « loyalty.recette.example »
    Then aucun flux n'est rattaché
    And le trafic non rattaché de payments-team liste « loyalty-svc » sur l'hôte « loyalty.recette.example », avec 2 échanges

  @AC-03 @rules
  Scenario: S8_Un appel qui ne porte que l'hôte ou que la version déclarés n'est pas rattaché
    Given le label « foundry-service-host » posé avec « orders.recette.example » sur API Commande 1.3
    And le label « foundry-service-version » posé avec « 1.3.0 » sur API Commande 1.3
    When « gateway » reçoit 1 lectures « GET /orders/C-1 » sur l'hôte « orders.recette.example »
    And « gateway » en version « 1.3.1 » reçoit 1 lectures « GET /orders/C-1 » sur l'hôte « orders.recette.example »
    And « gateway » en version « 1.3.0 » reçoit 1 lectures « GET /orders/C-1 » sur l'hôte « autre.recette.example »
    Then aucun flux n'est rattaché
    And le trafic non rattaché de payments-team liste « gateway » sur l'hôte « orders.recette.example », avec 2 échanges, et sur l'hôte « autre.recette.example », avec 1 échange
    When « gateway » en version « 1.3.0 » reçoit 2 lectures « GET /orders/C-1 » sur l'hôte « orders.recette.example »
    Then le flux « gateway » est rattaché à API Commande 1.3 par un label Microcks, avec 2 échanges

  @AC-03 @rules
  Scenario: S9_Le nom de l'API ne contourne pas ce que ses labels déclarent
    Given le label « foundry-service-host » posé avec « orders.recette.example » sur API Commande 1.3
    When « api-commande » reçoit 2 lectures « GET /orders/C-1 » sur l'hôte « orders.dev.example »
    Then aucun flux n'est rattaché

  @AC-04 @rules
  Scenario: S10_Deux contrats qui déclarent le même hôte laissent le flux à rattacher, une ligne de l'équipe le rattache
    Given le label « foundry-service-host » posé avec « pay.recette.example » sur API Paiement 1.0
    And le label « foundry-service-host » posé avec « PAY.recette.example:443 » sur API Paiement 2.0
    When « gateway » reçoit 2 lectures « GET /payments/P-1 » sur l'hôte « pay.recette.example »
    Then aucun flux n'est rattaché
    And le trafic de payments-team ne donne aucun candidat
    And le trafic non rattaché de payments-team liste « gateway » sur l'hôte « pay.recette.example », avec 2 échanges
    Given le fichier .foundry/mappings.yaml de payments-team qui rattache « gateway » à API Paiement 2.0
    Then le flux « gateway » est rattaché à API Paiement 2.0 par une correspondance de l'équipe, avec 2 échanges

  @AC-04 @rules
  Scenario: S11_Le label d'un seul nom et celui d'un nom et d'un hôte qui correspondent au même appel ne sont pas départagés
    Given le label « foundry-service-name » posé avec « gateway » sur API Paiement 2.0
    And le label « foundry-service-name » posé avec « gateway » sur API Commande 1.3
    And le label « foundry-service-host » posé avec « orders.recette.example » sur API Commande 1.3
    When « gateway » reçoit 2 lectures « GET /orders/C-1 » sur l'hôte « orders.recette.example »
    Then aucun flux n'est rattaché
    When « gateway » reçoit 3 lectures « GET /payments/P-1 » sur l'hôte « pay.recette.example »
    Then le flux « gateway » est rattaché à API Paiement 2.0 par un label Microcks, avec 3 échanges

  @AC-05 @rules
  Scenario: S12_Un service.name déclaré seul rattache tous ses hôtes et toutes ses versions, comme avant
    Given le label « foundry-service-name » posé avec « orders-svc » sur API Commande 1.3
    When « orders-svc » en version « 1.0.0 » reçoit 2 lectures « GET /orders/C-1 » sur l'hôte « orders.recette.example »
    And « Orders_Svc » en version « 2.0.0 » reçoit 3 lectures « GET /orders/C-1 » sur l'hôte « orders.dev.example »
    Then le flux « orders-svc » est rattaché à API Commande 1.3 par un label Microcks, avec 5 échanges
    And API Commande 1.3 annonce les correspondances « service-name:api-commande » et « microcks-label:orders-svc »

  @AC-01 @edge-case
  Scenario: S13_Un label renommé ne déclare plus rien, le flux attend
    Given le label « foundry-service-hostname » posé avec « orders.recette.example » sur API Commande 1.3
    When « gateway » reçoit 2 lectures « GET /orders/C-1 » sur l'hôte « orders.recette.example »
    Then aucun flux n'est rattaché
    When « api-commande » reçoit 1 lectures « GET /orders/C-1 » sur l'hôte « orders.dev.example »
    Then le flux « api-commande » est rattaché à API Commande 1.3 par son service.name, avec 1 échanges

  @isolation
  Scenario: S14_L'hôte que déclare l'API d'une autre équipe ne rattache rien
    Given Shop API 1.0, avec « GET /baskets/{id} », importée dans Microcks depuis le dépôt shop/shop-api que l'administrateur lie à shop-team
    And le label « foundry-service-host » posé avec « shop.recette.example » sur Shop API 1.0
    When « gateway » reçoit 2 lectures « GET /baskets/B-1 » sur l'hôte « shop.recette.example »
    Then aucun flux n'est rattaché

  @rules
  Scenario: S15_Un appel d'un fichier HAR, qui ne porte pas de version, reste candidat par son chemin
    Given le label « foundry-service-host » posé avec « orders.recette.example » sur API Commande 1.3
    And le label « foundry-service-version » posé avec « 1.3.0 » sur API Commande 1.3
    When Karim importe un fichier HAR d'une lecture « GET /orders/C-1 »
    Then les candidats du trafic de payments-team ne concernent que API Commande 1.3, avec 1 candidat
    And le trafic non rattaché de payments-team est vide

  @AC-02 @AC-04 @rules
  Scenario: S16_Un appel sans service.version attend quand une autre version de l'API déclare la sienne, une ligne de l'équipe le rattache
    Given le label « foundry-service-version » posé avec « 2.0.0 » sur API Paiement 2.0
    When « api-paiement » reçoit 3 lectures « GET /payments/P-1 » sur l'hôte « pay.recette.example »
    Then aucun flux n'est rattaché
    And le trafic non rattaché de payments-team liste « api-paiement » sur l'hôte « pay.recette.example », avec 3 échanges
    Given le fichier .foundry/mappings.yaml de payments-team qui rattache « api-paiement » à API Paiement 1.0
    Then le flux « api-paiement » est rattaché à API Paiement 1.0 par une correspondance de l'équipe, avec 3 échanges

  @AC-01 @edge-case
  Scenario: S17_Une adresse complète n'est pas un hôte, le label est ignoré et l'API garde les appels de son nom
    Given le label « foundry-service-host » posé avec « https://orders.recette.example » sur API Commande 1.3
    When « api-commande » reçoit 2 lectures « GET /orders/C-1 » sur l'hôte « orders.recette.example »
    Then le flux « api-commande » est rattaché à API Commande 1.3 par son service.name, avec 2 échanges
