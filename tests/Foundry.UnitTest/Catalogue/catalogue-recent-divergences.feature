@catalogue-recent-divergences
Feature: Karim voit dans le panneau « Changements récents » les écarts contrat / trafic récents

  Karim, développeur du service checkout, voit à côté des comparaisons de versions les écarts contrat / trafic que le
  trafic de recette vient de montrer, afin de repérer les API qui dérivent avant que son service ne casse (FR-102). Un
  écart non accepté entre au panneau, daté du jour où la passe du catalogue l'a vu pour la première fois dans la
  fenêtre de trafic qu'elle lit (sept jours) ; dix lignes au plus, la plus récente d'abord. Un écart que l'équipe de
  l'API a accepté n'y entre pas. Une ligne nomme l'API, l'opération et ce que dit l'écart, jamais une valeur observée.

  @AC-03 @walking-skeleton @happy-path
  Scenario: S1_Karim voit un écart d'acme-orders daté du jour où il a été vu pour la première fois
    Given acme-orders v1.2.0, d'orders-team, importée dans Microcks
    And le trafic de recette d'acme-orders a montré sur GET /orders/{id} le champ status hors de son enum le 2026-12-08 à 10:00 puis le 2026-12-09 à 08:00
    When Karim ouvre le catalogue le 2026-12-09 à 10:00
    Then le panneau « Changements récents » montre l'écart d'acme-orders sur GET /orders/{id}, value-outside-enum de status dans la réponse 200, vu le 2026-12-08 à 10:00

  @AC-03 @edge-case
  Scenario: S2_Karim ne voit pas au panneau l'écart qu'orders-team a accepté
    Given acme-orders v1.2.0, d'orders-team, importée dans Microcks
    And le trafic de recette d'acme-orders a montré sur GET /orders/{id} le champ status hors de son enum le 2026-12-08 à 10:00 puis le 2026-12-09 à 08:00
    And orders-team a accepté cet écart en ignorant sa règle pour acme-orders
    When Karim ouvre le catalogue le 2026-12-09 à 10:00
    Then le panneau « Changements récents » ne montre aucun écart

  @AC-03 @edge-case
  Scenario: S3_Karim voit les dix écarts les plus récents, le plus récent d'abord
    Given acme-orders v1.2.0, d'orders-team, importée dans Microcks
    And le trafic de recette d'acme-orders a montré 12 écarts sur GET /orders/{id}, le premier le 2026-12-08 à 00:00, puis un par heure
    When Karim ouvre le catalogue le 2026-12-09 à 10:00
    Then le panneau « Changements récents » montre 10 écarts, vus du 2026-12-08 à 11:00 au 2026-12-08 à 02:00

  @AC-03 @edge-case
  Scenario: S4_Karim ne voit pas au panneau un écart vu seulement hors de la fenêtre de sept jours
    Given acme-orders v1.2.0, d'orders-team, importée dans Microcks
    And le trafic de recette d'acme-orders a montré sur GET /orders/{id} le champ status hors de son enum le 2026-12-01 à 08:00
    When Karim ouvre le catalogue le 2026-12-09 à 10:00
    Then le panneau « Changements récents » ne montre aucun écart
