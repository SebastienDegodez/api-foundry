@field-divergences
Feature: Voir les écarts au niveau du champ

  Inès, propriétaire du contrat Order API, voit chaque écart entre son contrat et le trafic au niveau du champ, classé
  cassant ou non par la règle du catalogue qui l'a trouvé, avec la proportion d'appels concernés et des traces de preuve,
  afin de savoir précisément ce qui diverge, à quel point et avec quelles preuves, avant de trancher (E2.9, E2.11).
  Foundry ne rend ni score ni verdict (principe 7) et ne signale jamais absente une opération qu'aucun appel n'a atteinte
  (E2.10). La lecture du trace_id d'un export OTLP réel et des en-têtes qu'un contrat réel déclare est prouvée par les
  tests de foundry-infrastructure et de foundry-app.

  Background:
    Given Order API 1.3, importée dans Microcks sans dépôt, donc commune, dont « POST /orders » exige « customer » avec « customer.id » et « customer.email », borne « total » entre 0 et 100000 et répond 201 avec « status » parmi PENDING et PAID, et dont « GET /orders/{orderId} » lit une commande
    And le flux « orders-svc » rattaché à Order API 1.3 par le label foundry-service-name de son APIMetadata

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Un champ obligatoire absent dans 37 appels sur 40 est un écart cassant, avec ses traces de preuve
    When le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 37 sans « customer.email », chacune dans sa trace
    And Inès ouvre les écarts de payments-team
    Then « POST /orders » d'Order API 1.3 diverge de façon cassante sur 40 appels observés
    And l'écart « request · customer.email » est « required-field-absent », cassant, de niveau erreur, dans 37 appels sur 40
    And il cite en preuve les traces des 3 premières créations sans « customer.email », et 34 autres
    And le contrat y déclare « customer.email » obligatoire, de type « string » au format « email »

  @AC-02 @happy-path
  Scenario: S2_Une valeur hors enum est nommée avec son nombre d'appels et le niveau de sa règle
    When le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 12 répondues avec le statut « SHIPPED »
    And Inès ouvre les écarts de payments-team
    Then l'écart « 201 · status » est « value-outside-enum », cassant, de niveau erreur, dans 12 appels sur 40
    And il nomme la valeur « "SHIPPED" » dans 12 appels
    And le contrat y déclare « status » parmi « "PENDING" » et « "PAID" »

  @AC-02 @rules
  Scenario: S3_Le catalogue des règles d'écarts a trois niveaux
    When Inès ouvre les écarts de payments-team
    Then les écarts sont classés par « diff.classifier v1 » selon le catalogue :
      | règle                        | impact       | niveau  |
      | required-field-absent        | breaking     | error   |
      | value-outside-type           | breaking     | error   |
      | value-outside-enum           | breaking     | error   |
      | value-outside-bounds         | breaking     | error   |
      | status-not-declared          | non-breaking | warning |
      | header-not-declared          | non-breaking | info    |
      | field-not-declared           | non-breaking | info    |

  @AC-03 @happy-path
  Scenario: S4_Un en-tête non déclaré est non cassant et une opération jamais appelée n'est pas signalée absente
    When le Collector de payments-team exporte 40 créations de commande de « orders-svc », toutes répondues avec l'en-tête « x-request-id »
    And Inès ouvre les écarts de payments-team
    Then l'écart « 201 · header x-request-id » est « header-not-declared », non cassant, de niveau info, dans 40 appels sur 40
    And « POST /orders » d'Order API 1.3 diverge de façon non cassante sur 40 appels observés
    And « GET /orders/{orderId} » d'Order API 1.3 n'apparaît pas dans les écarts

  @AC-03 @rules
  Scenario: S5_Ce que le contrat ne déclare pas est non cassant, ce qu'il n'admet pas est cassant
    When le Collector de payments-team exporte une création de commande de « orders-svc » sur « /orders?dryRun=true », dont « customer.id » est le nombre 42 et qui envoie « customer.vip », répondue 202
    And le Collector de payments-team exporte une création de commande de « orders-svc » dont « total » vaut -5, répondue 201
    And Inès ouvre les écarts de payments-team
    Then les écarts de « POST /orders » d'Order API 1.3 sont, dans l'ordre :
      | écart                  | règle                        | impact       | niveau  | appels |
      | 202                    | status-not-declared          | non-breaking | warning | 1 / 2  |
      | request · customer.id  | value-outside-type           | breaking     | error   | 1 / 2  |
      | request · customer.vip | field-not-declared           | non-breaking | info    | 1 / 2  |
      | request · total        | value-outside-bounds         | breaking     | error   | 1 / 2  |

  @isolation
  Scenario: S6_Les écarts d'une API d'une autre équipe ne sont jamais montrés
    Given Shop API 1.0, dont « POST /baskets » répond 201, importée dans Microcks depuis le dépôt shop/shop-api que l'administrateur lie à shop-team
    When le Collector de payments-team exporte 3 créations de panier de « basket-svc » répondues avec l'en-tête « x-basket-id »
    And Inès ouvre les écarts de payments-team
    Then aucun écart de Shop API 1.0 n'apparaît
    And les écarts de shop-team sont vides

  @security
  Scenario: S7_Une valeur masquée, un secret ou une valeur trop longue est comptée sans jamais être montrée
    When le Collector de payments-team exporte 3 créations de commande de « orders-svc », répondues avec les statuts « *** », « ghp_0123456789abcdefghijABCDEFGHIJ012345 » et une valeur de 80 caractères
    And Inès ouvre les écarts de payments-team
    Then l'écart « 201 · status » est « value-outside-enum », cassant, de niveau erreur, dans 3 appels sur 3
    And il ne nomme aucune valeur et en retient 3

  @robustness
  Scenario: S8_Un échange hostile ne fait jamais échouer la liste des écarts
    When le Collector de payments-team exporte 4 créations de commande de « orders-svc » : un corps JSON tronqué, un « total » qui vaut 1e9999999999, un corps de plus de 1 Mio et une création normale
    And Inès ouvre les écarts de payments-team
    Then « POST /orders » d'Order API 1.3 compte 4 appels observés, dont 2 non lus
    And l'écart « request · total » est « value-outside-bounds », cassant, de niveau erreur, dans 1 appels sur 2

  @bounds
  Scenario: S9_Au-delà de 50 écarts pour une opération, les suivants sont comptés
    When le Collector de payments-team exporte une création de commande de « orders-svc » dont « customer » porte 60 propriétés non déclarées
    And Inès ouvre les écarts de payments-team
    Then « POST /orders » d'Order API 1.3 liste 50 écarts « field-not-declared » et en compte 10 autres

  @AC-01 @rules
  Scenario: S10_Un flux non rattaché n'est comparé à aucun contrat, même quand il en emprunte les chemins
    When le Collector de payments-team exporte 40 créations de commande de « checkout-svc », dont 12 répondues avec le statut « SHIPPED »
    And Inès ouvre les écarts de payments-team
    Then aucun écart d'Order API 1.3 n'apparaît

  @AC-03 @rules
  Scenario: S11_Un objet libre, sans propriété déclarée, admet tout objet reçu
    Given Order API 1.3 déclare aussi dans « POST /orders » « metadata », un objet libre sans propriété déclarée, et « discount », au minimum 0 sans maximum
    When le Collector de payments-team exporte une création de commande de « orders-svc » dont « metadata » porte « source » et « channel », répondue 201
    And Inès ouvre les écarts de payments-team
    Then aucun écart n'est signalé sur « request · metadata »

  @AC-03 @rules
  Scenario: S12_Une borne déclarée seule s'applique : une valeur sous le seul minimum est cassante
    Given Order API 1.3 déclare aussi dans « POST /orders » « metadata », un objet libre sans propriété déclarée, et « discount », au minimum 0 sans maximum
    When le Collector de payments-team exporte une création de commande de « orders-svc » dont « discount » vaut -1, répondue 201
    And Inès ouvre les écarts de payments-team
    Then l'écart « request · discount » est « value-outside-bounds », cassant, de niveau erreur, dans 1 appel sur 1

  @AC-03 @rules
  Scenario Outline: S13_Un en-tête que HTTP envoie de lui-même n'est jamais un écart, même quand le contrat ne le déclare pas
    When le Collector de payments-team exporte 40 créations de commande de « orders-svc », toutes répondues avec l'en-tête « <en-tête> »
    And Inès ouvre les écarts de payments-team
    Then « POST /orders » d'Order API 1.3 ne diverge pas

    Examples:
      | en-tête                   |
      | content-type              |
      | content-length            |
      | content-encoding          |
      | content-language          |
      | content-location          |
      | content-range             |
      | content-disposition       |
      | date                      |
      | server                    |
      | connection                |
      | keep-alive                |
      | transfer-encoding         |
      | trailer                   |
      | upgrade                   |
      | vary                      |
      | cache-control             |
      | pragma                    |
      | etag                      |
      | last-modified             |
      | expires                   |
      | age                       |
      | location                  |
      | via                       |
      | alt-svc                   |
      | accept-ranges             |
      | allow                     |
      | retry-after               |
      | set-cookie                |
      | strict-transport-security |
      | x-content-type-options    |
      | x-frame-options           |
      | x-xss-protection          |
      | referrer-policy           |
      | content-security-policy   |
      | permissions-policy        |
      | www-authenticate          |
      | proxy-authenticate        |
      | timing-allow-origin       |
      | report-to                 |
      | nel                       |
      | server-timing             |

  @hostile
  Scenario: S14_Un contrat que Foundry ne lit pas comme REST est laissé de côté, les écarts des autres restent comptés
    Given Events API 1.0, importée dans Microcks, que Foundry ne lit pas comme un contrat REST
    When le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 12 répondues avec le statut « SHIPPED »
    And Inès ouvre les écarts de payments-team
    Then l'écart « 201 · status » est « value-outside-enum », cassant, de niveau erreur, dans 12 appels sur 40

  @robustness
  Scenario: S15_Un appel dont le corps se révèle illisible en cours de lecture ne compte que comme non lu
    When le Collector de payments-team exporte 2 créations de commande de « orders-svc » dont « total » vaut -5, la seconde avec un « customer » qui n'est pas un objet JSON valide
    And Inès ouvre les écarts de payments-team
    Then « POST /orders » d'Order API 1.3 compte 2 appels observés, dont 1 non lus
    And l'écart « request · total » est « value-outside-bounds », cassant, de niveau erreur, dans 1 appels sur 1

  @AC-03 @rules
  Scenario: S16_Un objet fermé par additionalProperties: false, sans propriété déclarée, signale chaque champ reçu
    Given Order API 1.3 déclare aussi dans « POST /orders » « metadata », un objet fermé par additionalProperties: false sans propriété déclarée, et « discount », au minimum 0 sans maximum
    When le Collector de payments-team exporte une création de commande de « orders-svc » dont « metadata » porte « source » et « channel », répondue 201
    And Inès ouvre les écarts de payments-team
    Then les écarts de « POST /orders » d'Order API 1.3 sont, dans l'ordre :
      | écart                      | règle              | impact       | niveau | appels |
      | request · metadata.source  | field-not-declared | non-breaking | info   | 1 / 1  |
      | request · metadata.channel | field-not-declared | non-breaking | info   | 1 / 1  |

  @AC-03 @rules
  Scenario: S17_Un objet fermé par additionalProperties: false signale les seuls champs reçus qu'il ne déclare pas
    Given Order API 1.3 déclare aussi dans « POST /orders » « metadata », un objet fermé par additionalProperties: false qui déclare « source », et « discount », au minimum 0 sans maximum
    When le Collector de payments-team exporte une création de commande de « orders-svc » dont « metadata » porte « source » et « channel », répondue 201
    And Inès ouvre les écarts de payments-team
    Then les écarts de « POST /orders » d'Order API 1.3 sont, dans l'ordre :
      | écart                      | règle              | impact       | niveau | appels |
      | request · metadata.channel | field-not-declared | non-breaking | info   | 1 / 1  |

  @AC-03 @rules
  Scenario: S18_Un objet ouvert par additionalProperties: true admet les champs qu'il ne déclare pas, même s'il déclare des propriétés
    Given Order API 1.3 déclare aussi dans « POST /orders » « metadata », un objet ouvert par additionalProperties: true qui déclare « source », et « discount », au minimum 0 sans maximum
    When le Collector de payments-team exporte une création de commande de « orders-svc » dont « metadata » porte « source » et « channel », répondue 201
    And Inès ouvre les écarts de payments-team
    Then « POST /orders » d'Order API 1.3 ne diverge pas

  @hostile
  Scenario: S19_Un contrat dont la comparaison échoue est absent de la liste des écarts, les autres y figurent
    Given Legacy API 1.0, importée dans Microcks, dont l'opération « legacy » n'a ni méthode ni chemin, rattachée au flux « legacy-svc »
    When le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 12 répondues avec le statut « SHIPPED »
    And le Collector de payments-team exporte 2 appels « GET /legacy » du flux « legacy-svc »
    And Inès ouvre les écarts de payments-team
    Then l'écart « 201 · status » est « value-outside-enum », cassant, de niveau erreur, dans 12 appels sur 40
    And aucun écart de Legacy API 1.0 n'apparaît

  @AC-02 @bounds
  Scenario: S20_Au-delà de 5 valeurs distinctes hors enum, les appels des valeurs suivantes sont comptés comme autres
    When le Collector de payments-team exporte 7 créations de commande de « orders-svc », répondues tour à tour avec les statuts « S1 », « S2 », « S3 », « S4 », « S5 », « S6 », « S7 »
    And Inès ouvre les écarts de payments-team
    Then l'écart « 201 · status » est « value-outside-enum », cassant, de niveau erreur, dans 7 appels sur 7
    And il nomme les valeurs « "S1" », « "S2" », « "S3" », « "S4" », « "S5" », chacune dans 1 appel, et compte 2 appels d'autres valeurs
