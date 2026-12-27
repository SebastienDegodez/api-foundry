@resource-lifecycle
Feature: Couvrir le cycle de vie d'une ressource

  Claire, QA de l'équipe paiements, obtient un exemple par état d'une ressource, un workflow par chemin de transitions
  et la couverture des transitions (E3.5, state.transitions du §8), afin de couvrir chaque état d'une ressource et de
  savoir quelles transitions restent à décrire. Les transitions sont déduites des exemples de requête et de réponse du
  contrat, le long de ses links, et l'équipe peut en déclarer dans son dictionnaire (§14). La lecture du contrat par
  swagger-parser, celle de .foundry/dictionaries/transitions.yaml et l'écriture YAML sont prouvées par les tests de
  foundry-infrastructure et de foundry-app.

  Background:
    Given le contrat Order API 2.0 de l'équipe de Claire, avec ses opérations, leurs exemples nommés et leurs links :
      | opération                       | operationId | succès | exemples          | links                               |
      | POST /orders                    | createOrder | 201    | commande-creee    | payOrder orderId=$response.body#/id  |
      | POST /orders/{orderId}/payments | payOrder    | 200    | commande-payee    | shipOrder orderId=$response.body#/id |
      | POST /orders/{orderId}/shipment | shipOrder   | 200    | commande-expediee |                                     |
      | GET /orders/{orderId}           | getOrder    | 200    | commande-lue      |                                     |
    And les exemples suivent la commande ORD-104233, chacun à son statut :
      | exemple           | statut  |
      | commande-creee    | PENDING |
      | commande-payee    | PAID    |
      | commande-expediee | SHIPPED |
      | commande-lue      | PENDING |
    And le statut d'une commande est l'un de PENDING, PAID, SHIPPED

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Claire obtient un exemple par état de la commande, chacun citant state.transitions v1
    When Claire génère les exemples d'Order API 2.0 avec la technique « transitions d'états »
    Then 3 exemples sont produits pour « GET /orders/{orderId} », un par état :
      | statut  |
      | PENDING |
      | PAID    |
      | SHIPPED |
    And chaque exemple produit cite « state.transitions v1 »

  @AC-02 @happy-path
  Scenario: S2_Claire obtient le workflow du chemin « créer, payer, expédier »
    When Claire construit les workflows d'Order API 2.0
    Then un workflow décrit le chemin « créer, payer, expédier » :
      | étape       | opération                       | statut  |
      | createOrder | POST /orders                    | PENDING |
      | payOrder    | POST /orders/{orderId}/payments | PAID    |
      | shipOrder   | POST /orders/{orderId}/shipment | SHIPPED |
    And ce workflow est construit depuis les transitions d'états

  @AC-03 @happy-path
  Scenario: S3_Claire voit 2 transitions couvertes sur 3 et la transition PENDING → CANCELLED à décrire
    Given le dictionnaire de l'équipe de Claire déclare les transitions de « status » :
      | de      | vers      |
      | PENDING | PAID      |
      | PAID    | SHIPPED   |
      | PENDING | CANCELLED |
    When Claire consulte la couverture des transitions d'Order API 2.0
    Then la couverture des transitions affiche 2 sur 3
    And la transition « PENDING → CANCELLED » de « status » est nommée non couverte

  @AC-03 @edge-case
  Scenario: S4_Une transition déclarée que les exemples décrivent n'est pas à décrire
    Given le dictionnaire de l'équipe de Claire déclare les transitions de « status » :
      | de      | vers |
      | PENDING | PAID |
    When Claire consulte la couverture des transitions d'Order API 2.0
    Then la couverture des transitions affiche 2 sur 2
    And aucune transition n'est nommée non couverte

  @AC-02 @edge-case
  Scenario: S5_Une transition qu'aucun exemple ne décrit ne donne aucune étape de workflow
    Given le dictionnaire de l'équipe de Claire déclare les transitions de « status » :
      | de      | vers      |
      | PENDING | CANCELLED |
    When Claire construit les workflows d'Order API 2.0
    Then le seul workflow du cycle de vie décrit le chemin « créer, payer, expédier »

  @AC-02 @edge-case
  Scenario: S6_Une équipe qui désactive state.transitions n'obtient aucun workflow de cycle de vie
    Given l'équipe de Claire a désactivé l'algorithme « state.transitions »
    When Claire construit les workflows d'Order API 2.0
    Then aucun workflow du cycle de vie n'est construit

  @AC-02 @edge-case
  Scenario: S7_Une équipe qui désactive state.transitions ne voit aucune transition à couvrir
    Given l'équipe de Claire a désactivé l'algorithme « state.transitions »
    And le dictionnaire de l'équipe de Claire déclare les transitions de « status » :
      | de      | vers      |
      | PENDING | CANCELLED |
    When Claire consulte la couverture des transitions d'Order API 2.0
    Then la couverture des transitions affiche 0 sur 0

  @AC-01 @edge-case
  Scenario Outline: S8_Chaque état garde un identifiant à lui quand le contrat impose la forme de l'identifiant
    Given l'identifiant de commande que le chemin demande suit <la forme>
    And le contrat donne à « GET /orders/{orderId} » l'exemple de réponse « {"id":"ORD-104233","status":"PENDING","label":"Deux éclairs"} »
    When Claire génère les exemples d'Order API 2.0 avec la technique « transitions d'états »
    Then les 3 exemples de « GET /orders/{orderId} » demandent 3 commandes différentes, chacune de cette forme
    And chaque exemple de « GET /orders/{orderId} » répond la commande qu'il demande et garde « "label":"Deux éclairs" » du contrat

    Examples:
      | la forme                    |
      | le motif « ^ORD-[0-9]{6}$ » |
      | le format « uuid »          |
