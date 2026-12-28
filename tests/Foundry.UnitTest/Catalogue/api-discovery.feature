@api-discovery
Feature: Karim découvre depuis son terminal les API qu'il voit et leurs opérations

  Karim, développeur du service checkout, trouve avec la seule CLI foundry les API de la vue interne du catalogue et les
  opérations de chacune, avec les arguments que foundry call prend (FR-501). Il ne voit rien de plus que sur le portail :
  une API sans propriétaire ne montre pas son détail, et une API hors de sa vue répond comme une API qui n'existe pas. Ce
  que la CLI affiche et ses codes de sortie sont prouvés contre un vrai Foundry par les tests d'intégration.

  Background:
    Given Karim est membre de checkout-team et de loyalty-team
    And le catalogue lu le 2026-12-09 à 10:40 contient ces API :
      | API             | version | propriétaire  | importée le      | cassants | non cassants | vu le            |
      | checkout-api    | 1.8.0   | checkout-team | 2026-12-01 09:00 | 0        | 0            | 2026-12-09 10:20 |
      | loyalty-points  | 2.0.1   | loyalty-team  | 2026-12-02 09:00 | 1        | 1            | 2026-12-09 10:20 |
      | geo-referential | 1.3.0   | aucun         | 2026-12-08 09:40 | 2        | 0            | 2026-12-09 10:20 |
      | acme-payments   | 2.3.0   | payments-team | 2026-12-03 09:00 | 0        | 3            | 2026-12-09 10:20 |

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim liste ses API, celles sans propriétaire, puis toutes, avec leur équipe, leur version et leurs écarts datés
    When Karim demande « Mes API »
    Then il reçoit exactement ces API :
      | API            | version | équipe        | écarts            | vu le            |
      | checkout-api   | 1.8.0   | checkout-team | 0                 | 2026-12-09 10:20 |
      | loyalty-points | 2.0.1   | loyalty-team  | 2 dont 1 cassant  | 2026-12-09 10:20 |
    When Karim demande « Sans propriétaire »
    Then il reçoit seulement geo-referential v1.3.0, REST, importée le 2026-12-08 09:40, sans équipe ni écarts
    When Karim demande « Toutes »
    Then il reçoit acme-payments, checkout-api, geo-referential, loyalty-points

  @AC-02 @happy-path
  Scenario: S2_Karim liste les 14 opérations d'acme-payments par groupe, avec leurs arguments
    When Karim demande les opérations d'« acme-payments »
    Then il reçoit 14 opérations, dans les groupes « paiements », « remboursements » et « moyens de paiement »
    And le groupe « remboursements » porte « refunds.create (paymentId, amount, currency, reason) »
    And le groupe « remboursements » porte « refunds.get (refundId) »
    And le groupe « paiements » porte « payments.capture (paymentId, amount) »

  @AC-03 @error-case
  Scenario Outline: S3_Une API qui n'existe pas et une API hors de la vue de Karim reçoivent le même refus
    Given partner-ledger v1.0.0 de payments-team, privée à son équipe
    When Karim demande les opérations d'« <API> »
    Then sa demande est refusée : API inconnue

    Examples:
      | API                        |
      | acme-paiments              |
      | acme-payments--lumen-bank  |
      | partner-ledger             |

  @AC-02 @error-case
  Scenario: S4_Les opérations d'une API sans propriétaire ne sont pas listées
    When Karim demande les opérations d'« geo-referential »
    Then sa demande est refusée : « geo-referential » n'a pas de propriétaire

  @AC-03 @happy-path
  Scenario: S5_Chaque API d'une équipe porte le statut de son contrat pour les agents et pour les humains
    Given le contrat de checkout-api est « agent-ready » à 84 % pour les agents et « almost-ready » à 71 % pour les humains
    And le contrat de geo-referential est « machine-readable » à 45 % pour les agents et « basic » à 50 % pour les humains
    When Karim demande « Toutes »
    Then checkout-api porte « agent-ready » à 84 % pour les agents et « almost-ready » à 71 % pour les humains
    And loyalty-points ne porte aucun statut
    And geo-referential ne porte aucun statut
