@event-channel
Feature: Karim ouvre un canal d'une API Événements et lit ses messages

  La page d'un canal dit ce que le canal annonce, si l'API envoie ou reçoit, ses messages, leurs champs avec leur type et leur
  règle, et où se connecter, avec les mêmes mots que pour une API REST. Ce que Foundry ne sait pas lire se dit, sans champ
  inventé (PRD du portail, FR-101 et FR-103).

  Background:
    Given orders-events 1.0.0, API Événements de payments-team, dont Microcks tient le contrat :
      """
      asyncapi: 2.6.0
      info: {title: orders-events, version: 1.0.0}
      defaultContentType: application/json
      servers:
        production:
          url: 'broker.{env}.acme.test:9093'
          protocol: kafka-secure
          description: Les événements de la production
          variables: {env: {default: prod}}
          security: [{sasl: []}, {passerelle: []}]
        recette: {url: 'recette.acme.test:9092', protocol: kafka, security: []}
        secours: {url: 'mqtt.acme.test', protocol: mqtt}
      channels:
        orders/created:
          description: Une commande vient d'être créée.
          servers: [production, recette]
          subscribe:
            summary: Suivre les commandes créées
            message: {$ref: '#/components/messages/OrderCreated'}
        'orders/{region}/updated':
          parameters:
            region: {description: La région de la commande, schema: {type: string, enum: [eu, us]}}
          subscribe: {message: {name: OrderUpdated, payload: {type: object, properties: {id: {type: string}}}}}
        orders/payments:
          subscribe: {message: {oneOf: [{$ref: '#/components/messages/OrderPaid'}, {$ref: '#/components/messages/OrderRefunded'}]}}
        orders/cancel:
          publish: {message: {name: CancelOrder, payload: {type: array, items: {type: object, required: [id], properties: {id: {type: string}}}}}}
        orders/stock:
          subscribe: {message: {name: StockMoved, schemaFormat: 'application/vnd.apache.avro;version=1.9.0', payload: {type: record, name: Stock, fields: [{name: sku, type: string}]}}}
        orders/shipping:
          subscribe: {message: {name: OrderShipped, schemaFormat: 'application/vnd.google.protobuf;version=3', payload: 'message Shipped {}'}}
        orders/elsewhere:
          subscribe: {message: {name: Elsewhere, payload: {$ref: 'commandes.yaml#/Commande'}}}
        orders/silent:
          subscribe: {}
        orders/lost:
          servers: [ancien, oubli]
          subscribe: {message: {$ref: '#/components/messages/OrderLost'}}
        orders/remote: {$ref: 'canaux.yaml#/remote'}
      components:
        securitySchemes:
          sasl: {type: scramSha512}
          passerelle: {type: httpApiKey, in: header, name: X-Api-Key}
        messages:
          OrderCreated:
            title: Commande créée
            description: Envoyé une fois par commande.
            headers: {type: object, properties: {correlationId: {type: string, format: uuid}}}
            payload:
              type: object
              required: [orderId, amount]
              properties:
                orderId: {type: string, description: Le numéro de la commande}
                amount: {type: integer, minimum: 1, maximum: 1000}
                customer: {$ref: '#/components/schemas/Customer'}
          OrderPaid: {payload: {type: object, properties: {paidAt: {type: string, format: date-time}}}}
          OrderRefunded: {payload: {type: object, properties: {reason: {type: string, maxLength: 140}}}}
        schemas:
          Customer: {type: object, properties: {email: {type: string}, sponsor: {$ref: '#/components/schemas/Customer'}}}
      """

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim lit ce que le canal annonce, puis les champs du message, et ses en-têtes à part
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then le canal orders/created annonce « Une commande vient d'être créée. », et l'API envoie
    And l'opération dit « Suivre les commandes créées »
    And le message OrderCreated, « Commande créée », dit « Envoyé une fois par commande. », en application/json
    And son contenu, objet, a les champs :
      | nom              | type   | requis | règle      | sens                      |
      | orderId          | string | oui    |            | Le numéro de la commande  |
      | amount           | integer | oui   | de 1 à 1000 |                          |
      | customer         | object | non    |            |                           |
      | customer.email   | string | non    |            |                           |
      | customer.sponsor | object | non    |            |                           |
    And ses en-têtes sont à part :
      | nom           | type        | requis | règle | sens |
      | correlationId | string uuid | non    |       |      |

  @AC-01
  Scenario: S2_Le sens est celui de l'API, pas celui de son client
    When Karim ouvre le canal « PUBLISH orders/cancel »
    Then le canal orders/cancel n'annonce rien, et l'API reçoit
    And le message CancelOrder est une liste, dont chaque élément a les champs :
      | nom | type   | requis | règle | sens |
      | id  | string | oui    |       |      |

  @AC-01
  Scenario Outline: S3_Le même canal écrit en AsyncAPI 3 se lit de la même façon
    Given orders-events 1.0.0, API Événements de payments-team, dont Microcks tient le contrat :
      """
      asyncapi: 3.0.0
      info: {title: orders-events, version: 1.0.0}
      servers:
        production: {host: 'broker.acme.test:9093', pathname: /v1, protocol: kafka, security: [{$ref: '#/components/securitySchemes/sasl'}]}
        recette: {host: 'recette.acme.test:9092', protocol: kafka}
      channels:
        orderCreated:
          address: orders/created
          description: Une commande vient d'être créée.
          servers: [{$ref: '#/servers/production'}]
          parameters: {region: {enum: [eu, us], description: La région}}
          messages:
            created: {$ref: '#/components/messages/OrderCreated'}
            CancelOrder: {payload: {schemaFormat: application/schema+json;version=draft-07, schema: {type: object, properties: {id: {type: string}}}}}
      operations:
        sendCreated: {action: send, channel: {$ref: '#/channels/orderCreated'}, messages: [{$ref: '#/channels/orderCreated/messages/created'}]}
        receiveAll: {action: receive, channel: {$ref: '#/channels/orderCreated'}}
      components:
        securitySchemes: {sasl: {type: plain}}
        messages:
          OrderCreated: {name: OrderCreated, payload: {type: object, properties: {orderId: {type: string}}}}
      """
    When Karim ouvre le canal « <clé> »
    Then le canal orders/created annonce « Une commande vient d'être créée. », et l'API <sens>
    And Karim choisit parmi les messages « <messages> »
    And il lit le paramètre region, La région, parmi « eu, us »
    And il lit où se connecter :
      | serveur    | adresse                  | protocole | authentification |
      | production | broker.acme.test:9093/v1 | kafka     | plain            |

    Examples:
      | clé                | sens   | messages                  |
      | SEND sendCreated   | envoie | OrderCreated              |
      | RECEIVE receiveAll | reçoit | OrderCreated, CancelOrder |

  @AC-01
  Scenario: S4_Un canal dit les paramètres de son adresse
    When Karim ouvre le canal « SUBSCRIBE orders/{region}/updated »
    Then il lit le paramètre region, La région de la commande, parmi « eu, us »

  @AC-02 @happy-path
  Scenario: S5_Karim choisit le message à lire
    When Karim ouvre le canal « SUBSCRIBE orders/payments »
    Then Karim choisit parmi les messages « OrderPaid, OrderRefunded »
    And le message OrderPaid a le champ paidAt
    And le message OrderRefunded a le champ reason

  @AC-03 @happy-path
  Scenario: S6_Karim lit où et comment se connecter, pour les seuls serveurs du canal
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then il lit où se connecter :
      | serveur    | adresse                    | protocole    | authentification                       |
      | production | broker.prod.acme.test:9093 | kafka-secure | scramSha512 ou apiKey header X-Api-Key |
      | recette    | recette.acme.test:9092     | kafka        | aucune                                 |

  @AC-03 @edge
  Scenario: S7_Un canal qui ne nomme pas ses serveurs est sur tous, et une authentification non dite reste non dite
    When Karim ouvre le canal « SUBSCRIBE orders/payments »
    Then il lit où se connecter :
      | serveur    | adresse                    | protocole    | authentification                       |
      | production | broker.prod.acme.test:9093 | kafka-secure | scramSha512 ou apiKey header X-Api-Key |
      | recette    | recette.acme.test:9092     | kafka        | aucune                                 |
      | secours    | mqtt.acme.test             | mqtt         | non dite                               |

  @AC-04 @happy-path
  Scenario: S8_Karim télécharge le document AsyncAPI
    When Karim télécharge le contrat d'orders-events
    Then il reçoit « orders-events-1.0.0.yaml », identique au contrat que Microcks tient
    And la page d'orders-events propose de le télécharger

  @AC-05
  Scenario Outline: S9_Un contenu que Foundry ne détaille pas est dit, sans champ
    When Karim ouvre le canal « SUBSCRIBE <canal> »
    Then le contenu du message <message> est en <format>, sans champ

    Examples:
      | canal           | message      | format   |
      | orders/stock    | StockMoved   | Avro     |
      | orders/shipping | OrderShipped | Protobuf |

  @AC-05 @edge
  Scenario: S10_Un contenu écrit dans un autre fichier n'est pas lu, et la page le dit
    When Karim ouvre le canal « SUBSCRIBE orders/elsewhere »
    Then le contenu du message Elsewhere n'a pas pu être lu, sans champ

  @AC-05 @edge
  Scenario: S11_Un canal dont le contrat ne décrit pas le message n'en montre aucun
    When Karim ouvre le canal « SUBSCRIBE orders/silent »
    Then le canal ne décrit aucun message

  @AC-05
  Scenario Outline: S12_Un contrat illisible se dit
    Given <contrat>
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then la page dit que le contrat est illisible, sans message ni serveur

    Examples:
      | contrat                                                   |
      | Microcks tient pour orders-events un texte qui n'est pas un contrat AsyncAPI |
      | Microcks sert orders-events sans tenir son contrat        |

  @edge
  Scenario: S13_Une opération que Microcks sert et que le contrat ne décrit pas se dit
    Given Microcks sert aussi « SUBSCRIBE orders/legacy » pour orders-events
    When Karim ouvre le canal « SUBSCRIBE orders/legacy »
    Then la page dit que le contrat ne décrit pas ce canal

  @edge
  Scenario: S14_Un catalogue gardé avant cette lecture le dit jusqu'à la passe suivante
    Given une passe faite avant que Foundry garde les canaux
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then la page dit que la prochaine passe lira le canal

  @edge
  Scenario: S15_Un canal que la version en vigueur n'a pas est introuvable
    When Karim ouvre le canal « SUBSCRIBE orders/inconnu »
    Then il lit que l'opération est introuvable, et celles que l'API sert

  @security
  Scenario: S16_Une API Événements privée reste inconnue d'une autre équipe
    Given orders-events est privée à payments-team
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then il reçoit la même réponse que pour une API qui n'existe pas

  @security
  Scenario: S17_Une API sans propriétaire ne montre pas ses canaux
    Given orders-events n'a pas de propriétaire
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then il lit qu'aucune équipe ne possède l'API

  @security
  Scenario: S18_Un partenaire et le public ne lisent rien de plus qu'avant
    Given orders-events est publique, et ouverte à Lumen Bank
    When Léa, de Lumen Bank, ouvre le canal « SUBSCRIBE orders/created »
    Then elle est refusée
    And ni la page de Léa ni la page publique ne disent un champ, un message ou un serveur du contrat

  @edge
  Scenario: S19_La page d'une API Événements ne donne pas l'adresse d'un mock REST, qui ne répondrait pas
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then la page d'orders-events ne donne ni adresse de mock ni essai

  @AC-03 @edge
  Scenario: S20_Un canal qui ne nomme que des serveurs absents du contrat les nomme, sans adresse
    When Karim ouvre le canal « SUBSCRIBE orders/lost »
    Then il lit que le canal nomme les serveurs « ancien, oubli », que le contrat ne déclare pas

  @AC-05 @edge
  Scenario: S21_Un message que le contrat ne contient pas n'est pas lu, et la page le dit
    When Karim ouvre le canal « SUBSCRIBE orders/lost »
    Then le contenu du message OrderLost n'a pas pu être lu, sans champ

  @AC-05 @edge
  Scenario: S22_Un canal écrit dans un autre fichier est dit tel, sans message ni serveur
    When Karim ouvre le canal « SUBSCRIBE orders/remote »
    Then la page dit que le contrat place ce canal ailleurs, sans message ni serveur

  @edge
  Scenario: S23_Le contexte pour un agent d'une API Événements ne parle pas de mock
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then ni le contexte d'orders-events ni celui de cette opération ne parlent de mock

  @AC-03 @AC-05 @edge
  Scenario: S24_Un serveur écrit dans un autre fichier est dit tel, sans passer pour un serveur sans adresse
    Given orders-events 1.0.0, API Événements de payments-team, dont Microcks tient le contrat :
      """
      asyncapi: 2.6.0
      info: {title: orders-events, version: 1.0.0}
      servers:
        production: {$ref: 'serveurs.yaml#/production'}
        recette: {url: 'recette.acme.test:9092', protocol: kafka}
      channels:
        orders/created: {subscribe: {message: {name: OrderCreated}}}
      """
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then la page dit que le contrat place ailleurs le serveur « production », et lui seul

  @AC-01 @AC-05 @edge
  Scenario: S25_Des en-têtes que complète un trait écrit dans un autre fichier sont dits non lus, avec ceux que le contrat donne
    Given orders-events 1.0.0, API Événements de payments-team, dont Microcks tient le contrat :
      """
      asyncapi: 2.6.0
      info: {title: orders-events, version: 1.0.0}
      channels:
        orders/created:
          subscribe:
            message:
              name: OrderCreated
              headers: {type: object, properties: {correlationId: {type: string, format: uuid}}}
              traits: [{$ref: 'traits.yaml#/entetes'}]
      """
    When Karim ouvre le canal « SUBSCRIBE orders/created »
    Then les en-têtes du message OrderCreated n'ont pas pu être tous lus
    And ses en-têtes sont à part :
      | nom           | type        | requis | règle | sens |
      | correlationId | string uuid | non    |       |      |
