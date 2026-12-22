@api-operation-page
Feature: Karim lit la page d'une opération : champs, types, règles métier et adresse du mock

  Karim, développeur du service checkout, ouvre depuis une carte du catalogue la page d'une opération : ses champs,
  leurs types écrits en français, les règles que le contrat leur impose, la fiche de l'API (équipe, version) et
  l'adresse de son mock Microcks, pour écrire son appel sans deviner un champ ni une valeur et l'essayer aussitôt sur
  le mock (FR-103, FR-105). Comme toute page du portail, elle affiche la date de sa dernière vérification et passe
  « ancienne » au-delà du seuil d'ancienneté de l'instance, strictement (NFR-03). Elle montre ce que la dernière passe
  du catalogue a gardé : aucune lecture n'interroge Microcks, et aucune valeur du trafic de recette n'y paraît.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim lit les champs de refunds.create, leur type en français et les règles du contrat
    Given le contrat d'acme-payments 2.3.0, de payments-team, dont refunds.create porte paymentId, amount, currency et reason avec leurs règles
    And une passe du catalogue le 2026-12-09 à 10:40
    When Karim ouvre la page de refunds.create depuis sa carte du catalogue
    Then les champs sont listés avec leur type et leur caractère requis ou facultatif :
      | champ     | type               | caractère  |
      | paymentId | chaîne             | requis     |
      | amount    | entier en centimes | requis     |
      | currency  | chaîne             | requis     |
      | reason    | chaîne             | facultatif |
    And chaque type a son libellé en français, jamais le libellé brut du contrat
    And les règles du contrat sont montrées : amount de 1 à 99 999 999, currency parmi EUR, USD, GBP, reason de 140 caractères au plus
    And les statuts des réponses que le contrat déclare sont « 201 »
    And aucune valeur de trafic de recette n'est montrée, ni identifiant ni montant observé

  @AC-02 @happy-path
  Scenario: S2_Karim trouve sur la page de refunds.create la fiche d'acme-payments et l'adresse de son mock à copier
    Given le contrat d'acme-payments 2.3.0, de payments-team, dont le mock est à l'adresse « https://microcks.acme.internal/rest/acme-payments/2.3.0 »
    And une passe du catalogue le 2026-12-09 à 10:40
    When Karim ouvre la page de refunds.create depuis sa carte du catalogue
    Then la fiche de l'API montre « payments-team » et « version 2.3.0 »
    And l'adresse du mock à copier est « https://microcks.acme.internal/rest/acme-payments/2.3.0 »

  @AC-03 @edge-case
  Scenario: S3_Karim garde la fiche et l'adresse du mock d'une API sans équipe connue
    Given le contrat de ledger-export 1.0.0, sans équipe connue, dont le mock est à l'adresse « https://microcks.acme.internal/rest/ledger-export/1.0.0 »
    And une passe du catalogue le 2026-12-09 à 10:40
    When Karim ouvre la page de entries.list
    Then la fiche montre « propriétaire inconnu » et « version 1.0.0 »
    And l'adresse du mock à copier est « https://microcks.acme.internal/rest/ledger-export/1.0.0 »

  @AC-04 @happy-path
  Scenario: S4_Karim voit sur la page de refunds.create la date de la dernière vérification d'acme-payments
    Given le contrat d'acme-payments 2.3.0, de payments-team, dont refunds.create porte paymentId, amount, currency et reason avec leurs règles
    And acme-payments vérifiée pour la dernière fois le 2026-12-09 à 10:40
    When Karim ouvre la page de refunds.create le 2026-12-09 à 11:00
    Then la page affiche « vérifié le 2026-12-09 10:40 »

  @AC-05 @edge-case
  Scenario Outline: S5_À 7 jours exactement la page de refunds.create n'est pas encore ancienne ; au-delà, elle reste lisible et est signalée « ancienne »
    Given le seuil d'ancienneté est de 7 jours
    And le contrat d'acme-payments 2.3.0, de payments-team, dont le mock est à l'adresse « https://microcks.acme.internal/rest/acme-payments/2.3.0 »
    And acme-payments vérifiée pour la dernière fois le 2026-12-07 à 08:00
    And aucune vérification d'acme-payments n'a réussi depuis, Microcks arrêté
    When Karim ouvre la page de refunds.create le <moment> (<délai>)
    Then la page montre les champs de refunds.create, la fiche « payments-team · version 2.3.0 » et l'adresse du mock « https://microcks.acme.internal/rest/acme-payments/2.3.0 »
    And la page affiche « vérifié le 2026-12-07 08:00 » <mention>

    Examples:
      | moment              | délai                | mention                          |
      | 2026-12-14 à 08:00  | 7 jours exactement   | sans la mention « ancienne »     |
      | 2026-12-14 à 09:00  | 7 jours et 1 heure   | avec la mention « ancienne »     |

  @AC-06 @error-case
  Scenario: S6_Karim n'obtient aucune page inventée pour une opération absente de la version en vigueur
    Given le contrat d'acme-payments 2.3.0, de payments-team, la version en vigueur, qui ne porte aucune opération refunds.cancel
    And une passe du catalogue le 2026-12-09 à 10:40
    When Karim ouvre la page de refunds.cancel d'acme-payments, un lien gardé d'une version précédente
    Then la réponse est « Opération introuvable dans la version en vigueur », avec un lien vers la page d'acme-payments
    And aucun champ, type ni règle n'est montré

  @AC-07 @happy-path
  Scenario Outline: S7_Karim lit chaque type de payments.capture en français, avec son format et son unité
    Given le contrat d'acme-payments 2.3.0, de payments-team, dont payments.capture porte ces champs
    And une passe du catalogue le 2026-12-09 à 10:40
    When Karim ouvre la page de payments.capture
    Then le champ <champ>, de type <type dans le contrat>, montre le type « <type affiché> »

    Examples:
      | champ      | type dans le contrat    | type affiché       |
      | rate       | number                  | nombre             |
      | notify     | boolean                 | booléen            |
      | tags       | array de string         | tableau de chaînes |
      | billing    | object                  | objet              |
      | capturedOn | string, format date     | chaîne, date       |
      | fee        | integer, unité centimes | entier en centimes |
