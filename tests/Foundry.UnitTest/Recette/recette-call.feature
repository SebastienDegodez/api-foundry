@recette-call
Feature: Karim vise la recette de l'API par une option explicite, jamais la production

  Karim a validé son appel sur le mock. Avec --target recette, la CLI appelle l'adresse que l'équipe propriétaire a
  déclarée dans le catalogue, avec le secret d'accès de Karim, envoyé comme le contrat le demande (FR-502, NFR-04). Seule
  une lecture part. Rien n'est envoyé quand l'adresse, le secret ou la façon de l'envoyer manque. Ce qui répète un morceau
  du secret dans une réponse est remplacé par une marque, et une réponse qu'on ne sait pas relire en entier n'est pas montrée. L'option, la variable d'environnement, les sorties et les codes de sortie sont
  prouvés par les tests d'intégration de la CLI.

  Background:
    Given acme-payments v2.3.0 de payments-team dans la vue interne du catalogue, avec son mock et sa recette « https://recette.acme-payments.example/v2 »
    And le secret d'accès de Karim « rct_9Xp2Lm7Q »

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_L'appel part vers la recette déclarée avec le secret, là où le contrat le demande
    Given la recette répond 200 « {"refundId":"rf_7Hk2Qa","status":"ACCEPTED"} »
    When Karim appelle « refunds.get » en recette avec « rf_7Hk2Qa »
    Then la recette a reçu « GET https://recette.acme-payments.example/v2/refunds/rf_7Hk2Qa » avec « Authorization: Bearer rct_9Xp2Lm7Q »
    And il reçoit de la recette 200 « {"refundId":"rf_7Hk2Qa","status":"ACCEPTED"} », un succès

  @AC-01 @happy-path
  Scenario Outline: S2_Le secret est envoyé comme le contrat le déclare
    Given le contrat déclare l'accès « <accès> »
    And la recette répond 200 « {} »
    When Karim appelle « refunds.get » en recette avec « rf_7Hk2Qa »
    Then la recette a reçu « GET https://recette.acme-payments.example/v2/refunds/rf_7Hk2Qa » avec « <en-tête> »

    Examples:
      | accès                                          | en-tête                             |
      | http bearer                                    | Authorization: Bearer rct_9Xp2Lm7Q  |
      | HTTP Bearer                                    | Authorization: Bearer rct_9Xp2Lm7Q  |
      | oauth2                                         | Authorization: Bearer rct_9Xp2Lm7Q  |
      | openIdConnect                                  | Authorization: Bearer rct_9Xp2Lm7Q  |
      | apiKey header X-Api-Key                        | X-Api-Key: rct_9Xp2Lm7Q             |
      | apiKey header Authorization                    | Authorization: rct_9Xp2Lm7Q         |
      | apiKey query cle ; apiKey header X-Api-Key     | X-Api-Key: rct_9Xp2Lm7Q             |

  @AC-01 @error-case
  Scenario Outline: S3_Un accès que la CLI ne sait pas donner est refusé avant tout envoi
    Given le contrat déclare l'accès « <accès> »
    When Karim appelle « refunds.get » en recette avec « rf_7Hk2Qa »
    Then l'appel en recette est refusé : « RecetteAccessUnsupported »
    And la recette n'a rien reçu

    Examples:
      | accès                                   |
      | aucun                                   |
      | http basic                              |
      | apiKey query cle                        |
      | apiKey cookie session                   |
      | apiKey header Host                      |
      | apiKey header User-Agent                |
      | apiKey header Proxy-Authorization       |
      | apiKey header Last-Modified             |
      | apiKey header X Api                     |
      | mutualTLS                               |
      | http bearer + apiKey header X-Api-Key   |

  @AC-01 @error-case
  Scenario: S4_Sans adresse déclarée, rien n'est envoyé
    Given payments-team n'a pas déclaré de recette
    When Karim appelle « refunds.get » en recette avec « rf_7Hk2Qa »
    Then l'appel en recette est refusé : « RecetteNotDeclared »
    And la recette n'a rien reçu

  @AC-01 @error-case
  Scenario: S5_Tant que le catalogue ne sait pas comment le contrat donne l'accès, rien n'est envoyé
    Given le catalogue n'a pas encore lu l'accès du contrat
    When Karim appelle « refunds.get » en recette avec « rf_7Hk2Qa »
    Then l'appel en recette est refusé : « RecetteAccessUnknown »
    And la recette n'a rien reçu

  @AC-01 @error-case
  Scenario Outline: S6_Une écriture sur la recette est refusée avant tout envoi
    When Karim appelle « <opération> » en recette avec « <arguments> »
    Then l'appel en recette est refusé : « WriteOnRecetteRefused »
    And la recette n'a rien reçu

    Examples:
      | opération             | arguments                                                           |
      | refunds.create        | pay_31Fz9c --amount 2500 --currency EUR --reason CUSTOMER_REQUEST   |
      | paymentMethods.update | pm_1 --methodId pm_1 --kind CARD                                    |
      | paymentMethods.delete | pm_1                                                                |

  @AC-01 @error-case
  Scenario: S7_Une API sans propriétaire n'est pas appelée en recette
    Given acme-payments n'a plus de propriétaire, sa recette restant déclarée
    When Karim appelle « refunds.get » en recette avec « rf_7Hk2Qa »
    Then l'appel en recette est refusé : « ApiWithoutOwner »
    And la recette n'a rien reçu

  @AC-01 @error-case
  Scenario: S8_Une valeur qui ferait sortir de l'adresse déclarée n'est pas envoyée
    When Karim appelle « refunds.get » en recette avec « .. »
    Then l'appel en recette est refusé : « CallArgumentRefused »
    And la recette n'a rien reçu

  @AC-04 @error-case
  Scenario: S9_Une erreur déclarée venue de la recette est rapportée
    Given la recette répond 404 « {"error":"aucun remboursement de cet identifiant"} »
    When Karim appelle « refunds.get » en recette avec « rf_inconnu »
    Then il reçoit de la recette 404 « {"error":"aucun remboursement de cet identifiant"} », une erreur déclarée

  @AC-05 @error-case
  Scenario Outline: S10_Un accès refusé par la recette est dit
    Given la recette répond <statut> « {"error":"no"} »
    When Karim appelle « refunds.get » en recette avec « rf_7Hk2Qa »
    Then la CLI peut dire que la recette a refusé l'accès

    Examples:
      | statut |
      | 401    |
      | 403    |

  @AC-03 @AC-04 @AC-05 @edge-case
  Scenario Outline: S11_Dans une réponse en JSON, seul ce qui répète un morceau du secret est remplacé par une marque
    Given la recette répond <statut> « <corps> »
    When Karim appelle « refunds.get » en recette avec « rf_7Hk2Qa »
    Then il lit de la recette <statut> « <montré> », et des valeurs sont dites non montrées

    Examples:
      | statut | corps                                                | montré                               |
      | 200    | {"refundId":"rf_1","sent":"Bearer rct_9Xp2Lm7Q"}     | {"refundId":"rf_1","sent":"***"}     |
      | 200    | {"at":"\u0072ct\u005f","n":1.50,"ok":true}           | {"at":"***","n":1.50,"ok":true}      |
      | 200    | {"9Xp2":1,"b":{"xrct_":[2]},"Lm7Q":"é"}              | {"***":1,"b":{"***":[2]},"*** 2":"é"} |
      | 401    | [{"a":["Lm7Q","m"]},null]                            | [{"a":["***","m"]},null]             |
      | 200    | "rct_"                                               | "***"                                |

  @AC-04 @edge-case
  Scenario: S13_Le code d'une erreur déclarée qui répète un morceau du secret est remplacé, pas son message
    Given la recette répond 404 « {"code":"rct_","message":"m"} »
    When Karim appelle « refunds.get » en recette avec « rf_7Hk2Qa »
    Then l'erreur de la recette se lit « *** » et « m »

  @AC-03 @AC-05 @edge-case
  Scenario Outline: S14_Une réponse qui n'est pas du JSON et répète un morceau du secret n'est pas montrée
    Given la recette répond <statut> « <corps> »
    When Karim appelle « refunds.get » en recette avec « rf_7Hk2Qa »
    Then la réponse <statut> de la recette est dite sans son contenu : « AnswerWithheld »

    Examples:
      | statut | corps                      |
      | 401    | clé Lm7Q inconnue          |
      | 200    | {"at":"rct_"               |

  @AC-03 @AC-04 @edge-case
  Scenario Outline: S15_Une réponse qu'on ne sait pas décoder en entier n'est pas montrée, son secret pouvant y être échappé
    Given la recette répond <statut> « <corps> »
    When Karim appelle « refunds.get » en recette avec « rf_7Hk2Qa »
    Then la réponse <statut> de la recette est dite sans son contenu : « AnswerUnchecked »

    Examples:
      | statut | corps                                                   |
      | 404    | {"x":"\ud800","message":"\u0072\u0063\u0074\u005f"}     |
      | 404    | {"\ud800":1,"message":"\u0072\u0063\u0074\u005f"}       |
      | 200    | {"at":"\u0072\u0063\u0074\u005f",}                      |
      | 200    | f({"at":"\u0072\u0063\u0074\u005f"})                    |

  @AC-03 @edge-case
  Scenario: S16_Un type de contenu qui répète un morceau du secret est remplacé seul
    Given la recette répond 200 « {"refundId":"rf_1"} » de type « text/rct_9Xp2Lm7Q »
    When Karim appelle « refunds.get » en recette avec « rf_7Hk2Qa »
    Then il lit de la recette 200 « {"refundId":"rf_1"} » de type « *** », et le type est dit non montré

  @AC-01 @error-case
  Scenario Outline: S17_Deux API qui liraient leur secret dans la même variable ne sont pas appelées
    Given le catalogue que voit Karim tient aussi « <autre> »
    When Karim appelle « refunds.get » en recette avec « rf_7Hk2Qa »
    Then l'appel en recette est refusé : « RecetteSecretShared »
    And le refus nomme « acme-payments » et « <autre> », et la variable « FOUNDRY_RECETTE_SECRET_ACME_PAYMENTS »
    And la recette n'a rien reçu

    Examples:
      | autre         |
      | acme.payments |
      | Acme-Payments |
      | acmeépayments |

  @AC-01 @edge-case
  Scenario: S18_Une API dont le nom donne une autre variable ne gêne pas l'appel
    Given le catalogue que voit Karim tient aussi « acme-payments-v2 »
    And la recette répond 200 « {} »
    When Karim appelle « refunds.get » en recette avec « rf_7Hk2Qa »
    Then il reçoit de la recette 200 « {} », un succès

  @AC-03 @edge-case
  Scenario: S12_Une réponse qui n'en répète que trois caractères de suite est montrée
    Given la recette répond 200 « {"refundId":"rct","status":"9Xp Lm7"} »
    When Karim appelle « refunds.get » en recette avec « rf_7Hk2Qa »
    Then il reçoit de la recette 200 « {"refundId":"rct","status":"9Xp Lm7"} », un succès
