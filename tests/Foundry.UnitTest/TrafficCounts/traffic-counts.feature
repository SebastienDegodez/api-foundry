@traffic-counts
Feature: Garder les comptes du trafic de recette au-delà d'un redémarrage

  Inès, propriétaire de l'API acme-payments, lit dans l'espace d'équipe de payments-team les comptes tirés du trafic de
  recette de son API : les appels par opération, la présence de chaque champ, les écarts classés cassants ou non et la
  fenêtre observée, qui est la rétention de son équipe. Chaque réplique compte le trafic qu'elle reçoit et écrit ses
  comptes toutes les 10 minutes et à son arrêt propre ; le projecteur additionne ceux de toutes les répliques. Les comptes
  ne gardent jamais une valeur et survivent au redémarrage de Foundry (FR-102, FR-103, NFR-02). Une opération sans trafic
  reste « pas de trafic observé », jamais une alerte (E2.10). L'addition de deux répliques, les fichiers du volume partagé
  et la route de l'espace d'équipe sont prouvés par les tests d'intégration.

  Background:
    Given acme-payments 2.3.0, l'API de payments-team importée depuis son dépôt acme/payments-contracts, déclare refunds.create, qui reçoit paymentId, reason, iban et amount, borné à 100000 centimes, et payments.capture
    And le flux « refunds-svc » de payments-team rattaché à acme-payments 2.3.0
    And payments-team garde son trafic 7 jours, sa rétention par défaut
    And Foundry compte le trafic de recette toutes les 10 minutes depuis le 2026-12-02 à 09:58

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Inès voit additionnés les comptes de tous les appels de recette de refunds.create
    Given 1 240 appels de recette à refunds.create d'acme-payments sur 7 jours, le dernier reçu le 2026-12-09 à 10:00, reason présent dans 1 180, 3 appels enfreignant une règle classée cassante
    When Inès ouvre l'espace d'équipe de payments-team le 2026-12-09 à 10:30
    Then elle voit pour refunds.create 1 240 appels, reason présent dans 1 180 appels et 1 écart cassant (3 appels)
    And la fenêtre observée de 7 jours, la rétention de payments-team, est indiquée

  @AC-02 @happy-path
  Scenario: S2_Inès retrouve intacts les comptes de refunds.create après un redémarrage de Foundry
    Given 1 240 appels de recette à refunds.create d'acme-payments sur 7 jours, le dernier reçu le 2026-12-09 à 10:00, reason présent dans 1 180, 3 appels enfreignant une règle classée cassante
    And Foundry, arrêté proprement le 2026-12-09 à 10:05, moins de 10 minutes après ce dernier appel, a redémarré (même version)
    When Inès ouvre l'espace d'équipe de payments-team
    Then elle voit pour refunds.create 1 240 appels, reason dans 1 180 appels, 1 écart cassant (3 appels) et la fenêtre observée de 7 jours

  @AC-03 @edge-case
  Scenario: S3_Inès ne voit aucune valeur du trafic dans l'espace d'équipe, même après un redémarrage
    Given un appel de recette à refunds.create portant paymentId pay_31Fz9c, amount 2500 (centimes) et l'IBAN FR76 3000 6000 0112 3456 7890 189
    And Foundry a redémarré (même version) depuis cet appel
    When Inès ouvre l'espace d'équipe de payments-team
    Then ni pay_31Fz9c, ni 2500, ni l'IBAN, ni aucun corps de requête ou de réponse n'apparaissent dans l'espace d'équipe
    And elle ne voit pour refunds.create que des noms d'opération, de champ et de règle, la classe cassant / non cassant, la fenêtre observée et des nombres

  @AC-04 @edge-case
  Scenario: S4_Inès voit payments.capture « pas de trafic observé » après un redémarrage, sans écart ni alerte
    Given payments.capture sans aucun appel de recette sur les 7 jours
    And Foundry a redémarré (même version) depuis
    When Inès ouvre l'espace d'équipe de payments-team
    Then elle voit pour payments.capture « pas de trafic observé »
    And ni « 0 écart » ni une alerte ne sont affichés pour payments.capture
