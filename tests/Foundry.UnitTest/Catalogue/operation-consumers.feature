@operation-consumers
Feature: Inès voit quels services consomment chaque opération, d'après le trafic de recette

  Inès, propriétaire de l'API paiements, voit sur la page de chaque opération quels services l'appellent en recette et
  combien de fois, afin de savoir qui prévenir avant de fusionner un changement qui touche cette opération (FR-303,
  NFR-02, NFR-03). La réception du trafic nomme l'appelant de chaque appel : le service de son span client, à défaut
  l'en-tête Foundry-Caller, sinon personne ; un appel sans appelant reste « appelant non identifié », jamais un nom
  deviné. Les comptes sont ceux des 7 derniers jours, par tranches d'une heure, datés par la passe du catalogue qui les
  a lus ; des noms et des nombres seulement, jamais une valeur du trafic ni le contexte privé d'une équipe.

  Background:
    Given le contrat d'acme-payments v2.3.0, de payments-team, servi en recette par le service payments-api
    And Foundry compte le trafic de recette de payments-team toutes les 10 minutes depuis le 2026-12-01 à 08:00

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Inès voit sur la page de refunds.create les services repérés par leurs spans clients, avec leurs appels, datés
    Given le 2026-12-08 à 14:00, la recette reçoit 1 284 appels de refunds.create dont les spans clients portent le service checkout-service
    And le 2026-12-09 à 09:00, la recette reçoit 312 appels de refunds.create dont les spans clients portent le service orders-service
    And la passe du catalogue le 2026-12-09 à 10:20
    When Inès ouvre la page de refunds.create le 2026-12-09 à 10:30
    Then la page liste les services consommateurs :
      | consommateur     | appels       |
      | checkout-service | 1 284 appels |
      | orders-service   | 312 appels   |
    And la liste porte « vu le 2026-12-09 à 10:20 »

  @AC-02 @happy-path
  Scenario: S2_Inès voit loyalty-batch, nommé par l'en-tête Foundry-Caller faute de span client, consommer refunds.get
    Given le 2026-12-09 à 09:00, la recette reçoit 57 appels de refunds.get sans span client, dont l'en-tête Foundry-Caller porte loyalty-batch
    And la passe du catalogue le 2026-12-09 à 10:20
    When Inès ouvre la page de refunds.get le 2026-12-09 à 10:30
    Then la page liste les services consommateurs :
      | consommateur  | appels    |
      | loyalty-batch | 57 appels |

  @AC-03 @edge-case
  Scenario: S3_Inès voit à part les 40 appels de refunds.get dont personne n'est nommé l'appelant, sans nom deviné
    Given le 2026-12-09 à 09:00, la recette reçoit 57 appels de refunds.get sans span client, dont l'en-tête Foundry-Caller porte loyalty-batch
    And le 2026-12-09 à 09:00, la recette reçoit 40 appels de refunds.get sans span client ni en-tête Foundry-Caller, venus de l'adresse 10.42.0.17
    And la passe du catalogue le 2026-12-09 à 10:20
    When Inès ouvre la page de refunds.get le 2026-12-09 à 10:30
    Then la page liste les services consommateurs :
      | consommateur           | appels    |
      | loyalty-batch          | 57 appels |
      | appelant non identifié | 40 appels |
    And aucun nom de service n'est déduit pour les 40 appels, ni l'adresse 10.42.0.17
    And aucune alerte n'est levée

  @AC-04 @happy-path
  Scenario: S4_Inès voit checkout-service consommer refunds.create sans voir une valeur du trafic ni le dictionnaire de checkout-team
    Given l'espace de checkout-team contient le dictionnaire « cartId : panier du client »
    And le 2026-12-09 à 09:00, la recette reçoit 1 284 appels de refunds.create dont les spans clients portent le service checkout-service, dont le corps porte amount = 4999 et iban = FR7630006000011234567890189
    And la passe du catalogue le 2026-12-09 à 10:20
    When Inès, de payments-team, ouvre la page de refunds.create le 2026-12-09 à 10:30
    Then la page liste les services consommateurs :
      | consommateur     | appels       |
      | checkout-service | 1 284 appels |
    And ni 4999, ni FR7630006000011234567890189, ni « cartId : panier du client » n'apparaissent dans ce que le portail envoie à Inès, ni dans les comptes gardés

  @AC-05 @edge-case
  Scenario: S5_Inès lit « aucun consommateur vu dans le trafic », daté, sur la page de refunds.cancel que personne n'a appelée depuis 7 jours
    Given la fenêtre observée est de 7 jours
    And le 2026-12-01 à 09:00, la recette reçoit 9 appels de refunds.cancel dont les spans clients portent le service checkout-service
    And la passe du catalogue le 2026-12-09 à 10:20
    When Inès ouvre la page de refunds.cancel le 2026-12-09 à 10:30
    Then la page montre « aucun consommateur vu dans le trafic », « vu le 2026-12-09 à 10:20 »
    And aucune alerte n'est levée
