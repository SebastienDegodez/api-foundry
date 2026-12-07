@scenario-workflows @workflow-links
Feature: Enchaîner les étapes par un lien déduit de l'en-tête Location ou déclaré dans le dictionnaire

  Claire, QA de l'équipe paiements, enchaîne les étapes d'un parcours même quand le contrat ne déclare pas ses liens
  (E3.4) : un lien absent du contrat est déduit de l'en-tête Location que le trafic de son équipe montre, ou déclaré par
  son équipe dans .foundry/dictionaries/links.yaml. Un lien déduit du trafic lui est proposé comme ajout de links au
  contrat, en patch minimal, prévisualisé avant que le contrat ne change (E3.7). La lecture du trafic OTLP, du fichier
  links.yaml et l'écriture du patch dans le texte du contrat sont prouvées par les tests de foundry-infrastructure et
  de foundry-app.

  Background:
    Given le contrat Order API 1.3 de l'équipe de Claire, avec ses opérations, ses exemples nommés et ses links :
      | opération                       | operationId | succès | exemples            | links |
      | POST /orders                    | createOrder | 201    | commande-creee      |       |
      | POST /orders/{orderId}/payments | payOrder    | 201    | paiement-accepte    |       |
      | GET /orders/{orderId}           | getOrder    | 200    | commande-en-attente |       |
      | GET /payments/{paymentId}       | getPayment  | 200    | paiement-lu         |       |
    And la création « commande-creee » renvoie l'id ORD-104233 au statut CREATED
    And le paiement « paiement-accepte » paie la commande ORD-104233 et renvoie le paymentId PAY-7781
    And la relecture « commande-en-attente » relit la commande ORD-104233 au statut CREATED
    And la relecture « paiement-lu » relit PAY-7781
    And le statut d'une commande relue est l'un de CREATED, PAID, CANCELLED
    And .foundry/mappings.yaml de l'équipe de Claire relie les motifs de pas :
      | motif                                       | opération                       |
      | Claire crée une commande                    | POST /orders                    |
      | Claire paie la commande                     | POST /orders/{orderId}/payments |
      | Claire relit la commande au statut {status} | GET /orders/{orderId}           |
      | Claire relit le paiement                    | GET /payments/{paymentId}       |

  @AC-01 @walking-skeleton @happy-path
  Scenario: S12_Claire enchaîne la relecture de la commande créée par le lien déduit de l'en-tête Location
    Given l'en-tête « Location: /orders/ORD-104233 » observé sur 18 créations « POST /orders » qui renvoient l'id ORD-104233
    And le fichier « features/order-flow.feature » avec le scénario « Relire la commande créée » et ses pas :
      | Claire crée une commande                   |
      | Claire relit la commande au statut CREATED |
    When Claire construit les workflows
    Then un document Arazzo 1.1 de 2 étapes est proposé pour « Relire la commande créée », dans le fichier « arazzo/relire-la-commande-creee.arazzo.yaml »
    And le lien de « POST /orders » vers la relecture « GET /orders/{orderId} » est déduit de l'en-tête Location observé sur 18 créations
    And dans « Relire la commande créée », l'étape « getOrder » consomme « orderId » que « createOrder » produit depuis « $response.body#/id », par le lien « location »

  @AC-02 @happy-path
  Scenario: S13_Claire enchaîne la relecture du paiement par le lien que son équipe déclare dans son dictionnaire
    Given .foundry/dictionaries/links.yaml de l'équipe de Claire déclare les liens :
      | opération                       | cible                           | paramètre | expression                  |
      | POST /orders                    | POST /orders/{orderId}/payments | orderId   | $response.body#/id          |
      | POST /orders/{orderId}/payments | GET /payments/{paymentId}       | paymentId | $response.body#/paymentId   |
    And le fichier « features/order-flow.feature » avec le scénario « Relire le paiement » et ses pas :
      | Claire crée une commande  |
      | Claire paie la commande   |
      | Claire relit le paiement  |
    When Claire construit les workflows
    Then un document Arazzo 1.1 de 3 étapes est proposé pour « Relire le paiement », dans le fichier « arazzo/relire-le-paiement.arazzo.yaml »
    And dans « Relire le paiement », l'étape « getPayment » consomme « paymentId » que « payOrder » produit depuis « $response.body#/paymentId », par le lien « dictionary »

  @AC-03 @happy-path
  Scenario: S14_L'ajout du lien déduit du trafic est proposé au contrat en patch minimal, appliqué seulement après prévisualisation
    Given l'en-tête « Location: /orders/ORD-104233 » observé sur 18 créations « POST /orders » qui renvoient l'id ORD-104233
    And le fichier « features/order-flow.feature » avec le scénario « Relire la commande créée » et ses pas :
      | Claire crée une commande                   |
      | Claire relit la commande au statut CREATED |
    And le contrat Order API 1.3 reçoit l'entrée links en 6 lignes
    When Claire télécharge le contrat avec ses links sans l'avoir prévisualisé
    Then le téléchargement du contrat est refusé : ce n'est plus le patch prévisualisé
    When Claire valide le workflow de « Relire la commande créée »
    Then l'ajout de 1 entrée links au contrat Order API 1.3 est proposé : sous la réponse 201 de « POST /orders », le lien « getOrder » donne à « orderId » la valeur « $response.body#/id », déduit de 18 en-têtes Location
    And le patch proposé est minimal : 6 lignes ajoutées, aucune retirée
    When Claire télécharge le contrat avec ses links qu'elle a prévisualisé
    Then le contrat téléchargé est « order-api-1.3.yaml », le patch prévisualisé

  @bounds
  Scenario: S15_Au-delà de 1000 créations observées, seules les plus récentes déduisent un lien
    Given l'en-tête « Location: /payments/PAY-7781 » observé sur 1 création « POST /orders » qui renvoie l'id PAY-7781
    And l'en-tête « Location: /orders/ORD-104233 » observé sur 1000 créations « POST /orders » qui renvoient l'id ORD-104233
    And le fichier « features/order-flow.feature » avec le scénario « Relire la commande créée » et ses pas :
      | Claire crée une commande                   |
      | Claire relit la commande au statut CREATED |
    When Claire construit les workflows
    Then le lien de « POST /orders » vers la relecture « GET /orders/{orderId} » est déduit de l'en-tête Location observé sur 1000 créations

  @AC-02 @error-case
  Scenario: S16_Un lien déclaré qui nomme un autre paramètre que celui de l'opération visée n'enchaîne pas l'étape
    Given .foundry/dictionaries/links.yaml de l'équipe de Claire déclare les liens :
      | opération    | cible                     | paramètre | expression         |
      | POST /orders | GET /payments/{paymentId} | orderId   | $response.body#/id |
    And le fichier « features/order-flow.feature » avec le scénario « Relire un paiement après une commande » et ses pas :
      | Claire crée une commande |
      | Claire relit le paiement |
    When Claire construit les workflows
    Then aucun workflow n'est proposé pour « Relire un paiement après une commande »
    And l'étape « Claire relit le paiement » est signalée « UnchainedParameter » pour « paymentId »
