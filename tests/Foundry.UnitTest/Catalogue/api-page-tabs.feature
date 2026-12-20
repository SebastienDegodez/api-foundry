@api-page-tabs
Feature: Karim parcourt la page d'une API par onglets : en-tête, exemples, qualité et opérations Événements

  La page d'une API s'organise en onglets sous son en-tête, comme la maquette (docs/portal/maquettes/portal-sdk.png) :
  « Opérations », « Exemples », « SDK », « Changements », « Qualité ». Un onglet sans contenu n'est pas affiché. Ces
  scénarios lisent ce que Foundry sert à la page : l'en-tête de l'API, les exemples livrés de toutes ses opérations,
  le résumé daté de son audit et ses écarts contrat / trafic par opération, datés, et les opérations Événements d'une
  API qui en déclare (FR-102, FR-104). Comme toute page du portail, elle montre ce que la dernière passe du catalogue a
  gardé, jamais une valeur du trafic, jamais le détail d'un audit, jamais un score ni un verdict.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim lit l'en-tête d'acme-payments : son nom, son protocole, son équipe et sa version
    Given l'API acme-payments 2.3.0, de payments-team, importée dans Microcks
    And une passe du catalogue le 2026-12-09 à 10:40
    When Karim ouvre la page d'acme-payments
    Then l'en-tête de la page montre « acme-payments », le protocole « REST », l'équipe « payments-team » et la version « 2.3.0 »

  @AC-02 @happy-path
  Scenario: S2_Karim lit sous « Exemples » les exemples livrés d'acme-payments, groupés par opération
    Given l'API acme-payments 2.3.0, de payments-team, importée dans Microcks
    And « refund-25-eur » de refunds.create relu par Inès Garnier le 2026-12-08 et livré
    And « capture-full » de payments.capture relu par Inès Garnier le 2026-12-08 et livré
    And « refund-too-high » de refunds.create livré après acceptation par la règle automatique de payments-team
    And une passe du catalogue le 2026-12-09 à 10:40
    When Karim ouvre la page d'acme-payments
    Then les exemples de la page sont groupés par opération :
      | opération        | relus et livrés | acceptés par la règle automatique |
      | refunds.create   | refund-25-eur   | refund-too-high                   |
      | payments.capture | capture-full    |                                   |

  @AC-03 @happy-path
  Scenario: S3_Karim lit sous « Qualité » le résumé daté de l'audit d'acme-payments et ses écarts contrat / trafic par opération
    Given l'API acme-payments 2.3.0, de payments-team, importée dans Microcks
    And le dernier audit d'acme-payments, du 2026-12-09 à 10:20, compte 2 erreurs et 5 avertissements, dont la règle « audit.error-responses » en erreur sur refunds.create
    And le trafic de recette d'acme-payments compté jusqu'au 2026-12-09 à 10:00 montre 1 écart cassant sur refunds.create et 2 écarts non cassants sur payments.capture, dont 1 accepté par payments-team
    And une passe du catalogue le 2026-12-09 à 10:40
    When Karim, de checkout-team, ouvre la page d'acme-payments
    Then la page montre l'audit « 2 erreurs, 5 avertissements », audité le 2026-12-09 à 10:20
    And la page montre les écarts contrat / trafic vérifiés le 2026-12-09 à 10:00, par opération :
      | opération        | cassants | non cassants | acceptés |
      | refunds.create   | 1        | 0            | 0        |
      | payments.capture | 0        | 2            | 1        |
    And la page ne montre ni la règle « audit.error-responses », ni un score, ni un verdict

  @AC-04 @happy-path
  Scenario: S4_Karim voit dans le menu d'orders-events ses opérations Événements, chacune avec son sens
    Given l'API Événements orders-events 1.2.0, de logistics-team, dont Microcks sert les opérations « SUBSCRIBE orders/created » et « PUBLISH orders/cancel »
    And une passe du catalogue le 2026-12-09 à 10:40
    When Karim ouvre la page d'orders-events
    Then le menu de la page liste les opérations Événements :
      | opération             |
      | SUBSCRIBE orders/created |
      | PUBLISH orders/cancel    |
    And l'en-tête de la page montre le protocole « EVENT »
