@event-examples
Feature: Générer les exemples des messages d'un contrat AsyncAPI

  Inès, QA de l'équipe paiements, obtient les exemples des messages de « orders-events » avec les techniques du REST, sur le
  schéma de chaque message, puis les relit et les livre comme ceux d'une API REST, pour que les consommateurs d'événements
  essaient leur code sur un mock crédible (EP-001-S24, E1.11).

  Background:
    Given le contrat « orders-events » dont le message « OrderCreated » a un champ « amount » entre 1 et 1000
    And le dictionnaire de l'équipe donne la devise « EUR »

  @AC-01 @walking-skeleton @happy-path
  Scenario Outline: S1_Inès obtient un exemple par technique, dont aux bornes, avec l'origine de chaque valeur
    Given le contrat est écrit en AsyncAPI <version>
    When Inès génère les exemples du contrat
    Then l'opération « <opération> » a les exemples :
      | exemple                                  | technique       | amount |
      | OrderCreated nominal                     | nominal         |        |
      | OrderCreated boundary.values amount 1    | boundary-values | 1      |
      | OrderCreated boundary.values amount 1000 | boundary-values | 1000   |
    And la valeur « currency » de chaque exemple vient du dictionnaire
    And la valeur « channel » de chaque exemple vient du contrat
    And la valeur « amount » des exemples aux bornes vient de « technique boundary.values v1 »
    And l'en-tête « correlationId » de chaque exemple a une valeur et son origine
    And le fichier APIExamples donne chaque message sous « eventMessage », sans requête ni réponse

    Examples:
      | version | opération                |
      | 2.6.0   | SUBSCRIBE orders/created |
      | 3.0.0   | SEND sendOrderCreated    |

  @AC-01 @edge-case
  Scenario: S2_Une valeur hors du contrat n'est jamais proposée, car le mock l'enverrait à tous les consommateurs
    When Inès génère les exemples du contrat
    Then aucun exemple ne porte le montant 0 ni le montant 1001

  @AC-01 @AC-04 @edge-case
  Scenario: S3_La même graine donne les mêmes fichiers
    When Inès génère les exemples du contrat
    And Inès génère à nouveau les exemples du contrat
    Then les fichiers des deux générations sont identiques

  @AC-02 @happy-path
  Scenario: S4_Inès corrige un exemple, en refuse un, accepte les autres et livre un seul fichier
    When Inès génère les exemples du contrat
    And elle corrige « amount » à 250 dans « OrderCreated nominal »
    And elle refuse « OrderCreated boundary.values amount 1000 »
    And elle accepte « OrderCreated nominal »
    And elle accepte « OrderCreated boundary.values amount 1 »
    And elle ouvre la pull request
    Then les contrôles de la livraison sont passés
    And la pull request porte un seul fichier APIExamples
    And le fichier livré garde « OrderCreated nominal » avec le montant 250 et « OrderCreated boundary.values amount 1 »
    And l'archive ZIP porte le même fichier

  @AC-02 @error-case
  Scenario: S5_Une correction hors du contrat est signalée comme pour le REST
    When Inès génère les exemples du contrat
    And elle vérifie la valeur 5000 pour « amount » dans « OrderCreated nominal »
    Then Foundry répond que la valeur dépasse le maximum 1000

  @AC-04 @happy-path
  Scenario: S6_La ligne de commande produit les mêmes fichiers que l'écran
    When Inès génère les exemples du contrat
    And le pipeline génère les exemples du même contrat
    Then le pipeline produit les mêmes fichiers, octet pour octet

  @AC-05 @error-case
  Scenario Outline: S7_Une technique sans objet pour un message est refusée
    When Inès demande la technique « <technique> » pour le contrat
    Then la génération est refusée car « <technique> » ne s'applique pas à un message

    Examples:
      | technique         |
      | declared-error    |
      | state-transitions |

  @AC-03 @edge-case
  Scenario Outline: S8_Un message que le mock n'enverrait pas ne reçoit aucun exemple, et le rapport dit pourquoi
    Given le contrat a aussi <cas>
    When Inès génère les exemples du contrat
    Then aucun exemple n'est produit pour « <opération> »
    And le rapport donne la raison « <raison> » pour « <opération> »
    And l'opération « SUBSCRIBE orders/created » garde ses exemples

    Examples:
      | cas                                        | opération                        | raison                |
      | un canal dont l'adresse porte un paramètre | SUBSCRIBE orders/{region}/closed | channel-parameters    |
      | un message décrit en Avro                  | SUBSCRIBE orders/shipped         | content-not-json      |
      | un message sans contenu décrit             | SUBSCRIBE orders/opened          | content-not-described |
      | un message d'un autre document             | SUBSCRIBE orders/refunded        | content-elsewhere     |
      | un texte que Microcks prend pour un modèle | SUBSCRIBE orders/templated       | read-by-microcks      |
      | un en-tête que Microcks prend pour un modèle | SUBSCRIBE orders/traced        | read-by-microcks      |
      | un en-tête que Microcks coupe à sa virgule | SUBSCRIBE orders/tagged          | header-split          |

  @AC-05 @happy-path
  Scenario: S9_Foundry dit qu'un contrat décrit des événements
    When Inès charge le contrat
    Then Foundry annonce un contrat d'événements avec l'opération « SUBSCRIBE orders/created »
    When Inès génère les exemples du contrat
    Then la revue annonce les exemples d'une API d'événements

  @AC-02 @error-case
  Scenario Outline: S10_Une correction que Microcks n'enverrait pas telle quelle bloque la livraison
    When Inès génère les exemples du contrat
    And elle corrige « <chemin> » en « <valeur> » dans « OrderCreated nominal »
    And elle accepte « OrderCreated nominal »
    Then la livraison est bloquée car Microcks n'enverrait pas « <lieu> » de « OrderCreated nominal » tel quel

    Examples:
      | chemin                           | valeur             | lieu                  |
      | eventMessage.payload.channel     | {{ request.body }} | payload               |
      | eventMessage.payload.channel     | response.code      | payload               |

  @AC-03 @edge-case
  Scenario: S11_Une génération trop grande s'arrête à sa borne, et dit ce qu'elle laisse
    Given le contrat a aussi 60 canaux dont le message a 50 champs entre 1 et 1000
    When Inès génère les exemples du contrat
    Then 2057 exemples aux bornes sont proposés
    And chaque message garde son exemple nominal
    And le rapport donne la raison « too-many-examples » pour « SUBSCRIBE orders/50 »
    When le pipeline génère les exemples du même contrat
    Then le pipeline produit les mêmes fichiers, octet pour octet
    And le pipeline laisse les mêmes exemples de côté
