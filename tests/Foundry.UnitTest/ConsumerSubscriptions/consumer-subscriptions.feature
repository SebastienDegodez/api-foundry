@consumer-subscriptions
Feature: Karim déclare l'abonnement de son équipe à une API pour être prévenu de ses changements sans trafic observé

  Karim, développeur du service checkout dont les appels ne passent pas encore par la recette observée, veut déclarer que
  checkout-team, son équipe, consomme une API ou une de ses opérations, afin que son équipe soit prévenue avant la fusion
  d'une nouvelle version qui la touche, même si le trafic ne la montre pas (FR-303). Tout membre de l'espace d'une équipe
  déclare l'abonnement de son équipe par l'action « Déclarer un abonnement » de la page « Changements », écrit comme une
  entrée datée du dossier .foundry de son espace (Q2, Q4) ; l'équipe apparaît alors comme consommatrice « déclarée », datée
  (NFR-03), et reçoit avant la fusion le même avis que les consommateurs vus dans le trafic. Elle peut retirer son
  abonnement à tout moment, sans expiration (Q1) ; vue aussi dans le trafic, elle n'apparaît qu'une fois, le trafic
  d'abord (Q3).

  Background:
    Given acme-payments v2.4.1 en vigueur, propriété de payments-team
    And l'équipe fidélité déclare loyalty-service dans le dossier .foundry de son espace, et checkout-team y déclare checkout-service

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim voit checkout-team déclarée le 2026-12-10 à côté de loyalty-service vu dans le trafic sur la ligne refunds.create
    Given le service checkout de checkout-team absent du trafic de recette d'acme-payments, et loyalty-service de l'équipe fidélité vu dans ce trafic sur refunds.create
    And acme-payments 3.0.0 proposée, qui touche refunds.create
    When Karim, membre de checkout-team, déclare pour son équipe un abonnement à refunds.create le 2026-12-10
    Then sur la page « Changements » d'acme-payments, la ligne de refunds.create montre « checkout-team · déclarée le 2026-12-10 »
    And à côté de « loyalty-service · vu dans le trafic »

  @AC-02 @happy-path
  Scenario: S2_checkout-team, abonnée à refunds.create, reçoit avant la fusion le même avis que l'équipe fidélité
    Given checkout-team abonnée par déclaration à refunds.create et l'équipe fidélité vue dans le trafic sur la même opération
    When payments-team ouvre le 2026-12-10 à 09:30 la PR qui propose la v3.0.0, qui rend « reason » obligatoire dans refunds.create
    Then avant la fusion de cette PR, l'espace de checkout-team montre l'avis « acme-payments v2.4.1 → v3.0.0 proposée : refunds.create, à laquelle checkout-team est abonnée, est touchée · 2026-12-10 09:30 »
    And l'avis renvoie à la page « Changements » d'acme-payments
    And l'espace de l'équipe fidélité montre son avis « acme-payments v2.4.1 → v3.0.0 proposée : refunds.create, appelée par loyalty-service, est touchée · 2026-12-10 09:30 »

  @AC-03 @edge-case
  Scenario: S3_checkout-team, abonnée au seul refunds.create, ne reçoit aucun avis d'une 2.5.0 qui ne change que payments.capture
    Given checkout-team abonnée par déclaration au seul refunds.create
    When une version 2.5.0 qui ne change que payments.capture est proposée
    Then checkout-team ne reçoit aucun avis

  @AC-04 @happy-path
  Scenario: S4_facturation, abonnée à toute l'API depuis le 2026-12-11, reçoit l'avis de la v3.0.0 et figure sur la ligne de refunds.create
    Given l'équipe facturation abonnée à toute l'API acme-payments par un de ses développeurs depuis le 2026-12-11
    When la v3.0.0 qui touche refunds.create est proposée
    Then l'équipe facturation reçoit l'avis avant la fusion
    And la ligne de refunds.create sur la page « Changements » montre « facturation · déclarée le 2026-12-11 »

  @error-path
  Scenario: S5_Karim, qui n'est pas membre de facturation, ne peut ni déclarer, ni retirer, ni lire les abonnements de facturation
    When Karim, membre de checkout-team, déclare pour facturation un abonnement à refunds.create
    Then il est refusé car il n'est pas membre de facturation
    When Karim, membre de checkout-team, retire l'abonnement de facturation à refunds.create
    Then il est refusé car il n'est pas membre de facturation
    When Karim, membre de checkout-team, lit les abonnements de facturation à acme-payments
    Then il est refusé car il n'est pas membre de facturation

  @edge-case
  Scenario: S6_checkout-team retire son abonnement à une API qui a quitté le catalogue
    Given checkout-team abonnée à acme-disparue, que le catalogue n'a plus
    When Karim, membre de checkout-team, veut retirer un abonnement à acme-disparue
    Then rien ne l'en empêche

  @error-path
  Scenario: S7_Karim apprend que l'API dont il retire l'abonnement n'existe pas
    Given checkout-team abonnée à acme-disparue, que le catalogue n'a plus
    When Karim, membre de checkout-team, veut retirer un abonnement à acme-inexistante
    Then il est refusé car aucune API de ce nom n'est au catalogue

  @error-path
  Scenario: S8_L'abonnement d'une autre équipe ne dit rien à Karim de l'API
    Given facturation abonnée à acme-disparue, que le catalogue n'a plus
    When Karim, membre de checkout-team, veut retirer un abonnement à acme-disparue
    Then il est refusé car aucune API de ce nom n'est au catalogue

  @happy-path
  Scenario: S9_Karim retire un abonnement à une API du catalogue que son équipe ne suit pas
    Given acme-payments 3.0.0 proposée, qui touche refunds.create
    When Karim, membre de checkout-team, veut retirer un abonnement à acme-payments
    Then rien ne l'en empêche

  @error-path
  Scenario: S10_Karim ne sonde pas les abonnements d'une équipe dont il n'est pas membre
    Given facturation abonnée à acme-disparue, que le catalogue n'a plus
    When Karim, membre de checkout-team, veut retirer pour facturation un abonnement à acme-disparue
    Then il est refusé car il n'est pas membre de facturation
