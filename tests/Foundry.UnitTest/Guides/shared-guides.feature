@shared-guides
Feature: Les guides d'un dossier partagé par plusieurs API ne disent rien d'une API privée

  Des API dont les contrats sont dans le même dossier ont les mêmes guides. Quand l'une d'elles est privée à son équipe, un
  guide peut parler d'elle : ces guides ne se lisent alors que si l'on voit toutes les API privées du dossier. Pour les autres personnes, l'API
  se comporte comme une API sans guide, et rien ne leur dit pourquoi. Son équipe, elle, en est prévenue.

  Background:
    Given acme-payments, de payments-team, dont le contrat est dans « apis/payments » du dépôt acme/apis
    And acme-ledger, de payments-team, dont le contrat est dans « apis/payments » du dépôt Acme/APIs
    And le guide « 01-suite.md » intitulé « Rapprocher un paiement » dans « apis/payments »
    And une passe du catalogue

  @happy-path
  Scenario: S1_Tant qu'aucune API du dossier n'est privée, tout le monde lit ses guides
    Then Karim, de checkout-team, lit pour acme-payments « Rapprocher un paiement »
    And Inès, de payments-team, n'est prévenue de rien

  @security
  Scenario: S2_Une API du dossier devient privée : ses guides ne se lisent plus sur l'API publique
    When payments-team rend acme-ledger privée
    Then Karim, de checkout-team, ne lit aucun guide d'acme-payments
    And Karim, de checkout-team, reçoit pour « 01-suite.md » la réponse d'un guide inconnu
    And Karim, de checkout-team, n'est prévenu de rien

  @happy-path
  Scenario: S3_L'équipe qui voit les deux API lit les guides, et sait que les autres ne les lisent pas
    When payments-team rend acme-ledger privée
    Then Inès, de payments-team, lit pour acme-payments « Rapprocher un paiement »
    And Inès, de payments-team, est prévenue que les autres équipes ne les lisent pas

  @happy-path
  Scenario: S4_L'API redevient interne : les guides reviennent aussitôt, sans attendre une passe
    Given payments-team rend acme-ledger privée
    When payments-team rend acme-ledger interne
    Then Karim, de checkout-team, lit pour acme-payments « Rapprocher un paiement »

  @edge
  Scenario Outline: S5_Seul le même dossier du même dépôt est partagé, sur n'importe quelle branche
    Given acme-ledger déplace son contrat dans « <dossier> » du dépôt <dépôt>, sur <branche>
    And une passe du catalogue
    When payments-team rend acme-ledger privée
    Then Karim, de checkout-team, lit pour acme-payments « <titres> »

    Examples:
      | dossier       | dépôt       | branche | titres                 |
      | apis/ledger   | acme/apis   | main    | Rapprocher un paiement |
      | apis/payments | acme/ledger | main    | Rapprocher un paiement |
      | apis/payments | acme/apis   | next    |                        |

  @edge
  Scenario: S6_Le dépôt ne répond pas : l'API arrivée dans le dossier compte quand même
    Given acme-rates, de payments-team, dont le contrat est dans « apis/payments » du dépôt acme/apis
    And le dépôt ne répond plus
    And une passe du catalogue le dit
    When payments-team rend acme-rates privée
    Then Karim, de checkout-team, ne lit aucun guide d'acme-payments

  @edge
  Scenario: S7_Deux versions d'une API ne partagent rien avec elle-même
    Given acme-ledger déplace son contrat dans « apis/ledger » du dépôt acme/apis, sur main
    And la version 1.0.0 d'acme-payments est aussi importée d'« apis/payments »
    And une passe du catalogue
    When payments-team rend acme-payments privée
    Then Inès, de payments-team, lit pour acme-payments « Rapprocher un paiement »
    And Inès, de payments-team, n'est prévenue de rien

  @edge
  Scenario: S8_Une équipe qui ne voit pas l'API privée n'apprend pas qu'elle existe, même pour son API
    Given acme-refunds, de refunds-team, dont le contrat est dans « apis/payments » du dépôt acme/apis
    And une passe du catalogue
    When payments-team rend acme-ledger privée
    Then Omar, de refunds-team, ne lit aucun guide d'acme-refunds
    And Omar, de refunds-team, n'est prévenu de rien pour acme-refunds
