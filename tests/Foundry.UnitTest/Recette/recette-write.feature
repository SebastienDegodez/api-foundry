@recette-write
Feature: Karim n'écrit sur la recette que s'il le demande, par une option explicite

  Karim essaie les API au terminal, son agent aussi. Hors du mock, une opération qui écrit est refusée tant que la commande
  ne porte pas --allow-write, avant tout envoi (FR-506). Écrit toute opération que le contrat déclare autrement qu'en GET ou
  en HEAD, une recherche déclarée en POST comprise. L'option ne change rien sur le mock ni pour une lecture. Une écriture part
  une seule fois, et quand sa réponse manque, la CLI ne dit pas que rien n'a été fait. L'option, les messages et les codes de
  sortie sont prouvés par les tests d'intégration de la CLI.

  Background:
    Given acme-payments v2.3.0 de payments-team dans la vue interne du catalogue, avec son mock et sa recette « https://recette.acme-payments.example/v2 »
    And le secret d'accès de Karim « rct_9Xp2Lm7Q »

  @AC-02 @walking-skeleton @happy-path
  Scenario: S1_Avec --allow-write, l'écriture part vers la recette, une seule fois, avec le corps qu'aurait reçu le mock
    Given la recette répond 201 « {"refundId":"rf_9Pq4Lc","paymentId":"pay_7Hk2","amount":2500} »
    When Karim appelle « refunds.create » en recette avec « pay_7Hk2 --amount 2500 --currency EUR --reason CUSTOMER_REQUEST » et --allow-write
    Then la recette a reçu « POST https://recette.acme-payments.example/v2/payments/pay_7Hk2/refunds » avec « Authorization: Bearer rct_9Xp2Lm7Q »
    And avec le corps « {"amount":2500,"currency":"EUR","reason":"CUSTOMER_REQUEST"} »
    And il reçoit de la recette 201 « {"refundId":"rf_9Pq4Lc","paymentId":"pay_7Hk2","amount":2500} », un succès

  @AC-01 @error-case
  Scenario Outline: S2_Sans --allow-write, une écriture sur la recette est refusée avant tout envoi
    When Karim appelle « <opération> » en recette avec « <arguments> »
    Then l'appel en recette est refusé : « WriteOnRecetteRefused »
    And la recette n'a rien reçu

    Examples:
      | opération             | arguments                                                         |
      | refunds.create        | pay_7Hk2 --amount 2500 --currency EUR --reason CUSTOMER_REQUEST   |
      | paymentMethods.update | pm_1 --methodId pm_1 --kind CARD                                  |
      | paymentMethods.delete | pm_1                                                              |

  @AC-03 @happy-path
  Scenario: S3_Une lecture sur la recette part sans --allow-write
    Given la recette répond 200 « {"refundId":"ref_91Qz","amount":2500,"status":"ACCEPTED"} »
    When Karim appelle « refunds.get » en recette avec « ref_91Qz »
    Then il reçoit de la recette 200 « {"refundId":"ref_91Qz","amount":2500,"status":"ACCEPTED"} », un succès

  @AC-03 @edge-case
  Scenario Outline: S4_La méthode déclarée décide seule : tout sauf GET et HEAD écrit, une recherche en POST comprise
    Given le contrat déclare aussi « payments.search » en « <méthode> /payments/search »
    And la recette répond 200 « {} »
    When Karim appelle « payments.search » en recette
    Then <issue>

    Examples:
      | méthode | issue                                                    |
      | GET     | il reçoit de la recette 200 « {} », un succès            |
      | HEAD    | il reçoit de la recette 200 « {} », un succès            |
      | POST    | l'appel en recette est refusé : « WriteOnRecetteRefused » |
      | PUT     | l'appel en recette est refusé : « WriteOnRecetteRefused » |
      | PATCH   | l'appel en recette est refusé : « WriteOnRecetteRefused » |
      | DELETE  | l'appel en recette est refusé : « WriteOnRecetteRefused » |
      | OPTIONS | l'appel en recette est refusé : « WriteOnRecetteRefused » |

  @AC-04 @happy-path
  Scenario: S5_Sur le mock, l'écriture part sans --allow-write
    Given le mock répond 201 « {"refundId":"rf_7Hk2Qa","status":"ACCEPTED"} »
    When Karim appelle « refunds.create » sans donner de cible, avec « pay_7Hk2 --amount 2500 --currency EUR --reason CUSTOMER_REQUEST »
    Then il reçoit du mock 201 « {"refundId":"rf_7Hk2Qa","status":"ACCEPTED"} »
    And la recette n'a rien reçu

  @AC-02 @edge-case
  Scenario: S6_Sur une lecture, --allow-write est sans effet
    Given la recette répond 200 « {} »
    When Karim appelle « refunds.get » en recette avec « ref_91Qz » et --allow-write
    Then il reçoit de la recette 200 « {} », un succès

  @AC-01 @error-case
  Scenario: S7_L'option manquante est dite avant le secret, l'adresse et les arguments qui manquent aussi
    Given Karim n'a pas de secret d'accès
    And payments-team n'a pas déclaré de recette
    When Karim appelle « refunds.create » en recette avec « pay_7Hk2 »
    Then l'appel en recette est refusé : « WriteOnRecetteRefused »

  @AC-01 @error-case
  Scenario: S8_Une API sans propriétaire est dite avant l'option manquante
    Given acme-payments n'a plus de propriétaire, sa recette restant déclarée
    When Karim appelle « paymentMethods.delete » en recette avec « pm_1 »
    Then l'appel en recette est refusé : « ApiWithoutOwner »

  @AC-02 @error-case
  Scenario Outline: S9_--allow-write ne lève aucun autre refus
    Given <manque>
    When Karim appelle « paymentMethods.delete » en recette avec « pm_1 » et --allow-write
    Then l'appel en recette est refusé : « <refus> »
    And la recette n'a rien reçu

    Examples:
      | manque                                                                | refus                    |
      | Karim n'a pas de secret d'accès                                       | RecetteSecretRefused     |
      | payments-team n'a pas déclaré de recette                              | RecetteNotDeclared       |
      | le contrat déclare l'accès « http basic »                             | RecetteAccessUnsupported |
      | acme-payments n'a plus de propriétaire, sa recette restant déclarée   | ApiWithoutOwner          |
      | le catalogue que voit Karim tient aussi « acme.payments »             | RecetteSecretShared      |

  @AC-02 @happy-path
  Scenario Outline: S10_Une écriture réussie sans corps est un succès
    Given la recette répond <statut> sans corps
    When Karim appelle « <opération> » en recette avec « <arguments> » et --allow-write
    Then il reçoit de la recette <statut> sans corps, un succès

    Examples:
      | statut | opération             | arguments                                                       |
      | 201    | refunds.create        | pay_7Hk2 --amount 2500 --currency EUR --reason CUSTOMER_REQUEST |
      | 204    | paymentMethods.delete | pm_1                                                            |

  @AC-02 @error-case
  Scenario: S11_L'erreur déclarée d'une écriture est rapportée, sans ce qui répète le secret
    Given la recette répond 422 « {"code":"AMOUNT_EXCEEDS_PAYMENT","message":"par rct_9Xp2Lm7Q"} »
    When Karim appelle « refunds.create » en recette avec « pay_7Hk2 --amount 90000 --currency EUR --reason CUSTOMER_REQUEST » et --allow-write
    Then l'erreur de la recette se lit « AMOUNT_EXCEEDS_PAYMENT » et « *** »

  @AC-02 @error-case
  Scenario Outline: S12_Une écriture partie et restée sans réponse entière est dite peut-être faite, et n'est pas renvoyée
    Given la recette ne donne pas de réponse : « <cause> »
    When Karim appelle « paymentMethods.delete » en recette avec « pm_1 » et --allow-write
    Then l'appel en recette est refusé : « <issue> », cause « <cause> »
    And la recette a été appelée une seule fois

    Examples:
      | cause       | issue                   |
      | TooSlow     | RecetteWriteUnconfirmed |
      | Interrupted | RecetteWriteUnconfirmed |
      | TooLarge    | RecetteWriteUnconfirmed |
      | NoAnswer    | RecetteUnreachable      |
      | Untrusted   | RecetteUnreachable      |

  @AC-03 @error-case
  Scenario: S13_Une lecture sans réponse n'a rien pu écrire
    Given la recette ne donne pas de réponse : « TooSlow »
    When Karim appelle « refunds.get » en recette avec « ref_91Qz »
    Then l'appel en recette est refusé : « RecetteUnreachable », cause « TooSlow »

  @AC-02 @error-case
  Scenario: S14_Un argument que l'adresse ne prend pas est refusé, --allow-write compris
    When Karim appelle « paymentMethods.delete » en recette avec « .. » et --allow-write
    Then l'appel en recette est refusé : « CallArgumentRefused »
    And la recette n'a rien reçu

  @AC-02 @error-case
  Scenario: S15_Une écriture partie, puis interrompue par Karim, est dite peut-être faite
    Given Karim interrompt la commande pendant que la recette traite l'appel
    When Karim appelle « paymentMethods.delete » en recette avec « pm_1 » et --allow-write
    Then l'appel en recette est refusé : « RecetteWriteUnconfirmed », cause « Stopped »
    And la recette a été appelée une seule fois

  @AC-03 @edge-case
  Scenario: S16_Une lecture interrompue par Karim s'arrête sans rien dire : elle n'a rien pu écrire
    Given Karim interrompt la commande pendant que la recette traite l'appel
    When Karim appelle « refunds.get » en recette avec « ref_91Qz »
    Then l'appel en recette s'arrête, sans autre refus
