@generator-proof
Feature: Savoir que la version de Kiota qui produit le client a été éprouvée, sur quel contrat et quand

  Karim, développeur du service checkout, génère le client typé d'acme-payments avec le Kiota que Foundry épingle. Le job
  de preuve de la CI d'API Foundry a fait générer par cette version le client complet du contrat de référence
  order-api-1.3, l'a publié en Native AOT et l'a appelé avec ses 12 exemples vérifiés contre le mock Microcks ; à chaque
  succès sur la branche principale il publie la version de Kiota et la date (FR-404). L'onglet « SDK » montre la preuve
  de la version épinglée, jamais celle d'une autre version, et la signale ancienne au-delà du seuil d'ancienneté du
  portail.

  Background:
    Given Foundry épingle Kiota et le seuil d'ancienneté du portail est de 7 jours

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_La preuve de la version épinglée dit sur quel contrat de référence et combien d'exemples Kiota a été éprouvé
    Given la preuve de la version épinglée a réussi le 2026-12-08 à 06:00 sur order-api-1.3 avec 12 exemples vérifiés
    When Karim lit le générateur de l'onglet « SDK » le 2026-12-09 à 10:00
    Then le générateur est « Kiota » à sa version épinglée
    And il est éprouvé le 2026-12-08 à 06:00 sur order-api-1.3 avec 12 exemples vérifiés, preuve récente

  @AC-02 @error-path
  Scenario: S2_La preuve d'une autre version de Kiota n'est pas celle de la version épinglée
    Given la preuve de Kiota 1.39.0 a réussi le 2026-12-08 à 06:00 sur order-api-1.3 avec 12 exemples vérifiés
    When Karim lit le générateur de l'onglet « SDK » le 2026-12-09 à 10:00
    Then le générateur est « Kiota » à sa version épinglée
    And aucune preuve n'est montrée

  @AC-01 @edge-case
  Scenario: S3_Avant la première preuve, aucune preuve n'est montrée
    Given aucune preuve n'a encore été publiée
    When Karim lit le générateur de l'onglet « SDK » le 2026-12-09 à 10:00
    Then aucune preuve n'est montrée

  @Q2 @edge-case
  Scenario Outline: S4_Une preuve plus ancienne que le seuil d'ancienneté est signalée ancienne
    Given la preuve de la version épinglée a réussi le 2026-12-08 à 06:00 sur order-api-1.3 avec 12 exemples vérifiés
    When Karim lit le générateur de l'onglet « SDK » le <jour>
    Then la preuve est <état>

    Examples:
      | jour                | état     |
      | 2026-12-15 à 06:00  | récente  |
      | 2026-12-15 à 06:01  | ancienne |
