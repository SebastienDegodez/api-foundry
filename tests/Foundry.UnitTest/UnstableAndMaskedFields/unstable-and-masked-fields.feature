@unstable-and-masked-fields
Feature: Rendre les champs instables et masqués exploitables

  Claire, QA de l'équipe paiements, veut des exemples tirés du trafic que Microcks rejoue sans données figées ni
  données masquées illisibles. Un champ de réponse qui change à chaque appel d'un même cas, une date, un UUID ou un
  nonce, devient une expression dynamique Microcks : Foundry écrit l'expression, Microcks sert la valeur (E2.14).
  Une valeur que l'émetteur a masquée reçoit la valeur que la chaîne du §9 donne à ce champ, le dictionnaire de
  l'équipe puis les générateurs generators.format v1 tirés de sa graine ; sans format ni dictionnaire, le champ est
  signalé à compléter et rien n'est inventé (E2.15). L'import du fichier produit dans Microcks, qui évalue les
  expressions, est prouvé par les tests de foundry-app.

  Background:
    Given payments-team a la graine 4211
    And Payments API 1.0, commune, dont « GET /payments/{id} » répond 200 un paiement (id, status PENDING ou PAID, createdAt date-time, requestId uuid) et « POST /payments » reçoit un client (customer.email au format email, customer.name) et un iban, et répond 201

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Claire obtient un createdAt et un requestId dynamiques pour 40 lectures d'un paiement qui les renouvellent à chaque appel
    Given payments-team a observé 40 lectures « GET /payments/P-1 » répondant 200 le status « PAID », chacune avec un createdAt et un requestId nouveaux
    When Claire demande les exemples de Payments API 1.0 depuis le trafic
    Then l'exemple proposé de « GET /payments/{id} » répond :
      | champ     | valeur                              | origine             |
      | id        | P-1                                 | traffic             |
      | status    | PAID                                | traffic             |
      | createdAt | {{ now(yyyy-MM-dd'T'HH:mm:ssXXX) }} | microcks expression |
      | requestId | {{ uuid() }}                        | microcks expression |

  @AC-02 @happy-path
  Scenario: S2_Claire garde le status et le createdAt observés quand ils sont identiques sur les 40 appels du cas
    Given payments-team a observé 40 lectures « GET /payments/P-1 » répondant 200 le status « PAID », chacune avec le createdAt « 2026-12-04T09:30:00Z » et un requestId nouveau
    When Claire demande les exemples de Payments API 1.0 depuis le trafic
    Then l'exemple proposé de « GET /payments/{id} » répond :
      | champ     | valeur               | origine             |
      | id        | P-1                  | traffic             |
      | status    | PAID                 | traffic             |
      | createdAt | 2026-12-04T09:30:00Z | traffic             |
      | requestId | {{ uuid() }}         | microcks expression |

  @AC-03 @happy-path
  Scenario: S3_Claire obtient un email example.com et un IBAN à clé valide à la place de l'email et de l'IBAN reçus masqués
    Given payments-team a observé 40 créations « POST /payments » répondant 201, dont le corps envoie « customer.email » « *** », « customer.name » « Léa Durand » et « iban » « REDACTED »
    When Claire demande les exemples de Payments API 1.0 depuis le trafic
    Then dans l'exemple proposé de « POST /payments », « customer.email » est une adresse du domaine example.com
    And dans l'exemple proposé de « POST /payments », « iban » est un IBAN dont la clé de contrôle mod 97 est valide
    And l'origine de « customer.email » et de « iban » est « generators.format v1 »
    And aucun champ de l'exemple proposé de « POST /payments » n'est signalé à compléter

  @AC-04 @edge-case
  Scenario: S4_Claire voit signalé à compléter le nom reçu masqué sur 40 appels, sans format ni dictionnaire pour le remplacer
    Given payments-team a observé 40 créations « POST /payments » répondant 201, dont le corps envoie « customer.email » « lea.durand@example.com », « customer.name » « *** » et « iban » « FR76 3000 6000 0112 3456 7890 189 »
    When Claire demande les exemples de Payments API 1.0 depuis le trafic
    Then dans l'exemple proposé de « POST /payments », 1 champ est signalé à compléter : « request.body.customer.name »
    And dans l'exemple proposé de « POST /payments », « customer.name » garde la valeur reçue « *** »

  @AC-04 @happy-path
  Scenario: S5_Claire obtient un nom du dictionnaire de son équipe à la place du nom reçu masqué
    Given le dictionnaire « customer-names.csv » de payments-team donne « Léa Durand » et « Hugo Martin » pour « name »
    And payments-team a observé 40 créations « POST /payments » répondant 201, dont le corps envoie « customer.email » « lea.durand@example.com », « customer.name » « *** » et « iban » « FR76 3000 6000 0112 3456 7890 189 »
    When Claire demande les exemples de Payments API 1.0 depuis le trafic
    Then dans l'exemple proposé de « POST /payments », « customer.name » vaut « Léa Durand » ou « Hugo Martin », d'origine « dictionary customer-names.csv »
    And aucun champ de l'exemple proposé de « POST /payments » n'est signalé à compléter

  @AC-04 @edge-case
  Scenario: S6_Claire reçoit la proposition sans graine, l'email reçu masqué gardé et signalé à compléter
    Given payments-team n'a pas de graine
    And payments-team a observé 40 créations « POST /payments » répondant 201, dont le corps envoie « customer.email » « *** », « customer.name » « Léa Durand » et « iban » « FR76 3000 6000 0112 3456 7890 189 »
    When Claire demande les exemples de Payments API 1.0 depuis le trafic
    Then dans l'exemple proposé de « POST /payments », 1 champ est signalé à compléter : « request.body.customer.email »
    And dans l'exemple proposé de « POST /payments », « customer.email » garde la valeur reçue « *** »
    And la proposition indique qu'il manque une graine pour remplacer les valeurs masquées

  @AC-01 @edge-case
  Scenario Outline: S7_Claire voit signalé, et gardé tel quel, tout texte reçu contenant « {{ » que Microcks lirait comme une expression, quel que soit le nom de son champ
    Given payments-team a observé 40 lectures « GET /payments/P-1 » répondant 200, dont le corps porte « <champ> » qui vaut « Bonjour {{ client }} »
    When Claire demande les exemples de Payments API 1.0 depuis le trafic
    Then dans l'exemple proposé de « GET /payments/{id} », seul « <champ> » est signalé comme expression observée et garde la valeur reçue « Bonjour {{ client }} »

    Examples:
      | champ         |
      | note          |
      | meta.note     |
      | note "client" |
      | C:\\notes     |

  @AC-01 @edge-case
  Scenario Outline: S8_Claire garde le requestId observé dont les chiffres hexadécimaux ne sont pas ASCII, qui ne se lit pas comme un UUID
    Given payments-team a observé 40 lectures « GET /payments/P-1 » répondant 200 le status « PAID » et le createdAt « 2026-12-04T09:30:00Z », dont le requestId vaut tour à tour « <premier> » et « <second> »
    When Claire demande les exemples de Payments API 1.0 depuis le trafic
    Then l'exemple proposé de « GET /payments/{id} » répond :
      | champ     | valeur               | origine |
      | id        | P-1                  | traffic |
      | status    | PAID                 | traffic |
      | createdAt | 2026-12-04T09:30:00Z | traffic |
      | requestId | <premier>            | traffic |

    Examples:
      | premier                              | second                               |
      | 3f6c2ａ9e-1b7d-4c2e-9ａ41-0d5b8e7f1c23 | 8ａb99dbf-c8d8-4ff0-ａa9e-18b0259449b7 |
      | ３f6c2a9e-1b7d-4c2e-9a41-0d5b8e7f1c23 | ８ab99dbf-c8d8-4ff0-aa9e-18b0259449b7 |
