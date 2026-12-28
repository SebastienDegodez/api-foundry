@own-values-trial
Feature: Karim essaie une opération sur son mock avec ses propres valeurs

  Karim part d'un exemple relu, change des valeurs de la requête et l'envoie au mock, pour voir comment l'API répond à son
  propre cas avant d'écrire du code (P1.5). Il change les valeurs du chemin, de la recherche et du corps ; jamais les
  en-têtes, l'opération ni l'adresse du mock. Foundry montre la réponse du mock telle quelle, et ne garde rien de ce que
  Karim a écrit.

  Background:
    Given l'opération « POST /payments/{paymentId}/refunds » d'acme-payments, dont le contrat déclare la recherche « mode, lang »
    And son exemple relu « remboursement-nominal » :
      | chemin                      | recherche | corps                           |
      | /payments/pay_31Fz9c/refunds | mode=full | {"amount":4990,"currency":"EUR"} |

  @AC-01 @AC-04 @walking-skeleton
  Scenario: S1_Une valeur changée part vers le mock, dont la réponse est montrée telle quelle
    Given le mock répond 422 « {"error":"unsupported_currency"} »
    When Karim essaie l'exemple avec le corps « {"amount":4990,"currency":"XYZ"} »
    Then le mock reçoit « POST /payments/pay_31Fz9c/refunds?mode=full » avec le corps « {"amount":4990,"currency":"XYZ"} »
    And Karim lit 422 « {"error":"unsupported_currency"} »

  @AC-04
  Scenario: S2_Sans rien changer, l'exemple part tel quel
    When Karim essaie l'exemple sans rien changer
    Then le mock reçoit « POST /payments/pay_31Fz9c/refunds?mode=full » avec le corps « {"amount":4990,"currency":"EUR"} »

  @AC-01 @AC-05 @security
  Scenario Outline: S3_Une valeur du chemin reste une valeur
    When Karim essaie l'exemple avec « <valeur> » pour « paymentId »
    Then le mock reçoit « POST /payments/<reçu>/refunds?mode=full » avec le corps « {"amount":4990,"currency":"EUR"} »

    Examples:
      | valeur        | reçu                  |
      | pay_9         | pay_9                 |
      | é ?mode=x#y&z | %C3%A9%20%3Fmode%3Dx%23y%26z |
      | %2e%2e        | %252e%252e            |
      | ...           | ...                   |

  @AC-01 @AC-05 @security
  Scenario Outline: S4_Une recherche changée remplace celle de l'exemple
    When Karim essaie l'exemple avec la recherche :
      | nom   | valeur   |
      | <nom> | <valeur> |
    Then le mock reçoit « POST /payments/pay_31Fz9c/refunds?<reçu> » avec le corps « {"amount":4990,"currency":"EUR"} »

    Examples:
      | nom  | valeur     | reçu                  |
      | mode | light      | mode=light            |
      | lang | fr         | lang=fr               |
      | mode | a&lang=b#c | mode=a%26lang%3Db%23c |

  @AC-01 @edge
  Scenario: S5_Une recherche vidée ne part pas
    When Karim essaie l'exemple avec une recherche vide
    Then le mock reçoit « POST /payments/pay_31Fz9c/refunds » avec le corps « {"amount":4990,"currency":"EUR"} »

  @AC-05 @security
  Scenario Outline: S6_Une valeur qui sortirait de l'opération est refusée, et rien ne part
    When Karim essaie l'exemple avec « <valeur> » pour « <nom> »
    Then Foundry refuse la valeur de « <nom> », et rien ne part

    Examples:
      | nom       | valeur       |
      | paymentId | ..           |
      | paymentId | .            |
      | paymentId |              |
      | paymentId | a/b          |
      | paymentId | a\\b         |
      | paymentId | a\nb         |
      | host      | recette.acme |

  @AC-05 @security
  Scenario: S10_Une valeur qui écrirait le chemin d'une autre opération est refusée, et rien ne part
    Given l'API a aussi l'opération « POST /payments/latest/refunds »
    When Karim essaie l'exemple avec « latest » pour « paymentId »
    Then Foundry refuse la valeur de « paymentId », et rien ne part

  @AC-05 @security
  Scenario: S7_Un paramètre de recherche que ni l'exemple ni le contrat ne connaissent est refusé
    When Karim essaie l'exemple avec la recherche :
      | nom  | valeur |
      | mode | full   |
      | cible | recette |
    Then Foundry refuse la valeur de « cible », et rien ne part

  @AC-01 @edge
  Scenario Outline: S8_Un corps part jusqu'à 256 Ko
    When Karim essaie l'exemple avec un corps de <octets> octets
    Then <résultat>

    Examples:
      | octets | résultat                             |
      | 262144 | le mock le reçoit entier             |
      | 262145 | Foundry le refuse, et rien ne part   |

  @AC-01 @edge
  Scenario: S9_Un exemple sans corps n'en reçoit pas
    Given son exemple relu « remboursement-nominal » :
      | chemin                      | recherche | corps |
      | /payments/pay_31Fz9c/refunds |           |       |
    When Karim essaie l'exemple avec le corps « {} »
    Then Foundry refuse la valeur de « body », et rien ne part

  @AC-05 @edge
  Scenario: S11_Un exemple que personne n'a relu ne part pas, même avec des valeurs
    Given son exemple non relu « remboursement-partiel » :
      | chemin                       | recherche | corps         |
      | /payments/pay_31Fz9c/refunds |           | {"amount":10} |
    When Karim essaie l'exemple avec le corps « {"amount":20} »
    Then Foundry ne propose pas cet exemple, et rien ne part

  @edge
  Scenario: S12_Tant que les opérations de l'API ne sont pas décrites, rien ne part
    Given aucune opération d'acme-payments n'est encore décrite
    When Karim essaie l'exemple avec le corps « {} »
    Then Foundry ne connaît pas l'opération, et rien ne part
