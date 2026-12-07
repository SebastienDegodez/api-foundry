@scenario-workflows
Feature: Construire un workflow Arazzo depuis un scénario Gherkin

  Claire, QA de l'équipe paiements, obtient depuis un scénario Gherkin un workflow Arazzo 1.1 validé dont les
  identifiants s'enchaînent par les links du contrat (E3.1 à E3.4), afin de décrire un parcours métier de bout en bout
  que Microcks peut servir étape par étape. Chaque pas du scénario prend l'opération du motif de pas de
  .foundry/mappings.yaml qu'il suit et un exemple nommé du contrat ; une étape qu'aucune opération ne couvre est
  signalée et aucun workflow incomplet n'est proposé. Le document passe par la prévisualisation et ses contrôles
  (E1.10) avant d'être téléchargé. La lecture du contrat par swagger-parser, l'écriture YAML et la validation par le
  schéma JSON d'Arazzo sont prouvées par les tests de foundry-infrastructure et de foundry-app.

  Background:
    Given le contrat Order API 1.3 de l'équipe de Claire, avec ses opérations, ses exemples nommés et ses links :
      | opération                       | operationId | succès | exemples                                       | links                                                                     |
      | POST /orders                    | createOrder | 201    | commande-creee                                 | payOrder orderId=$response.body#/id ; getOrder orderId=$response.body#/id |
      | POST /orders/{orderId}/payments | payOrder    | 201    | paiement-accepte                               | getPayment paymentId=$response.body#/id                                   |
      | GET /orders/{orderId}           | getOrder    | 200    | commande-en-attente, autre-commande, commande-payee |                                                                      |
      | GET /payments/{paymentId}       | getPayment  | 200    | paiement-lu                                    |                                                                           |
    And la création « commande-creee » renvoie l'id ORD-104233 au statut CREATED
    And le paiement « paiement-accepte » paie la commande ORD-104233 et renvoie l'id PAY-5531
    And la relecture « commande-en-attente » relit ORD-104233 au statut CREATED, « autre-commande » relit ORD-999999 au statut PAID, « commande-payee » relit ORD-104233 au statut PAID
    And la relecture « paiement-lu » relit PAY-5531
    And le statut d'une commande relue est l'un de CREATED, PAID, CANCELLED
    And .foundry/mappings.yaml de l'équipe de Claire relie les motifs de pas :
      | motif                                       | opération                       |
      | Claire crée une commande                    | POST /orders                    |
      | Claire paie la commande                     | POST /orders/{orderId}/payments |
      | Claire relit la commande au statut {status} | GET /orders/{orderId}           |
      | Claire relit le paiement                    | GET /payments/{paymentId}       |
      | Claire annule la commande                   | DELETE /orders/{orderId}        |

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Claire obtient un workflow de 4 étapes validé par Foundry depuis « Payer une commande »
    Given le fichier « features/order-flow.feature » avec le scénario « Payer une commande » et ses pas :
      | Claire crée une commande                 |
      | Claire paie la commande                  |
      | Claire relit la commande au statut PAID  |
      | Claire relit le paiement                 |
    When Claire construit les workflows
    Then un document Arazzo 1.1 de 4 étapes est proposé pour « Payer une commande », dans le fichier « arazzo/payer-une-commande.arazzo.yaml »
    And sa structure est validée par Foundry

  @AC-02 @happy-path
  Scenario: S2_Chaque étape du workflow s'appuie sur une opération du contrat et un exemple existant
    Given le fichier « features/order-flow.feature » avec le scénario « Payer une commande » et ses pas :
      | Claire crée une commande                 |
      | Claire paie la commande                  |
      | Claire relit la commande au statut PAID  |
      | Claire relit le paiement                 |
    When Claire construit les workflows
    Then les étapes de « Payer une commande » sont :
      | étape      | opération                       | exemple          |
      | createOrder | POST /orders                    | commande-creee   |
      | payOrder    | POST /orders/{orderId}/payments | paiement-accepte |
      | getOrder    | GET /orders/{orderId}           | commande-payee   |
      | getPayment  | GET /payments/{paymentId}       | paiement-lu      |
    And chaque étape du document référence son opération et son exemple

  @AC-03 @happy-path
  Scenario: S3_L'identifiant créé est celui que la relecture consomme, par le link du contrat, et le critère de succès est repris
    Given le fichier « features/order-flow.feature » avec le scénario « Payer une commande » et ses pas :
      | Claire crée une commande                 |
      | Claire paie la commande                  |
      | Claire relit la commande au statut PAID  |
      | Claire relit le paiement                 |
    When Claire construit les workflows
    Then l'étape « createOrder » produit « orderId » depuis « $response.body#/id »
    And l'étape « getOrder » consomme « orderId » produit par « createOrder »
    And l'exemple de « getOrder » relit l'id ORD-104233 que l'exemple de « createOrder » a créé
    And le critère de succès de « getOrder » est « $response.body#/status == 'PAID' »
    And l'étape « getPayment » consomme « paymentId » produit par « payOrder »

  @AC-04 @error-case
  Scenario: S4_Une étape sans opération dans Order API 1.3 est signalée et aucun workflow incomplet n'est proposé
    Given le fichier « features/order-flow.feature » avec le scénario « Annuler une commande payée » et ses pas :
      | Claire crée une commande   |
      | Claire paie la commande    |
      | Claire annule la commande  |
    When Claire construit les workflows
    Then aucun workflow n'est proposé pour « Annuler une commande payée »
    And l'étape « Claire annule la commande » est signalée « NoOperation » pour « DELETE /orders/{orderId} »
    And les étapes « Claire crée une commande » et « Claire paie la commande » ne sont pas signalées

  @AC-01 @rules
  Scenario: S5_Le workflow ne sort qu'une fois prévisualisé, tel que Claire l'a lu
    Given le fichier « features/order-flow.feature » avec le scénario « Payer une commande » et ses pas :
      | Claire crée une commande                 |
      | Claire paie la commande                  |
      | Claire relit la commande au statut PAID  |
      | Claire relit le paiement                 |
    When Claire télécharge le workflow de « Payer une commande » sans l'avoir prévisualisé
    Then le téléchargement est refusé : le workflow de « Payer une commande » n'est plus celui prévisualisé
    When Claire prévisualise les workflows
    And Claire télécharge le workflow de « Payer une commande » qu'elle a prévisualisé
    Then le fichier Arazzo téléchargé est « payer-une-commande.arazzo.yaml » et son contenu est le document prévisualisé

  @AC-03 @error-case
  Scenario: S6_Un critère de succès hors de l'énumération du contrat est signalé, jamais écrit
    Given le fichier « features/order-flow.feature » avec le scénario « Relire une commande livrée » et ses pas :
      | Claire crée une commande                     |
      | Claire relit la commande au statut LIVREE    |
    When Claire construit les workflows
    Then aucun workflow n'est proposé pour « Relire une commande livrée »
    And l'étape « Claire relit la commande au statut LIVREE » est signalée « CriterionOutsideContract » pour « status »

  @AC-03 @error-case
  Scenario: S7_Un identifiant qu'aucune étape précédente ne produit est signalé
    Given le fichier « features/order-flow.feature » avec le scénario « Relire un paiement » et ses pas :
      | Claire relit le paiement  |
    When Claire construit les workflows
    Then aucun workflow n'est proposé pour « Relire un paiement »
    And l'étape « Claire relit le paiement » est signalée « UnchainedParameter » pour « paymentId »

  @AC-01 @rules
  Scenario: S8_Le contrat d'une API d'une autre équipe ne donne aucun workflow
    Given Order API 1.3 importée dans Microcks depuis le dépôt de l'équipe des commandes
    And le fichier « features/order-flow.feature » avec le scénario « Payer une commande » et ses pas :
      | Claire crée une commande                 |
      | Claire paie la commande                  |
      | Claire relit la commande au statut PAID  |
      | Claire relit le paiement                 |
    When Claire construit les workflows
    Then la construction est refusée : Order API 1.3 appartient à l'équipe des commandes

  @AC-04 @edge-case
  Scenario: S9_Des entrées hostiles sont bornées et comptées, sans empêcher le reste
    Given le fichier « features/order-flow.feature » avec le scénario « Payer une commande » et ses pas :
      | Claire crée une commande                 |
      | Claire paie la commande                  |
      | Claire relit la commande au statut PAID  |
      | Claire relit le paiement                 |
    And le fichier « features/long.feature » avec le scénario « Un pas trop long » dont le pas fait 301 caractères
    And .foundry/mappings.yaml ajoute un motif de 7 paramètres
    When Claire construit les workflows
    Then aucun workflow n'est proposé pour « Un pas trop long »
    And son pas est signalé « StepTooLong »
    And 1 motif est compté non lu
    And un document Arazzo 1.1 de 4 étapes est proposé pour « Payer une commande », dans le fichier « arazzo/payer-une-commande.arazzo.yaml »

  @AC-02 @edge-case
  Scenario: S10_Les pas du contexte (Background) du fichier ouvrent chaque workflow, avant ceux du scénario
    Given le fichier « features/order-flow.feature » dont le contexte (Background) a les pas :
      | Claire crée une commande |
      | Claire paie la commande  |
    And le fichier « features/order-flow.feature » avec le scénario « Relire le paiement » et ses pas :
      | Claire relit le paiement |
    When Claire construit les workflows
    Then un document Arazzo 1.1 de 3 étapes est proposé pour « Relire le paiement », dans le fichier « arazzo/relire-le-paiement.arazzo.yaml »
    And les étapes de « Relire le paiement » sont :
      | étape       | opération                       | exemple          |
      | createOrder | POST /orders                    | commande-creee   |
      | payOrder    | POST /orders/{orderId}/payments | paiement-accepte |
      | getPayment  | GET /payments/{paymentId}       | paiement-lu      |

  @AC-01 @edge-case
  Scenario: S11_Deux scénarios de même nom donnent deux workflows, chacun téléchargé par son identifiant
    Given le fichier « features/order-flow.feature » avec le scénario « Payer une commande » et ses pas :
      | Claire crée une commande |
      | Claire paie la commande  |
    And le fichier « features/order-flow.feature » avec le scénario « Payer une commande » et ses pas :
      | Claire crée une commande                 |
      | Claire paie la commande                  |
      | Claire relit la commande au statut PAID  |
      | Claire relit le paiement                 |
    When Claire prévisualise les workflows
    Then 2 workflows sont proposés pour le scénario « Payer une commande » : « payer-une-commande » et « payer-une-commande-2 »
    When Claire télécharge le workflow « payer-une-commande-2 » qu'elle a prévisualisé
    Then le fichier Arazzo téléchargé est « payer-une-commande-2.arazzo.yaml » et son contenu est le document prévisualisé du workflow « payer-une-commande-2 », de 4 étapes

  @AC-04 @edge-case
  Scenario: S15_Un scénario compose un workflow de 20 pas au plus : au-delà, son 21e pas est signalé et aucun workflow n'est proposé
    Given le fichier « features/order-flow.feature » avec le scénario « Créer vingt commandes » de 20 pas « Claire crée une commande »
    And le fichier « features/order-flow.feature » avec le scénario « Créer vingt et une commandes » de 21 pas « Claire crée une commande »
    When Claire construit les workflows
    Then un document Arazzo 1.1 de 20 étapes est proposé pour « Créer vingt commandes », dans le fichier « arazzo/creer-vingt-commandes.arazzo.yaml »
    And aucun workflow n'est proposé pour « Créer vingt et une commandes »
    And le pas n° 21 de « Créer vingt et une commandes », « Claire crée une commande », est signalé « TooManySteps » pour « 21 », sans opération ni exemple

  @AC-03 @rules
  Scenario: S16_La relecture consomme l'identifiant de la création la plus proche
    Given le fichier « features/order-flow.feature » avec le scénario « Relire après deux créations » et ses pas :
      | Claire crée une commande                   |
      | Claire crée une commande                   |
      | Claire relit la commande au statut CREATED |
    When Claire construit les workflows
    Then dans « Relire après deux créations », l'étape « getOrder » consomme « orderId » que « createOrder-2 » produit depuis « $response.body#/id », par le lien « contract »

  @AC-03 @rules
  Scenario: S17_Une valeur capturée qui ne nomme aucun champ de l'opération ne devient pas un critère et est comptée
    Given .foundry/mappings.yaml ajoute le motif « Claire relit la commande en {etat} » vers « GET /orders/{orderId} »
    And le fichier « features/order-flow.feature » avec le scénario « Relire la commande en PAID » et ses pas :
      | Claire crée une commande         |
      | Claire relit la commande en PAID |
    When Claire construit les workflows
    Then un document Arazzo 1.1 de 2 étapes est proposé pour « Relire la commande en PAID », dans le fichier « arazzo/relire-la-commande-en-paid.arazzo.yaml »
    And seule 1 valeur capturée est comptée non lue

  @AC-03 @rules
  Scenario: S18_Une valeur capturée qui nomme un champ de l'opération devient un critère, rien n'est compté non lu
    Given le fichier « features/order-flow.feature » avec le scénario « Payer une commande » et ses pas :
      | Claire crée une commande                 |
      | Claire paie la commande                  |
      | Claire relit la commande au statut PAID  |
      | Claire relit le paiement                 |
    When Claire construit les workflows
    Then le critère de succès de « getOrder » est « $response.body#/status == 'PAID' »
    And rien n'est compté non lu

  @AC-04 @edge-case
  Scenario: S19_Un fichier que le lecteur Gherkin ne sait pas lire est compté, sans empêcher les workflows des autres
    Given le fichier « features/order-flow.feature » avec le scénario « Payer une commande » et ses pas :
      | Claire crée une commande                 |
      | Claire paie la commande                  |
      | Claire relit la commande au statut PAID  |
      | Claire relit le paiement                 |
    And le fichier « features/broken.feature » que le lecteur Gherkin ne sait pas lire
    When Claire construit les workflows
    Then un document Arazzo 1.1 de 4 étapes est proposé pour « Payer une commande », dans le fichier « arazzo/payer-une-commande.arazzo.yaml »
    And seul 1 fichier est compté non lu
