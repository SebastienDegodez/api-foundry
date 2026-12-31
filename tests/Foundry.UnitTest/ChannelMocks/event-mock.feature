@event-mock
Feature: Karim lit les exemples d'un message et sait où écouter le mock

  La page d'un canal montre les exemples que Microcks tient, contenu et en-têtes, et ceux que l'équipe a relus dans Foundry. Quand
  Microcks envoie ces messages, elle dit où écouter ; quand il ne les envoie pas, elle dit pourquoi, sans donner d'adresse
  (PRD du portail, FR-103 à FR-105).

  Background:
    Given orders-events 1.0.0, API Événements de payments-team, dont Microcks tient le contrat :
      """
      asyncapi: 2.6.0
      info: {title: orders-events, version: 1.0.0}
      channels:
        orders/created:
          subscribe: {message: {$ref: '#/components/messages/OrderCreated'}}
        orders/payments:
          subscribe: {message: {oneOf: [{$ref: '#/components/messages/OrderPaid'}, {$ref: '#/components/messages/OrderRefunded'}]}}
      components:
        messages:
          OrderCreated:
            payload: {type: object, properties: {orderId: {type: string}}}
            examples:
              - {name: commande payée, headers: {correlationId: c-1}, payload: {orderId: ord_1}}
              - {name: commande vide, payload: {orderId: ord_2}}
          OrderPaid:
            payload: {type: object, properties: {orderId: {type: string}}}
            examples: [{name: par carte, payload: {orderId: ord_3}}, {name: le lendemain, payload: {orderId: ord_4}}]
          OrderRefunded:
            payload: {type: object, properties: {orderId: {type: string}}}
            examples: [{name: article rendu, payload: {orderId: ord_5}}, {name: le lendemain, payload: {orderId: ord_6}}]
      """
    And Microcks tient pour « SUBSCRIBE orders/created » les exemples :
      | exemple        | en-têtes           | contenu             | origine          |
      | commande payée | correlationId: c-1 | {"orderId":"ord_1"} | contrat          |
      | commande vide  |                    | {"orderId":"ord_2"} | contrat          |
      | commande géante |                   | {"orderId":"ord_9"} | un autre fichier |
    And Microcks envoie les messages d'orders-events toutes les 3 secondes sur KAFKA, au broker « kafka.acme.test:9092 »

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim lit chaque exemple, et sait lequel est relu
    Given Inès a relu « commande payée » de « SUBSCRIBE orders/created » dans Foundry
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then il lit les exemples :
      | exemple         | en-têtes           | contenu             | origine          | relu |
      | commande payée  | correlationId: c-1 | {"orderId":"ord_1"} | contrat          | oui  |
      | commande vide   |                    | {"orderId":"ord_2"} | contrat          | non  |
      | commande géante |                    | {"orderId":"ord_9"} | un autre fichier | non  |

  @AC-01 @edge
  Scenario: S2_Sans relecture dans Foundry, aucun exemple n'est dit relu
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then aucun exemple n'est dit relu

  @AC-01
  Scenario: S3_Chaque exemple est rangé sous son message, sauf celui dont Microcks ne dit pas le message
    Given Microcks tient pour « SUBSCRIBE orders/payments » les exemples :
      | exemple         | en-têtes | contenu             | origine          |
      | par carte       |          | {"orderId":"ord_3"} | contrat          |
      | article rendu   |          | {"orderId":"ord_5"} | contrat          |
      | le lendemain    |          | {"orderId":"ord_4"} | contrat          |
      | commande géante |          | {"orderId":"ord_9"} | un autre fichier |
    When Karim ouvre le canal « SUBSCRIBE orders/payments »
    Then les exemples sont rangés :
      | exemple         | message       |
      | par carte       | OrderPaid     |
      | article rendu   | OrderRefunded |
      | le lendemain    | non dit       |
      | commande géante | non dit       |

  @AC-02 @happy-path
  Scenario Outline: S4_Karim lit où Microcks envoie les messages, et tous les combien
    Given Microcks envoie les messages d'orders-events toutes les <intervalle> secondes sur <protocole>, au broker « <broker> »
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then il écoute « <destination> » sur « <broker> », en <protocole>, toutes les <intervalle> secondes

    Examples:
      | protocole | broker               | destination                                 | intervalle |
      | KAFKA     | kafka.acme.test:9092 | ordersevents-1.0.0-orders-created           | 3          |
      | WS        | mocks.acme.test      | /api/ws/orders-events/1.0.0/orders/created  | 30         |

  @AC-02
  Scenario: S5_Un canal dont l'adresse a un paramètre donne une destination par valeur
    Given Microcks envoie les exemples de « SUBSCRIBE orders/created » sur « orders/eu/created, orders/us/created, orders/eu/created »
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then il écoute « ordersevents-1.0.0-orders-eu-created, ordersevents-1.0.0-orders-us-created » sur « kafka.acme.test:9092 », en KAFKA, toutes les 3 secondes

  @AC-02 @edge
  Scenario: S6_Un broker que Microcks ne donne pas se dit, sans adresse inventée
    Given Microcks ne donne pas l'adresse de son broker
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then il lit le topic « ordersevents-1.0.0-orders-created », et que l'adresse du broker n'est pas connue

  @AC-03 @happy-path
  Scenario Outline: S7_Quand Microcks n'envoie pas ces messages, la page dit pourquoi et ne donne aucune adresse
    Given <empêchement>
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then la page dit que Microcks n'envoie pas ces messages : <raison>
    And elle ne donne ni adresse, ni protocole, ni intervalle
    And les exemples restent lisibles

    Examples:
      | empêchement                                                               | raison                      |
      | Microcks n'a pas de composant asynchrone                                  | composant absent            |
      | l'envoi de « SUBSCRIBE orders/created » est arrêté                        | envoi arrêté                |
      | « SUBSCRIBE orders/created » demande un envoi toutes les 7 secondes       | intervalle non servi        |
      | « SUBSCRIBE orders/created » répond à une demande                         | sur demande                 |
      | « SUBSCRIBE orders/created » n'a pas de protocole que Foundry connaît     | protocole non dit           |
      | les exemples de « SUBSCRIBE orders/created » attendent un autre appel     | aucun exemple envoyé        |

  @AC-04 @happy-path
  Scenario: S8_Karim ouvre dans Microcks l'opération, ou l'exemple qu'il lit
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then « Ouvrir dans Microcks » mène à « https://mocks.acme.test/#/services/orders-events:1.0.0?operation=SUBSCRIBE%20orders%2Fcreated »
    And depuis « commande vide », à « https://mocks.acme.test/#/services/orders-events:1.0.0?operation=SUBSCRIBE%20orders%2Fcreated&exchange=commande%20vide »

  @AC-04 @edge
  Scenario: S9_Sans Microcks connu du navigateur, la page n'a pas de lien
    Given Foundry ne connaît pas l'adresse de Microcks pour le navigateur
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then la page n'a aucun lien vers Microcks

  @edge
  Scenario: S10_Un contrat illisible laisse les exemples que Microcks tient
    Given Microcks tient pour orders-events un texte qui n'est pas un contrat AsyncAPI
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then la page dit que le contrat est illisible
    And les exemples restent lisibles

  @edge
  Scenario: S11_Un catalogue gardé avant cette lecture le dit jusqu'à la passe suivante
    Given une passe faite avant que Foundry garde les exemples d'un canal
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then la page montre le message et dit que la prochaine passe lira ses exemples

  @edge
  Scenario: S12_Microcks arrêté laisse les exemples de la dernière passe
    Given une passe a gardé les exemples, puis Microcks s'est arrêté
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then les exemples restent lisibles

  @edge
  Scenario: S13_Des exemples trop gros ne sont pas gardés, et la page dit combien
    Given Microcks tient pour « SUBSCRIBE orders/created » 60 exemples
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then il lit 50 exemples, et que 10 autres ne sont pas montrés

  @AC-02 @edge
  Scenario: S16_Un exemple trop gros pour la page laisse dire où Microcks l'envoie
    Given Microcks tient pour « SUBSCRIBE orders/created » un seul exemple, de 600000 caractères
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then il écoute « ordersevents-1.0.0-orders-created » sur « kafka.acme.test:9092 », en KAFKA, toutes les 3 secondes
    And il lit 0 exemples, et que 1 autres ne sont pas montrés

  @AC-02 @edge
  Scenario Outline: S17_Chaque destination est donnée, même celle d'un exemple qui n'est pas montré, et la page dit combien manquent
    Given Microcks tient pour « SUBSCRIBE orders/created » <exemples> exemples, chacun sur son canal
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then il lit <topics> topics, et que <autres> autres ne sont pas montrés

    Examples:
      | exemples | topics | autres |
      | 60       | 60     | 0      |
      | 100      | 100    | 0      |
      | 120      | 100    | 20     |

  @AC-03 @edge
  Scenario Outline: S18_Un protocole que Microcks ne dit pas servir est dit tel, sans affirmer d'envoi
    Given Microcks envoie les messages d'orders-events toutes les 10 secondes sur <protocole>, au broker « <broker> »
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then il lit que Microcks ne dit pas s'il envoie en <protocole>, sur « <destination> » de « <broker> », et aucun intervalle

    Examples:
      | protocole | broker              | destination                       |
      | MQTT      | mqtt.acme.test:1883 | ordersevents-1.0.0-orders/created |
      | SQS       | eu-west-1           | ordersevents-100-orders-created   |

  @AC-03 @edge
  Scenario: S19_À côté de Kafka, un protocole que Microcks ne dit pas servir garde son doute
    Given « SUBSCRIBE orders/created » est aussi sur AMQP
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then Microcks envoie toutes les 3 secondes sur KAFKA, et ne dit pas s'il envoie sur AMQP

  @security
  Scenario: S14_Un partenaire et le public ne lisent ni exemple ni adresse
    Given orders-events est publique, et ouverte à Lumen Bank
    When Léa, de Lumen Bank, ouvre le canal « SUBSCRIBE orders/created »
    Then elle est refusée
    And ni la page de Léa ni la page publique ne disent un exemple, un topic ou un broker

  @security
  Scenario: S15_Une API privée ne dit rien de son mock à une autre équipe
    Given orders-events est privée à payments-team
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then il lit que l'API est inconnue

  @AC-01 @edge
  Scenario: S20_Un exemple généré et livré par Foundry se range sous le message que dit son nom, et se dit relu
    Given Microcks tient pour « SUBSCRIBE orders/payments » les exemples :
      | exemple               | en-têtes | contenu             | origine          |
      | OrderRefunded nominal |          | {"orderId":"ord_7"} | un autre fichier |
      | OrderPaid nominal     |          | {"orderId":"ord_8"} | un autre fichier |
    And Inès a relu « OrderRefunded nominal » de « SUBSCRIBE orders/payments » dans Foundry
    When Karim ouvre le canal « SUBSCRIBE orders/payments »
    Then les exemples sont rangés :
      | exemple               | message       |
      | OrderRefunded nominal | OrderRefunded |
      | OrderPaid nominal     | non dit       |
    And il lit les exemples :
      | exemple               | en-têtes | contenu             | origine          | relu |
      | OrderRefunded nominal |          | {"orderId":"ord_7"} | un autre fichier | oui  |
      | OrderPaid nominal     |          | {"orderId":"ord_8"} | un autre fichier | non  |
