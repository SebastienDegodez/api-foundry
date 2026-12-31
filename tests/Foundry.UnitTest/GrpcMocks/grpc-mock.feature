@grpc-mock
Feature: Karim lit les exemples d'une méthode gRPC et appelle son mock

  La page d'une méthode montre les exemples que Microcks tient : la demande et la réponse, en JSON, et si l'équipe les a relus dans
  Foundry. Microcks sert le gRPC sur un port à part, dont il ne dit pas l'adresse : l'administrateur la donne dans un réglage, et la
  commande de chaque exemple l'appelle. Sans ce réglage, la page le dit et le nomme (PRD du portail, FR-104 et FR-105).

  Background:
    Given acme.refunds.v2.RefundService v2, service gRPC de payments-team
    And l'administrateur a donné l'adresse gRPC de Microcks « http://mocks.acme.test:9090 »
    And Microcks tient pour « CreateRefund » les exemples :
      | exemple               | demande                                                             | réponse                                    |
      | Remboursement total   | {"payment_id":"PAY-1","amount":{"currency":"EUR","units":4990}}     | {"refund_id":"REF-1","status":"STATUS_DONE"}    |
      | Remboursement partiel | {"payment_id":"PAY-2","amount":{"currency":"EUR","units":"1000"}}   | {"refund_id":"REF-2","status":"STATUS_PENDING"} |
    And Microcks tient pour « FindRefund » les exemples :
      | exemple  | demande               | réponse                                      |
      | terminé  | {"id":"REF-1"}          | {"refund_id":"REF-1","status":"STATUS_DONE"}    |
      | attendu  | {"id":"REF-2","page":2} | {"refund_id":"REF-2","status":"STATUS_PENDING"} |

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim lit la demande et la réponse de chaque exemple, et sait lequel est relu
    Given Inès a relu « Remboursement total » de « CreateRefund » dans Foundry
    When Karim ouvre la méthode « CreateRefund »
    Then il lit les exemples :
      | exemple               | demande                                                             | réponse                                    | relu |
      | Remboursement total   | {"payment_id":"PAY-1","amount":{"currency":"EUR","units":4990}}     | {"refund_id":"REF-1","status":"STATUS_DONE"}    | oui  |
      | Remboursement partiel | {"payment_id":"PAY-2","amount":{"currency":"EUR","units":"1000"}}   | {"refund_id":"REF-2","status":"STATUS_PENDING"} | non  |

  @AC-02 @happy-path
  Scenario: S2_Karim copie la commande d'un exemple, que le mock reconnaît
    When Karim ouvre la méthode « FindRefund »
    Then la page dit que le mock choisit d'après « id, page »
    And le mock rend « attendu » à sa demande
    And il copie de « attendu » la commande :
      """
      grpcurl -plaintext \
        -d '{"id":"REF-2","page":2}' \
        'mocks.acme.test:9090' 'acme.refunds.v2.RefundService/FindRefund'
      """

  @AC-02 @happy-path
  Scenario: S3_Une adresse en TLS se dit, et la commande chiffre l'appel
    Given l'administrateur a donné l'adresse gRPC de Microcks « https://grpc.acme.test »
    When Karim ouvre la méthode « FindRefund »
    Then la page donne l'adresse « grpc.acme.test:443 », en TLS
    And il copie de « terminé » la commande :
      """
      grpcurl \
        -d '{"id":"REF-1"}' \
        'grpc.acme.test:443' 'acme.refunds.v2.RefundService/FindRefund'
      """

  @AC-02 @happy-path
  Scenario: S4_L'appel écrit d'après le contrat va à la même adresse
    When Karim ouvre la méthode « SearchRefunds », dont Microcks tient un exemple
    Then la page donne l'adresse « mocks.acme.test:9090 », sans TLS
    And l'appel à copier est :
      """
      grpcurl -plaintext \
        -d '{"payment_id":"string"}' \
        'mocks.acme.test:9090' 'acme.refunds.v2.RefundService/SearchRefunds'
      """

  @AC-03 @happy-path
  Scenario: S5_Sans adresse, la page le dit et nomme le réglage, sans rien inventer
    Given l'administrateur n'a pas donné l'adresse gRPC de Microcks
    When Karim ouvre la méthode « FindRefund »
    Then la page dit que l'adresse n'est pas connue, et nomme le réglage « FOUNDRY_MICROCKS_GRPC_URL »
    And il copie de « terminé » la commande :
      """
      grpcurl -plaintext \
        -d '{"id":"REF-1"}' \
        "$MOCK_GRPC" 'acme.refunds.v2.RefundService/FindRefund'
      """

  @AC-03 @error
  Scenario Outline: S6_Une adresse qui n'en est pas une arrête le démarrage, sans être répétée
    Given l'administrateur a donné l'adresse gRPC de Microcks « <adresse> »
    When Foundry démarre
    Then il s'arrête en nommant « foundry.microcks.grpc-url », sans répéter l'adresse

    Examples:
      | adresse                              |
      | mocks.acme.test:9090                 |
      | grpc://mocks.acme.test:9090          |
      | http://karim:secret@mocks.acme.test  |
      | http://mocks.acme.test:9090/grpc     |
      | http://mocks.acme.test:9090?a=1      |

  @AC-02 @security
  Scenario: S7_Un texte d'un exemple ne sort jamais de la commande
    Given Microcks tient pour « FindRefund » les exemples :
      | exemple | demande                                            | réponse                 |
      | piégé   | {"id":"x'; echo INJECTED; echo '$(echo INJECTED)"} | {"refund_id":"REF-1"}   |
    When Karim ouvre la méthode « FindRefund »
    Then la commande de « piégé », lue par un shell, n'est qu'un grpcurl avec la même demande

  @AC-02
  Scenario Outline: S8_Quand le mock rend un autre exemple à la demande, la page le dit et ne donne pas de commande
    Given Microcks tient pour « <méthode> » les exemples :
      | exemple | demande    | réponse               |
      | premier | <premier>  | {"refund_id":"REF-1"} |
      | second  | <second>   | {"refund_id":"REF-2"} |
    When Karim ouvre la méthode « <méthode> »
    Then la page dit que le mock rend « premier » à la demande de « second »
    And elle ne donne aucune commande pour « second »

    Examples: le même premier exemple, deux demandes égales, une valeur par défaut que gRPC n'envoie pas, un nom que Microcks ne compare pas
      | méthode       | premier              | second                |
      | CreateRefund  | {"payment_id":"1"}   | {"payment_id":"2"}    |
      | FindRefund    | {"id":"1"}           | {"id":"1"}            |
      | FindRefund    | {"id":"1"}           | {"id":"2","page":0}   |
      | SearchRefunds | {"payment_id":"1"}   | {"payment_id":"2"}    |

  @AC-02 @edge
  Scenario: S9_Une méthode dont le mock ne distingue pas les demandes le dit
    When Karim ouvre la méthode « CreateRefund »
    Then la page dit que le mock rend toujours le même exemple
    And le mock rend « Remboursement total » à sa demande

  @AC-02 @error
  Scenario Outline: S10_Une demande ou une réponse hors du contrat ne donne pas de commande
    Given Microcks tient pour « FindRefund » les exemples :
      | exemple | demande   | réponse   |
      | faux    | <demande> | <réponse> |
    When Karim ouvre la méthode « FindRefund »
    Then la page dit que <constat> de « faux »
    And elle ne donne aucune commande pour « faux »

    Examples:
      | demande                  | réponse                         | constat                                       |
      | {"id":"1","motif":"x"}   | {"refund_id":"REF-1"}           | aucun client ne peut envoyer la demande       |
      | {"id":1}                 | {"refund_id":"REF-1"}           | aucun client ne peut envoyer la demande       |
      | pas du JSON              | {"refund_id":"REF-1"}           | aucun client ne peut envoyer la demande       |
      | {"id":"1"}               | {"reference":"REF-1"}           | le mock échoue à donner la réponse            |
      | {"id":"1"}               | {"status":"STATUS_LOST"}        | le mock échoue à donner la réponse            |
      | {"id":"1"}               |                                 | le mock échoue à donner la réponse            |

  @AC-01 @AC-02
  Scenario Outline: S11_Un exemple d'erreur dit l'erreur que le mock rend
    Given la réponse de « inconnu » de « FindRefund » a le statut <statut> dans Microcks
    When Karim ouvre la méthode « FindRefund »
    Then le mock rend « inconnu » à sa demande
    And la réponse de « inconnu » est <erreur>

    Examples: un statut HTTP n'est pas une erreur pour le mock gRPC de Microcks
      | statut | erreur               |
      | 5      | l'erreur NOT_FOUND   |
      | 16     | l'erreur UNAUTHENTICATED |
      | 99     | l'erreur UNKNOWN     |
      | 0      | sans erreur          |
      | 404    | sans erreur          |

  @AC-02 @edge
  Scenario Outline: S12_Ce que Foundry ne sait pas se dit, et l'essai reste possible
    Given <cas>
    When Karim ouvre la méthode « FindRefund »
    Then la page dit que Foundry ne sait pas ce que le mock rend à la demande de « terminé »
    And il peut copier la commande de « terminé »

    Examples:
      | cas                                                              |
      | l'équipe a écrit dans Microcks la règle de réponse de « FindRefund » |
      | la réponse de « terminé » porte une valeur que Microcks calcule  |
      | Microcks tient pour le service un contrat illisible              |

  @edge
  Scenario: S13_Un contrat illisible laisse les exemples que Microcks tient
    Given Microcks tient pour le service un contrat illisible
    When Karim ouvre la méthode « FindRefund »
    Then la page dit que le contrat est illisible
    And les 2 exemples restent lisibles

  @AC-01 @edge
  Scenario: S14_Une méthode sans exemple dit que le mock n'a rien à répondre
    When Karim ouvre la méthode « CancelRefund »
    Then la page dit que le mock n'a rien à répondre
    And l'appel à copier n'a pas de commande

  @AC-02 @edge
  Scenario: S15_L'exemple d'un flux se copie comme les autres, le mock n'en rendant qu'un message
    Given Microcks tient pour « WatchRefunds » les exemples :
      | exemple | demande        | réponse               |
      | suivi   | {"id":"REF-1"} | {"refund_id":"REF-1"} |
    When Karim ouvre la méthode « WatchRefunds »
    Then le mock rend « suivi » à sa demande

  @happy-path
  Scenario: S16_Karim ouvre dans Microcks l'exemple qu'il lit
    When Karim ouvre la méthode « FindRefund »
    Then depuis « terminé », « Ouvrir dans Microcks » mène à « https://mocks.acme.test/#/services/acme.refunds.v2.RefundService:v2?operation=FindRefund&exchange=termin%C3%A9 »

  @edge
  Scenario: S17_Un catalogue gardé avant cette lecture ne dit rien des exemples jusqu'à la passe suivante
    Given une passe faite avant que Foundry garde les exemples gRPC
    When Karim ouvre la méthode « FindRefund »
    Then la page montre la méthode, et dit que la prochaine passe lira ses exemples

  @edge
  Scenario Outline: S18_Trop d'exemples, ou un trop grand, sont écartés et comptés
    Given Microcks tient pour « FindRefund » <exemples>
    When Karim ouvre la méthode « FindRefund »
    Then il lit <montrés> exemples, et que <écartés> autres ne sont pas montrés

    Examples:
      | exemples                                      | montrés | écartés |
      | 51 exemples                                   | 50      | 1       |
      | un exemple de 500001 caractères, puis 1 petit | 1       | 1       |

  @edge
  Scenario: S19_Un Microcks qui ne répond plus garde les exemples de la dernière passe
    Given une passe a gardé les exemples, puis Microcks s'est arrêté
    When Karim ouvre la méthode « FindRefund »
    Then les 2 exemples restent lisibles

  @security
  Scenario: S20_Un partenaire et le public ne lisent ni un exemple ni l'adresse
    Given le service est public, et ouvert à Lumen Bank
    When Léa, de Lumen Bank, ouvre la méthode « FindRefund »
    Then elle est refusée
    And ni la page de Léa ni la page publique ne disent un exemple

  @security
  Scenario: S21_Un service privé ne montre pas ses exemples à une autre équipe
    Given le service est privé à payments-team
    When Karim ouvre la méthode « FindRefund »
    Then il lit que l'API est inconnue
