@api-guides
Feature: Karim lit dans le portail les guides qu'une équipe a écrits pour son API

  Une équipe écrit ses guides en Markdown dans un dossier « guides » à côté du contrat de son API, et les relit en pull
  request comme son contrat. Chaque passe du catalogue lit ceux qui ont changé, avec les droits de lecture que Foundry a
  déjà, et n'écrit rien dans le dépôt. La page de l'API les donne dans l'ordre des noms de fichier, avec la date de leur
  dernière modification ; ils ne sont vérifiés ni par Microcks ni par le trafic (PRD du portail, §12, « Pages libres »).

  Background:
    Given l'API acme-payments 2.3.0, de payments-team, dont le contrat est « apis/payments/openapi.yaml » sur main

  @AC-01 @AC-02 @walking-skeleton @happy-path
  Scenario: S1_Karim lit un guide fusionné, avec la date de sa dernière modification
    Given le guide « 01-premier-remboursement.md », modifié le 2026-12-20 :
      """
      # Premier remboursement

      1. Créez un paiement.
      """
    And une passe du catalogue
    When Karim, de checkout-team, ouvre les guides d'acme-payments
    Then il lit la liste :
      | fichier                     | titre                 | modifié le |
      | 01-premier-remboursement.md | Premier remboursement | 2026-12-20 |
    And les guides sont ceux de payments-team
    And le guide « 01-premier-remboursement.md » donne à Karim le texte de l'équipe, sans changement

  @AC-03
  Scenario: S2_L'équipe choisit l'ordre des guides par le nom de leurs fichiers
    Given le guide « 02-remboursement-partiel.md » intitulé « Remboursement partiel »
    And le guide « 01-premier-remboursement.md » intitulé « Premier remboursement »
    And une passe du catalogue
    When Karim, de checkout-team, ouvre les guides d'acme-payments
    Then il lit les titres « Premier remboursement, Remboursement partiel »

  @AC-03 @edge
  Scenario Outline: S3_Le titre d'un guide est son premier titre, sinon le nom de son fichier
    Given le guide « premier-pas.md » dont le texte est « <texte> »
    And une passe du catalogue
    When Karim, de checkout-team, ouvre les guides d'acme-payments
    Then il lit les titres « <titre> »

    Examples:
      | texte                                    | titre              |
      | Bonjour\n\n## Premier `appel` ##\n# Suite | Premier appel      |
      | ```\n# commentaire\n```\n# Un vrai titre | Un vrai titre      |
      | ~~~sh\n# a\n```\n# b\n~~~\n# Le bon      | Le bon             |
      | Titre souligné\n===\ntexte               | Titre souligné     |
      | Sous-titre souligné\n---\ntexte          | Sous-titre souligné |
      | \n---\n# Après un trait                  | Après un trait     |
      | #sans-espace                             | premier-pas        |
      | #\n#### ** **                            | premier-pas        |
      | juste du texte                           | premier-pas        |
      | - un point\n---\n1. un autre\n---\n# Vrai | Vrai               |
      | \n    # du code\n# Après le code         | Après le code      |
      | # Lire [la suite](02-suite.md) [ici]     | Lire la suite [ici] |

  @AC-05
  Scenario: S4_Une API sans guide n'en montre aucun
    Given une passe du catalogue
    When Karim, de checkout-team, ouvre les guides d'acme-payments
    Then il ne lit aucun guide

  @AC-05 @edge
  Scenario: S5_Une API sans dépôt rattaché n'a aucun guide, même si elle en avait
    Given le guide « 01-premier-remboursement.md » intitulé « Premier remboursement »
    And une passe du catalogue
    And le dépôt d'acme-payments n'est plus lu par aucun importer
    And une passe du catalogue
    When Karim, de checkout-team, ouvre les guides d'acme-payments
    Then il ne lit aucun guide

  @edge
  Scenario: S6_Le dépôt ne répond pas : les derniers guides lus restent, et ceux des autres API sont lus
    Given le guide « 01-premier-remboursement.md » intitulé « Premier remboursement »
    And une passe du catalogue
    And le dépôt d'acme-payments ne répond plus
    And l'API acme-rates 1.2.0, de rates-team, avec le guide « lire-un-taux.md » intitulé « Lire un taux »
    When une passe du catalogue dit que le dépôt d'acme-payments n'a pas répondu
    Then Karim lit pour acme-payments les titres « Premier remboursement »
    And Karim lit pour acme-rates les titres « Lire un taux »

  @edge
  Scenario: S15_Le dépôt s'arrête au milieu de la lecture : les guides déjà lus sont gardés, et les autres restent comme avant
    Given le guide « 01-a.md » intitulé « A »
    And le guide « 02-b.md » intitulé « B »
    And une passe du catalogue
    And le guide « 01-a.md » intitulé « A corrigé »
    And le guide « 02-b.md » intitulé « B corrigé »
    And le guide « 03-c.md » intitulé « C »
    And le dépôt d'acme-payments cesse de répondre après 1 guide
    When une passe du catalogue dit que le dépôt d'acme-payments n'a pas répondu
    Then Karim lit pour acme-payments les titres « A corrigé, B »

  @edge
  Scenario: S7_Un guide modifié, renommé ou retiré suit le dépôt, et un guide inchangé n'est pas relu
    Given le guide « 01-a.md » intitulé « A »
    And le guide « 02-b.md » intitulé « B »
    And le guide « 03-c.md » intitulé « C »
    And une passe du catalogue
    And le guide « 02-b.md » intitulé « B corrigé »
    And le guide « 03-c.md » est retiré du dépôt
    When une passe du catalogue ne lit que « 02-b.md »
    Then Karim lit pour acme-payments les titres « A, B corrigé »

  @edge
  Scenario: S8_Seuls les fichiers Markdown du dossier sont des guides
    Given le guide « 01-a.md » intitulé « A »
    And le guide « 02-B.MD » intitulé « B »
    And le guide « schema.png » intitulé « Image »
    And le guide « .md » intitulé « Sans nom »
    And une passe du catalogue
    When Karim, de checkout-team, ouvre les guides d'acme-payments
    Then il lit les titres « A, B »

  @edge
  Scenario: S9_Au-delà de 50 guides, les premiers sont gardés et l'équipe est prévenue
    Given 52 guides
    And une passe du catalogue
    When Inès, de payments-team, ouvre les guides d'acme-payments
    Then elle lit 50 guides, du premier au cinquantième
    And elle est prévenue que 2 guides dépassent la limite de 50

  @edge
  Scenario Outline: S10_Un guide de plus de 200 Ko n'est pas gardé, et l'équipe est prévenue
    Given le guide « 01-a.md » intitulé « A »
    And le guide « 02-long.md » de <octets> octets, dont le dépôt <annonce> la taille
    And une passe du catalogue
    And une passe du catalogue
    When Inès, de payments-team, ouvre les guides d'acme-payments
    Then elle est prévenue que « <trop longs> » dépasse la limite de 200 Ko
    And « 02-long.md » a été lu <lectures> fois

    Examples:
      | octets | annonce         | trop longs | lectures |
      | 204800 | annonce         |            | 1        |
      | 204801 | annonce         | 02-long.md | 0        |
      | 204801 | n'annonce pas   | 02-long.md | 1        |

  @edge
  Scenario: S11_Un lecteur d'une autre équipe n'est pas prévenu des guides laissés de côté
    Given 52 guides
    And une passe du catalogue
    When Karim, de checkout-team, ouvre les guides d'acme-payments
    Then il n'est prévenu de rien

  @security
  Scenario: S12_Les guides d'une API privée ne se lisent pas plus que l'API
    Given le guide « 01-a.md » intitulé « A »
    And une passe du catalogue
    And payments-team a rendu acme-payments privée
    Then Karim, de checkout-team, reçoit pour les guides d'acme-payments la réponse d'une API inconnue
    And Karim, de checkout-team, reçoit pour le guide « 01-a.md » la réponse d'une API inconnue

  @security
  Scenario: S13_Les guides d'une API sans propriétaire ne se lisent pas
    Given le guide « 01-a.md » intitulé « A »
    And une passe du catalogue
    And plus aucune équipe ne possède acme-payments
    Then Karim, de checkout-team, est refusé pour les guides d'acme-payments : l'API n'a pas de propriétaire

  @edge
  Scenario: S14_Un guide qui n'existe pas est refusé
    Given le guide « 01-a.md » intitulé « A »
    And une passe du catalogue
    Then Karim, de checkout-team, reçoit pour le guide « 02-b.md » la réponse d'un guide inconnu
