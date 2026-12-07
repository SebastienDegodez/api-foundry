@traffic-workflows
Feature: Construire un workflow depuis des appels corrélés

  Claire, QA de l'équipe paiements, obtient un workflow Arazzo 1.1 depuis une séquence d'appels réellement observée
  (E3.1), afin de décrire les parcours que les utilisateurs suivent réellement. Les appels du trafic de son équipe sont
  regroupés en sessions par l'en-tête de corrélation qu'elle choisit, par le trace_id quand l'en-tête manque (§14 H9) ;
  la séquence que suivent le plus de sessions devient un workflow dont chaque étape s'appuie sur une opération et un
  exemple nommé du contrat (E3.2, E3.4), les autres séquences sont listées. Le trafic brut n'est jamais écrit dans un
  fichier proposé (§11 Données). La réception OTLP, la lecture du contrat par swagger-parser, l'écriture YAML et le
  schéma JSON d'Arazzo sont prouvés par les tests de foundry-infrastructure et de foundry-app.

  Background:
    Given le contrat Order API 1.3 des parcours de Claire, avec ses opérations, ses exemples nommés et ses links :
      | opération                       | operationId | succès | exemples            | links                                                                     |
      | POST /orders                    | createOrder | 201    | commande-creee      | payOrder orderId=$response.body#/id ; getOrder orderId=$response.body#/id |
      | POST /orders/{orderId}/payments | payOrder    | 201    | paiement-accepte    | getPayment paymentId=$response.body#/id                                   |
      | GET /orders/{orderId}           | getOrder    | 200    | commande-relue      |                                                                           |
      | GET /payments/{paymentId}       | getPayment  | 200    | paiement-lu         |                                                                           |
    And dans ce contrat, « commande-creee » crée ORD-104233, « paiement-accepte » paie ORD-104233 et crée PAY-5531, « commande-relue » relit ORD-104233, « paiement-lu » relit PAY-5531

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Claire obtient le workflow de la séquence que suivent 18 sessions corrélées par x-correlation-id
    Given 18 sessions observées, chacune corrélée par son en-tête « x-correlation-id », qui appellent dans l'ordre :
      | POST /orders                    |
      | POST /orders/{orderId}/payments |
      | GET /orders/{orderId}           |
      | GET /payments/{paymentId}       |
    When Claire construit les workflows depuis le trafic corrélé par « x-correlation-id », trace_id en secours
    Then un workflow de 4 étapes est proposé depuis le trafic, dans le fichier « arazzo/traffic-createorder.arazzo.yaml »
    And ses étapes appellent dans l'ordre « POST /orders », « POST /orders/{orderId}/payments », « GET /orders/{orderId} », « GET /payments/{paymentId} »
    And il est corrélé par « x-correlation-id » sur 18 sessions, sans être marqué à revoir
    And la structure du workflow est validée par Foundry

  @AC-02 @edge-case
  Scenario: S2_Un workflow que seul le trace_id corrèle est marqué à revoir
    Given 2 sessions observées, chacune corrélée seulement par son trace_id, qui appellent dans l'ordre :
      | POST /orders          |
      | GET /orders/{orderId} |
    When Claire construit les workflows depuis le trafic corrélé par « x-correlation-id », trace_id en secours
    Then un workflow de 2 étapes est proposé depuis le trafic, dans le fichier « arazzo/traffic-createorder.arazzo.yaml »
    And il est corrélé par « trace_id » sur 2 sessions, marqué à revoir

  @AC-03 @edge-case
  Scenario: S3_Sur des séquences divergentes, la séquence majoritaire est proposée, la variante listée, sans échange brut dans le fichier
    Given 14 sessions observées, chacune corrélée par son en-tête « x-correlation-id », qui appellent dans l'ordre :
      | POST /orders                    |
      | POST /orders/{orderId}/payments |
      | GET /orders/{orderId}           |
      | GET /payments/{paymentId}       |
    And 4 sessions observées, chacune corrélée par son en-tête « x-correlation-id », qui appellent dans l'ordre :
      | POST /orders          |
      | GET /orders/{orderId} |
    When Claire construit les workflows depuis le trafic corrélé par « x-correlation-id », trace_id en secours
    Then un workflow de 4 étapes est proposé depuis le trafic, dans le fichier « arazzo/traffic-createorder.arazzo.yaml »
    And il est corrélé par « x-correlation-id » sur 14 sessions, sans être marqué à revoir
    And la variante « POST /orders → GET /orders/{orderId} » est listée sur 4 sessions
    When Claire télécharge le workflow « traffic-createorder » qu'elle a prévisualisé depuis le trafic
    Then le fichier téléchargé est « traffic-createorder.arazzo.yaml », le document prévisualisé
    And aucun échange brut n'apparaît dans le document : ni identifiant de corrélation, ni trace_id, ni valeur de chemin, d'en-tête ou de corps observée

  @AC-01 @edge-case
  Scenario: S4_Une séquence de 20 appels, le maximum, devient un workflow de 20 étapes
    Given 18 sessions observées, chacune corrélée par son en-tête « x-correlation-id », qui font 20 appels, en alternance « POST /orders » puis « GET /orders/{orderId} »
    When Claire construit les workflows depuis le trafic corrélé par « x-correlation-id », trace_id en secours
    Then un workflow de 20 étapes est proposé depuis le trafic, dans le fichier « arazzo/traffic-createorder.arazzo.yaml »

  @AC-01 @error-case
  Scenario: S5_Une séquence de 21 appels ne donne aucun workflow : son 21e appel est signalé
    Given 18 sessions observées, chacune corrélée par son en-tête « x-correlation-id », qui font 21 appels, en alternance « POST /orders » puis « GET /orders/{orderId} »
    When Claire construit les workflows depuis le trafic corrélé par « x-correlation-id », trace_id en secours
    Then aucun workflow n'est proposé depuis le trafic : son appel n° 21, « POST /orders », est signalé « TooManySteps » pour « 21 »
