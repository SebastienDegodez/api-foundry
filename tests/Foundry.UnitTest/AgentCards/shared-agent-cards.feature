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
