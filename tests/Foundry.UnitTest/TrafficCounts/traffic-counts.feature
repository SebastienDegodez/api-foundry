@traffic-counts
Feature: Garder les comptes du trafic de recette au-delà d'un redémarrage

  Inès, propriétaire de l'API acme-payments, lit dans l'espace d'équipe de payments-team les comptes tirés du trafic de
  recette de son API : les appels par opération, la présence de chaque champ, les écarts classés cassants ou non et la
  fenêtre observée, qui est la rétention de son équipe. Chaque réplique compte le trafic qu'elle reçoit et écrit ses
  comptes toutes les 10 minutes et à son arrêt propre ; le projecteur additionne ceux de toutes les répliques, à chaque
  passe, et les appels d'une heure en sortent à la première passe après que toute cette heure est sortie de la rétention
  (Q2). Les comptes ne gardent jamais une valeur et survivent au redémarrage de Foundry (FR-102, FR-103, NFR-02). Une
  opération sans trafic reste « pas de trafic observé », jamais une alerte (E2.10). L'addition de deux répliques, les
  fichiers du volume partagé et la route de l'espace d'équipe sont prouvés par les tests d'intégration. Dans le tableau
  des appels reçus, une case reason vide est un appel sans reason.

  Background:
    Given acme-payments 2.3.0, l'API de payments-team importée depuis son dépôt acme/payments-contracts, déclare refunds.create, « POST /refunds », qui reçoit paymentId, reason, iban et amount, borné à 100000 centimes, et répond 201, et payments.capture, « POST /payments/{paymentId}/capture », qui répond 200
    And le flux « refunds-svc » de payments-team rattaché à acme-payments 2.3.0
    And payments-team garde son trafic 7 jours, sa rétention par défaut
    And Foundry compte le trafic de recette toutes les 10 minutes depuis le 2026-12-02 à 09:58

  @AC-01 @walking-skeleton @happy-path
  Scenario Outline: S1_Inès voit additionnés les comptes de tous les appels de recette de refunds.create
    Given 1 240 appels de recette à refunds.create d'acme-payments sur 7 jours, le dernier reçu le 2026-12-09 à 10:00, reason présent dans 1 180, 3 appels enfreignant une règle classée cassante
      | reçus le         | appels | paymentId  | reason                | amount |
      | 2026-12-02 10:15 | 60     | pay_31Fz9c |                       | 2500   |
      | 2026-12-05 14:00 | 1 177  | pay_31Fz9c | requested_by_customer | 2500   |
      | 2026-12-09 10:00 | 3      | pay_31Fz9c | requested_by_customer | 100001 |
    When Inès ouvre l'espace d'équipe de payments-team le 2026-12-09 à <heure>
    Then elle voit pour refunds.create <appels> appels, reason présent dans 1 180 appels et 1 écart cassant (3 appels)
    And la fenêtre observée de 7 jours, la rétention de payments-team, est indiquée

    Examples: l'heure du 2026-12-02 à 10:00 n'est pas toute sortie de la rétention à la dernière passe
      | heure | appels |
      | 10:30 | 1 240  |
      | 10:58 | 1 240  |

    @edge-case
    Examples: première passe après que toute l'heure du 2026-12-02 à 10:00 est sortie de la rétention (Q2)
      | heure | appels |
      | 11:08 | 1 180  |

  @AC-02 @happy-path
  Scenario: S2_Inès retrouve intacts les comptes de refunds.create après un redémarrage de Foundry
    Given 1 240 appels de recette à refunds.create d'acme-payments sur 7 jours, le dernier reçu le 2026-12-09 à 10:00, reason présent dans 1 180, 3 appels enfreignant une règle classée cassante
      | reçus le         | appels | paymentId  | reason                | amount |
      | 2026-12-02 10:15 | 60     | pay_31Fz9c |                       | 2500   |
      | 2026-12-05 14:00 | 1 177  | pay_31Fz9c | requested_by_customer | 2500   |
      | 2026-12-09 10:00 | 3      | pay_31Fz9c | requested_by_customer | 100001 |
    And Foundry, arrêté proprement le 2026-12-09 à 10:05, moins de 10 minutes après ce dernier appel, a redémarré (même version)
    When Inès ouvre l'espace d'équipe de payments-team
    Then elle voit pour refunds.create 1 240 appels, reason dans 1 180 appels, 1 écart cassant (3 appels) et la fenêtre observée de 7 jours

  @AC-03 @edge-case
  Scenario: S3_Inès ne voit aucune valeur du trafic dans l'espace d'équipe, même après un redémarrage
    Given un appel de recette à refunds.create, reçu le 2026-12-09 à 10:00, portant paymentId pay_31Fz9c, amount 2500 (centimes) et l'IBAN FR76 3000 6000 0112 3456 7890 189
    And Foundry, arrêté proprement le 2026-12-09 à 10:05, moins de 10 minutes après cet appel, a redémarré (même version)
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

  @hostile-input
  Scenario: S5_Un contrat dont la comparaison échoue est laissé hors des comptes, les autres sont comptés
    Given payments-legacy 1.0, l'API de payments-team importée depuis son dépôt acme/payments-contracts, dont l'opération « legacy » n'a ni méthode ni chemin, rattachée au flux « legacy-svc »
    And 1 240 appels de recette à refunds.create d'acme-payments sur 7 jours, le dernier reçu le 2026-12-09 à 10:00, reason présent dans 1 180, 3 appels enfreignant une règle classée cassante
      | reçus le         | appels | paymentId  | reason                | amount |
      | 2026-12-02 10:15 | 60     | pay_31Fz9c |                       | 2500   |
      | 2026-12-05 14:00 | 1 177  | pay_31Fz9c | requested_by_customer | 2500   |
      | 2026-12-09 10:00 | 3      | pay_31Fz9c | requested_by_customer | 100001 |
    And 3 appels de recette « GET /legacy » du flux « legacy-svc » reçus le 2026-12-09 à 10:00
    When Inès ouvre l'espace d'équipe de payments-team le 2026-12-09 à 10:30
    Then elle voit pour refunds.create 1 240 appels, reason présent dans 1 180 appels et 1 écart cassant (3 appels)
    And payments-legacy 1.0 n'a aucun appel compté dans l'espace d'équipe

  @microcks-silent
  Scenario Outline: S6_Pendant que Microcks ne répond pas, les appels d'un flux rattaché par un label sont comptés à la passe suivante, avec les contrats et les labels lus en dernier
    Given Microcks ne répond pas du 2026-12-09 à 09:55 au 2026-12-09 à 10:30
    And 1 240 appels de recette à refunds.create d'acme-payments sur 7 jours, le dernier reçu le 2026-12-09 à 10:00, reason présent dans 1 180, 3 appels enfreignant une règle classée cassante
      | reçus le         | appels | paymentId  | reason                | amount |
      | 2026-12-05 14:00 | 60     | pay_31Fz9c |                       | 2500   |
      | 2026-12-06 14:00 | 1 177  | pay_31Fz9c | requested_by_customer | 2500   |
      | 2026-12-09 10:00 | 3      | pay_31Fz9c | requested_by_customer | 100001 |
    When Inès ouvre l'espace d'équipe de payments-team le 2026-12-09 à <heure>
    Then elle voit pour refunds.create <appels> appels

    Examples: une passe a lieu à 10:08, pendant la panne, puis à 10:38, quand Microcks répond de nouveau
      | heure | appels |
      | 10:07 | 1 237  |
      | 10:08 | 1 240  |
      | 10:38 | 1 240  |

  @microcks-silent
  Scenario Outline: S7_Pendant et après une panne de Microcks, chaque appel est compté une fois, que son flux soit rattaché par un label ou par le nom de l'API
    Given payments-ledger 1.0, l'API de payments-team décrite par « ledger.yaml » dans son dépôt acme/payments-contracts, déclare « POST /refunds », et le flux « payments-ledger » porte son nom
    And Microcks ne répond pas du 2026-12-09 à 09:59 au 2026-12-09 à 10:30
    And 4 appels de recette « POST /refunds » du flux « refunds-svc » reçus le 2026-12-09 à 09:50
    And 2 appels de recette « POST /refunds » du flux « payments-ledger » reçus le 2026-12-09 à 09:50
    And 5 appels de recette « POST /refunds » du flux « refunds-svc » reçus le 2026-12-09 à 10:00
    And 3 appels de recette « POST /refunds » du flux « payments-ledger » reçus le 2026-12-09 à 10:00
    And 2 appels de recette « POST /refunds » du flux « payments-ledger » reçus le 2026-12-09 à 10:12
    When Inès ouvre l'espace d'équipe de payments-team le 2026-12-09 à <heure>
    Then elle voit « POST /refunds » compté 9 fois pour acme-payments 2.3.0 et 7 fois pour payments-ledger 1.0

    Examples:
      | heure |
      | 10:20 |
      | 11:30 |

  @microcks-silent
  Scenario: S8_Une panne de Microcks de plusieurs jours n'empêche de compter aucun appel, même après un redémarrage de Foundry
    Given Microcks ne répond pas du 2026-12-03 à 09:00 au 2026-12-12 à 09:00
    And 4 appels de recette « POST /refunds » du flux « refunds-svc » reçus le 2026-12-06 à 10:00
    And Foundry a redémarré (même version) depuis
    And 5 appels de recette « POST /refunds » du flux « refunds-svc » reçus le 2026-12-11 à 10:00
    When Inès ouvre l'espace d'équipe de payments-team le 2026-12-11 à 10:30
    Then elle voit pour refunds.create 9 appels

  @forge-silent
  Scenario: S9_Après une panne de la forge du dépôt, chaque appel reçu pendant la panne est compté une fois
    Given payments-ledger 1.0, l'API de payments-team décrite par « ledger.yaml » dans son dépôt acme/payments-contracts, déclare « POST /refunds », et le flux « payments-ledger » porte son nom
    And la forge du dépôt de payments-team ne répond pas du 2026-12-09 à 09:59 au 2026-12-09 à 10:30
    And 4 appels de recette « POST /refunds » du flux « refunds-svc » reçus le 2026-12-09 à 09:50
    And 2 appels de recette « POST /refunds » du flux « payments-ledger » reçus le 2026-12-09 à 09:50
    And 5 appels de recette « POST /refunds » du flux « refunds-svc » reçus le 2026-12-09 à 10:00
    And 3 appels de recette « POST /refunds » du flux « payments-ledger » reçus le 2026-12-09 à 10:00
    When Inès ouvre l'espace d'équipe de payments-team le 2026-12-09 à 11:30
    Then elle voit « POST /refunds » compté 9 fois pour acme-payments 2.3.0 et 5 fois pour payments-ledger 1.0

  @forge-silent
  Scenario: S10_Quand Microcks puis la forge du dépôt ne répondent pas, chaque appel est compté une seule fois
    Given payments-ledger 1.0, l'API de payments-team décrite par « ledger.yaml » dans son dépôt acme/payments-contracts, déclare « POST /refunds », et le flux « payments-ledger » porte son nom
    And Microcks ne répond pas du 2026-12-09 à 09:59 au 2026-12-09 à 10:30
    And la forge du dépôt de payments-team ne répond pas du 2026-12-09 à 10:15 au 2026-12-09 à 11:30
    And 5 appels de recette « POST /refunds » du flux « refunds-svc » reçus le 2026-12-09 à 10:00
    And 3 appels de recette « POST /refunds » du flux « payments-ledger » reçus le 2026-12-09 à 10:00
    And 4 appels de recette « POST /refunds » du flux « refunds-svc » reçus le 2026-12-09 à 10:20
    And 2 appels de recette « POST /refunds » du flux « payments-ledger » reçus le 2026-12-09 à 10:20
    When Inès ouvre l'espace d'équipe de payments-team le 2026-12-09 à 12:00
    Then elle voit « POST /refunds » compté 9 fois pour acme-payments 2.3.0 et 5 fois pour payments-ledger 1.0

  @forge-silent
  Scenario: S11_Un dépôt qui ne répond jamais n'empêche pas de compter les appels des API lues dans Microcks
    Given payments-ledger 1.0, l'API de payments-team décrite par « ledger.yaml » dans son dépôt acme/payments-contracts, déclare « POST /refunds », et le flux « payments-ledger » porte son nom
    And la forge du dépôt de payments-team ne répond pas du 2026-12-01 à 00:00 au 2026-12-31 à 00:00
    And 4 appels de recette « POST /refunds » du flux « refunds-svc » reçus le 2026-12-09 à 10:00
    And 3 appels de recette « POST /refunds » du flux « payments-ledger » reçus le 2026-12-09 à 10:00
    And 5 appels de recette « POST /refunds » du flux « refunds-svc » reçus le 2026-12-09 à 10:20
    When Inès ouvre l'espace d'équipe de payments-team le 2026-12-09 à 10:28
    Then elle voit pour refunds.create 9 appels
