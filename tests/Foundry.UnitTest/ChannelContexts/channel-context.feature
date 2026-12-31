@channel-context
Feature: L'agent de Karim trouve un canal et le lit, comme sa page le montre à Karim

  Karim, développeur de checkout, laisse son agent de code trouver un canal par un champ ou un message, puis le lire par l'outil
  get_operation, en Markdown, dans la même forme qu'une opération REST, afin qu'il écrive un consommateur juste du premier coup. L'agent
  lit ce que la page montre, avec les droits de Karim, et rien de plus (PRD du portail, FR-201 à FR-205, NFR-02, NFR-05).

  Background:
    Given orders-events 1.0.0, API Événements de payments-team, dont Microcks tient le contrat :
      """
      asyncapi: 2.6.0
      info: {title: orders-events, version: 1.0.0}
      servers:
        production:
          url: broker.acme.test:9093
          protocol: kafka-secure
          description: Le broker de production
          security: [{motDePasse: []}]
      channels:
        orders/created:
          description: Une commande vient d'être créée.
          subscribe:
            description: Le stock réserve les articles.
            message: {$ref: '#/components/messages/OrderCreated'}
        orders/{region}/payments:
          parameters: {region: {description: La région de vente, schema: {type: string, enum: [eu, us]}}}
          subscribe: {message: {oneOf: [{$ref: '#/components/messages/OrderPaid'}, {$ref: '#/components/messages/OrderRefunded'}]}}
        orders/cancel:
          publish: {message: {$ref: '#/components/messages/CancelOrder'}}
      components:
        securitySchemes: {motDePasse: {type: scramSha512}}
        messages:
          OrderCreated:
            title: Commande créée
            contentType: application/json
            headers: {type: object, properties: {correlationId: {type: string}}}
            payload:
              type: object
              required: [orderId]
              properties:
                orderId: {type: string, description: Le numéro de la commande, maxLength: 40}
                totalAmount: {type: integer, minimum: 1}
          OrderPaid: {payload: {type: object, properties: {paymentId: {type: string}}}}
          OrderRefunded: {payload: {type: object, properties: {refundId: {type: string}}}}
          CancelOrder: {payload: {type: object, properties: {reason: {type: string}}}}
      """
    And Microcks tient pour « SUBSCRIBE orders/created » les exemples :
      | exemple         | en-têtes           | contenu             | origine          |
      | commande payée  | correlationId: c-1 | {"orderId":"ord_1"} | contrat          |
      | commande géante |                    | {"orderId":"ord_9"} | un autre fichier |
    And Microcks envoie les messages d'orders-events toutes les 3 secondes sur KAFKA, au broker « kafka.acme.test:9092 »

  @AC-01 @walking-skeleton @happy-path
  Scenario Outline: S1_L'agent trouve le canal par un message ou un champ qu'il porte
    When l'agent de Karim cherche « <texte> »
    Then il trouve <trouvé> du canal « <canal> »

    Examples:
      | texte          | trouvé                 | canal                               |
      | commande créée | l'opération            | SUBSCRIBE orders/created            |
      | OrderRefunded  | l'opération            | SUBSCRIBE orders/{region}/payments  |
      | totalAmount    | le champ totalAmount   | SUBSCRIBE orders/created            |
      | correlationId  | le champ correlationId | SUBSCRIBE orders/created            |
      | region         | le champ region        | SUBSCRIBE orders/{region}/payments  |

  @AC-01 @edge
  Scenario: S2_Un canal gardé après la première recherche est trouvé sans attendre une autre passe
    Given une passe faite avant que Foundry garde les canaux
    And l'agent de Karim a cherché « totalAmount » sans rien trouver
    When la passe garde les canaux
    And l'agent de Karim cherche « totalAmount »
    Then il trouve le champ totalAmount du canal « SUBSCRIBE orders/created »

  @AC-02 @happy-path
  Scenario: S3_L'agent lit le canal : sens, message, champs, exemples, mock et serveurs
    When l'agent de Karim lit « SUBSCRIBE orders/created » d'orders-events
    Then il reçoit, dans cet ordre :
      | texte                                                                    |
      | orders-events                                                            |
      | SUBSCRIBE orders/created                                                 |
      | Une commande vient d'être créée.                                         |
      | Sens : L'API envoie les messages.                                        |
      | Le stock réserve les articles.                                           |
      | Commande créée                                                           |
      | application/json                                                         |
      | orderId · chaîne · requis · 40 caractères au plus                        |
      | Le numéro de la commande                                                 |
      | totalAmount · entier · facultatif · au moins 1                            |
      | correlationId · chaîne · facultatif                                       |
      | commande payée                                                           |
      | correlationId: c-1                                                       |
      | {"orderId":"ord_1"}                                                      |
      | Microcks envoie les exemples toutes les 3 secondes.                      |
      | Protocole : Kafka                                                        |
      | Broker : kafka.acme.test:9092                                            |
      | Topic : ordersevents-1.0.0-orders-created                                |
      | broker.acme.test:9093 · kafka-secure                                     |
      | Authentification : Identifiant et mot de passe (SASL SCRAM-SHA-512)       |
    And chaque texte du contrat est dans un bloc « Texte du contrat »
    And rien n'y parle de requête, de réponse ou d'opération non observée

  @AC-02 @edge
  Scenario: S4_Un canal à plusieurs messages les donne tous, et dit de quel message est chaque exemple
    Given Microcks tient pour « SUBSCRIBE orders/{region}/payments » les exemples :
      | exemple       | en-têtes | contenu              | origine |
      | par carte     |          | {"paymentId":"p_1"}  | contrat |
    When l'agent de Karim lit « SUBSCRIBE orders/{region}/payments » d'orders-events
    Then il reçoit, dans cet ordre :
      | texte                                                                     |
      | Champ : region · chemin                                                   |
      | Règle : requis · parmi eu, us                                             |
      | ### Message 1                                                             |
      | OrderPaid                                                                 |
      | paymentId · chaîne                                                        |
      | ### Message 2                                                             |
      | OrderRefunded                                                             |
      | refundId · chaîne                                                         |
      | par carte                                                                 |
      | Ni Microcks ni le contrat ne disent de quel message du canal c'est un exemple. |

  @AC-02 @AC-04 @edge
  Scenario: S5_Un exemple dont Foundry ne peut établir l'origine est nommé, sans son contenu
    When l'agent de Karim lit « SUBSCRIBE orders/created » d'orders-events
    Then « commande géante » est nommé, sans « ord_9 », et l'agent lit pourquoi

  @AC-02 @AC-04 @edge
  Scenario Outline: S6_Un exemple relu dans Foundry suit la règle d'une opération REST
    Given Inès a relu « <exemple> » de « SUBSCRIBE orders/created », dont les valeurs viennent de « <origine> »
    When l'agent de Karim lit « SUBSCRIBE orders/created » d'orders-events
    Then l'agent lit que « <exemple> » est relu, et <reçoit> « <valeur> »

    Examples:
      | exemple         | origine    | reçoit       | valeur |
      | commande géante | technique  | reçoit       | ord_9  |
      | commande payée  | dictionary | ne reçoit pas | ord_1  |

  @AC-02 @AC-04 @security
  Scenario: S6b_Un exemple accepté par la règle de l'équipe est nommé sans son contenu, comme pour une opération REST
    Given la règle de l'équipe a accepté « commande géante » de « SUBSCRIBE orders/created », dont les valeurs viennent de « technique »
    When l'agent de Karim lit « SUBSCRIBE orders/created » d'orders-events
    Then « commande géante » est nommé, sans « ord_9 », et l'agent lit pourquoi

  @AC-02 @edge
  Scenario: S7_Quand Microcks n'envoie pas, l'agent lit pourquoi et ne reçoit aucune adresse
    Given Microcks n'a pas de composant asynchrone
    When l'agent de Karim lit « SUBSCRIBE orders/created » d'orders-events
    Then il reçoit « Microcks n'envoie pas ces messages : son composant d'envoi est désactivé. »
    And il ne reçoit ni « kafka.acme.test » ni « ordersevents-1.0.0 »

  @AC-02 @edge
  Scenario: S8_Un exemple trop long pour un agent est nommé, et l'agent lit combien manquent
    Given Microcks tient pour « SUBSCRIBE orders/created » 3 exemples du contrat, de 15000 caractères chacun
    When l'agent de Karim lit « SUBSCRIBE orders/created » d'orders-events
    Then il reçoit les 3 exemples par leur nom, 2 en entier, dans moins de 40000 caractères
    And il reçoit « En-têtes et contenu de 1 exemple ci-dessus non donnés »

  @AC-02 @edge
  Scenario Outline: S9_L'agent lit ce que Foundry n'a pas pu lire, sans rien d'inventé
    Given <cas>
    When l'agent de Karim lit « SUBSCRIBE orders/created » d'orders-events
    Then il reçoit « <phrase> »
    And il ne reçoit ni « OrderCreated » ni « Sens : »

    Examples:
      | cas                                                                      | phrase                                                                         |
      | Microcks tient pour orders-events un texte qui n'est pas un contrat AsyncAPI | Foundry n'a pas pu lire le contrat AsyncAPI de cette API                       |
      | une passe faite avant que Foundry garde les canaux                       | Ce canal n'est pas encore connu : la prochaine passe du catalogue le lit.      |

  @AC-02 @edge
  Scenario: S10_Un canal inconnu répond comme une opération inconnue, avec les canaux de l'API
    When l'agent de Karim lit « SUBSCRIBE orders/creee » d'orders-events
    Then il lit que l'opération est introuvable, et « SUBSCRIBE orders/created » parmi celles de l'API

  @AC-03 @happy-path
  Scenario: S11_Le contexte de l'API donne ses canaux, leur sens et leurs messages, avec leur adresse
    When l'agent de Karim lit le contexte d'orders-events
    Then il reçoit, dans cet ordre :
      | texte                                                                                                   |
      | SUBSCRIBE orders/created                                                                                |
      | Message : OrderCreated · Commande créée                                                                 |
      | Sens : L'API envoie les messages.                                                                       |
      | (/api/portal/apis/orders-events/context.md?operation=SUBSCRIBE%20orders%2Fcreated)                      |
      | SUBSCRIBE orders/{region}/payments                                                                      |
      | Message : OrderPaid                                                                                     |
      | Message : OrderRefunded                                                                                 |
      | (/api/portal/apis/orders-events/context.md?operation=SUBSCRIBE%20orders%2F%7Bregion%7D%2Fpayments)      |
      | PUBLISH orders/cancel                                                                                   |
      | Message : CancelOrder                                                                                   |
      | Sens : L'API reçoit les messages.                                                                       |
    And aucune adresse ne porte le nom d'un canal dans son chemin

  @AC-03 @edge
  Scenario: S12_Le contexte de l'API dit quand ses canaux ne sont pas encore lus
    Given une passe faite avant que Foundry garde les canaux
    When l'agent de Karim lit le contexte d'orders-events
    Then il reçoit « Ce canal n'est pas encore connu : la prochaine passe du catalogue le lit. »

  @AC-04 @error-path
  Scenario Outline: S13_Une API que Karim ne voit pas, ou sans propriétaire, ne donne rien d'un canal
    Given orders-events <cas>
    When l'agent de Karim cherche « totalAmount »
    Then il ne trouve rien
    When l'agent de Karim lit « SUBSCRIBE orders/created » d'orders-events
    Then il lit que <refus>
    When l'agent de Karim lit les canaux d'orders-events
    Then il lit que <refus>

    Examples:
      | cas                         | refus                         |
      | est privée à payments-team  | l'API est inconnue            |
      | n'a pas de propriétaire     | aucune équipe ne possède l'API |

  @AC-04 @error-path
  Scenario: S14_Léa, de Lumen Bank, et le public ne reçoivent aucun canal
    Given orders-events est publique, et ouverte à Lumen Bank
    When l'agent de Léa lit « SUBSCRIBE orders/created » d'orders-events
    Then il est refusé
    When l'agent de Léa lit les canaux d'orders-events
    Then il est refusé
    And ni la recherche de Léa, ni ses pages, ni le contexte public ne disent un message, un champ ou un topic
