@shared-agent-cards
Feature: La carte d'un dossier partagé par plusieurs API n'est jamais prise pour celle d'une autre

  Dans un dossier où Microcks importe les contrats de plusieurs API, agent-card.json ne dit pas laquelle elle sert : elle peut parler
  d'une API privée. Foundry l'ignore donc, même quand un import échoue et que Microcks oublie pour un temps d'où vient un contrat.

  Background:
    Given acme-payments, de payments-team, dont le contrat est « apis/payments/payments.yaml »
    And acme-ledger, privée à ledger-team, dont le contrat est « apis/payments/ledger.yaml »
    And la carte « agent-card.json » dans « apis/payments », qui parle d'acme-ledger
    And une passe du catalogue

  @security
  Scenario: S1_Tant que les deux contrats sont importés, la carte n'est celle d'aucune API
    Then Karim, de checkout-team, ne lit aucun agent pour acme-payments

  @security
  Scenario: S2_L'import de l'API privée échoue : sa carte ne passe pas pour celle de sa voisine
    Given l'import d'acme-ledger échoue
    And une passe du catalogue
    Then Karim, de checkout-team, ne lit aucun agent pour acme-payments
    Given une passe du catalogue
    Then Karim, de checkout-team, ne lit aucun agent pour acme-payments

  @security
  Scenario: S3_Les deux imports échouent l'un après l'autre : la carte reste ignorée
    Given l'import d'acme-payments échoue
    And une passe du catalogue
    And l'import d'acme-payments réussit de nouveau
    And l'import d'acme-ledger échoue
    And une passe du catalogue
    Then Karim, de checkout-team, ne lit aucun agent pour acme-payments

  @security
  Scenario: S4_Le dépôt n'a pas répondu quand les deux contrats étaient importés : la carte reste ignorée
    Given acme-refunds, de payments-team, dont le contrat est « apis/refunds/refunds.yaml »
    And la carte « agent-card.json » dans « apis/refunds », qui parle d'acme-ledger
    And acme-ledger est importée d'« apis/refunds/ledger.yaml »
    And le dépôt ne répond pas pendant une passe du catalogue
    And l'import d'acme-ledger échoue
    And une passe du catalogue
    Then Karim, de checkout-team, ne lit aucun agent pour acme-refunds

  @security
  Scenario: S5_Une API importée de deux dossiers compte dans chacun
    Given acme-refunds, de payments-team, dont le contrat est « apis/refunds/refunds.yaml »
    And la carte « agent-card.json » dans « apis/refunds », qui parle d'acme-ledger
    And acme-ledger est aussi importée d'« apis/refunds/ledger.yaml »
    And une passe du catalogue
    Then Karim, de checkout-team, ne lit aucun agent pour acme-refunds

  @happy-path
  Scenario: S6_La carte nommée d'après le contrat se lit toujours, même pendant l'échec
    Given la carte « payments.agent-card.json » dans « apis/payments », qui parle d'acme-payments
    And l'import d'acme-ledger échoue
    And une passe du catalogue
    Then Karim, de checkout-team, lit pour acme-payments l'agent qui parle d'acme-payments

  @edge
  Scenario Outline: S7_L'API privée quitte le dossier : la carte est de nouveau celle de l'API qui y reste
    Given <départ>
    And une passe du catalogue
    Then Karim, de checkout-team, lit pour acme-payments l'agent qui parle d'acme-ledger

    Examples:
      | départ                                               |
      | acme-ledger est importée d'« apis/ledger/ledger.yaml » |
      | acme-ledger quitte Microcks                          |

  @edge
  Scenario: S8_Une passe où rien n'a changé n'écrit rien, quel que soit l'ordre des imports
    Given acme-refunds, de payments-team, dont le contrat est « apis/payments/refunds.yaml »
    And une passe du catalogue
    When les imports arrivent dans l'ordre inverse
    Then une passe du catalogue n'écrit rien

  @security
  Scenario Outline: S9_Une API arrive dans le dossier pendant l'échec : la carte n'est pas prise pour la sienne
    Given l'import d'acme-ledger échoue
    And acme-refunds, de payments-team, dont le contrat est « apis/payments/refunds.yaml »
    And une passe du catalogue
    And <suite>
    And une passe du catalogue
    Then Karim, de checkout-team, ne lit aucun agent pour acme-refunds

    Examples:
      | suite                                                   |
      | acme-payments quitte Microcks                           |
      | acme-payments est importée d'« apis/own/payments.yaml » |

  @security
  Scenario: S10_Une API privée arrive dans le dossier pendant que le dépôt ne répond pas : la carte n'est plus montrée
    Given acme-refunds, de payments-team, dont le contrat est « apis/refunds/refunds.yaml »
    And la carte « agent-card.json » dans « apis/refunds », qui parle d'acme-refunds
    And une passe du catalogue
    Then Karim, de checkout-team, lit pour acme-refunds l'agent qui parle d'acme-refunds
    Given acme-ledger est importée d'« apis/refunds/ledger.yaml »
    And le dépôt ne répond pas pendant une passe du catalogue
    Then Karim, de checkout-team, ne lit aucun agent pour acme-refunds

  @happy-path
  Scenario: S11_L'API publique quitte le dossier pendant l'échec : sa carte se lit dans son nouveau dossier
    Given l'import d'acme-ledger échoue
    And acme-payments est importée d'« apis/own/payments.yaml »
    And la carte « agent-card.json » dans « apis/own », qui parle d'acme-payments
    And une passe du catalogue
    Then Karim, de checkout-team, lit pour acme-payments l'agent qui parle d'acme-payments

  @edge
  Scenario: S12_L'API privée quitte Microcks et n'est plus que proposée d'après son trafic : elle ne compte plus
    Given acme-ledger n'est plus que proposée d'après son trafic
    And une passe du catalogue
    Then Karim, de checkout-team, lit pour acme-payments l'agent qui parle d'acme-ledger

  @edge
  Scenario: S13_Deux versions d'une API ne partagent rien avec elle-même
    Given acme-ledger est importée d'« apis/ledger/ledger.yaml »
    And la version 1.0.0 d'acme-payments est aussi importée d'« apis/payments/v1.yaml »
    And une passe du catalogue
    Then Karim, de checkout-team, lit pour acme-payments l'agent qui parle d'acme-ledger

  @edge
  Scenario: S14_Une API importée de deux dossiers a sa carte dans le premier, partagé ou non le second
    Given acme-payments est importée d'« apis/zeta/payments.yaml »
    And acme-payments est aussi importée d'« apis/payments/payments.yaml »
    And la carte « agent-card.json » dans « apis/zeta », qui parle d'acme-payments
    And une passe du catalogue
    Then Karim, de checkout-team, lit pour acme-payments l'agent qui parle d'acme-payments

  @edge
  Scenario: S15_Le dossier devient partagé : l'équipe n'a plus à corriger un fichier que Foundry ignore désormais
    Given acme-refunds, de payments-team, dont le contrat est « apis/refunds/refunds.yaml »
    And une carte « agent-card.json » invalide dans « apis/refunds »
    And une passe du catalogue
    Then Inès, de payments-team, a un fichier à corriger pour acme-refunds
    Given acme-ledger est importée d'« apis/refunds/ledger.yaml »
    And le dépôt ne répond pas pendant une passe du catalogue
    Then Inès, de payments-team, n'a plus de fichier à corriger pour acme-refunds
