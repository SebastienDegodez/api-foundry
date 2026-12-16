@catalogue-verified-examples
Feature: Claire distingue les exemples vérifiés dans Microcks de ceux seulement relus, et sait combien une API en compte

  Claire, QA de payments-team qui bâtit ses scénarios à partir des exemples du portail, distingue les exemples relus et
  rejoués avec succès dans Microcks de ceux seulement relus, et sait combien une API en compte (FR-102, FR-104). Un
  exemple vérifié est relu par une personne de l'équipe et son dernier test Microcks a réussi : les deux conditions sont
  exigées, et le dernier test fait foi. Un exemple accepté par la règle automatique d'une équipe n'est jamais vérifié.
  Foundry ne rejoue rien : la passe du projecteur lit dans Microcks le dernier test de chaque exemple livré, puis la
  projection du catalogue en tire l'état de chaque exemple et le compte daté de chaque API.

  Les scénarios entrent par la passe du projecteur, puis par la lecture du catalogue et de la page d'une opération, avec
  le journal des exemples livrés, Microcks, la lecture gardée et les magasins du catalogue en mémoire. Les libellés sont
  ceux du produit, en français. Foundry donne chaque date à l'instant près et la page l'écrit à l'heure de la personne
  (NFR-03) : Claire lit à l'heure UTC, celle des jours et des heures des scénarios.

  Background:
    Given acme-payments v2.3.0, de payments-team, dont les opérations refunds.create et payments.capture
    And sauf mention contraire, chaque exemple est de technique « nominal », aux valeurs tirées du dictionnaire, relu par Inès le 2026-12-02 et livré par une PR mergée le 2026-12-04

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Claire voit refund-25-eur rejoué dans Microcks le 2026-12-08 et « vérifié » sur la page de refunds.create
    Given l'exemple refund-25-eur de refunds.create, relu par Inès et livré
    And Microcks a rejoué refund-25-eur avec succès le 2026-12-08 à 06:10, son dernier test
    When Claire ouvre la page de refunds.create
    Then refund-25-eur porte « Rejoué dans Microcks » avec la date du 2026-12-08
    And refund-25-eur porte le libellé « vérifié », avec sa technique « nominal », la provenance « dictionnaire » et « relu par Inès le 2026-12-02 »

  @AC-03 @edge-case
  Scenario: S2_Claire voit refund-partial, relu mais jamais rejoué, rester « relu et livré » et hors du compte d'exemples vérifiés
    Given acme-payments a 5 exemples relus et livrés dont 3 ont réussi leur dernier test Microcks, le plus récent le 2026-12-08 :
      | exemple         | opération        | dernier test Microcks        |
      | refund-25-eur   | refunds.create   | réussi le 2026-12-08 à 06:10 |
      | refund-full     | refunds.create   | réussi le 2026-12-07 à 18:00 |
      | capture-full    | payments.capture | réussi le 2026-12-06 à 09:00 |
      | refund-partial  | refunds.create   | aucun                        |
      | capture-minimal | payments.capture | aucun                        |
    And refund-partial est un exemple relu et livré d'acme-payments qu'aucun test Microcks n'a encore rejoué
    When Claire ouvre la page de refunds.create
    Then refund-partial porte « relu et livré », sans « Rejoué dans Microcks » ni libellé « vérifié »
    And refund-partial n'entre pas dans le compte d'exemples vérifiés de la carte

  @AC-04 @edge-case
  Scenario: S3_Claire voit refund-over-limit, en échec au dernier test, « relu et livré · dernier test échoué le 2026-12-08 » et non vérifié
    Given l'exemple refund-over-limit de refunds.create, relu le 2026-12-03 et livré
    And Microcks a rejoué refund-over-limit avec succès le 2026-12-05 puis en échec au dernier test du 2026-12-08
    When Claire ouvre la page de refunds.create
    Then refund-over-limit porte « relu et livré · dernier test échoué le 2026-12-08 », sans libellé « vérifié »
    And refund-over-limit n'entre pas dans le compte d'exemples vérifiés de la carte

  @AC-05 @edge-case
  Scenario: S4_Claire voit refund-zero-amount, accepté par la règle automatique, « non relu · rejoué dans Microcks » et jamais vérifié
    Given l'exemple refund-zero-amount de refunds.create, accepté par la règle automatique de payments-team sans relecture et livré
    And Microcks a rejoué refund-zero-amount avec succès le 2026-12-08, son dernier test
    When Claire ouvre la page de refunds.create
    Then refund-zero-amount porte « non relu · rejoué dans Microcks », sans libellé « vérifié »
    And refund-zero-amount n'entre pas dans le compte d'exemples vérifiés de la carte

  @AC-maquette-2 @happy-path
  Scenario: S5_Claire voit les exemples de refunds.create titrés « Exemples vérifiés » quand tous ses exemples relus sont rejoués avec succès
    Given les exemples relus et livrés de refunds.create ont tous réussi leur dernier test Microcks :
      | exemple       | dernier test Microcks        |
      | refund-25-eur | réussi le 2026-12-08 à 06:10 |
      | refund-full   | réussi le 2026-12-07 à 18:00 |
    When Claire ouvre la page de refunds.create
    Then la carte des exemples a pour titre « Exemples vérifiés », avec « 2 exemples · chacun rejoué dans Microcks »
    And refund-25-eur et refund-full portent chacun la pastille « ✓ Rejoué dans Microcks »

  @AC-02 @happy-path
  Scenario: S6_Claire voit sur la carte d'acme-payments « 3 exemples vérifiés », datés du 2026-12-08
    Given acme-payments a 5 exemples relus et livrés dont 3 ont réussi leur dernier test Microcks, le plus récent le 2026-12-08 :
      | exemple         | opération        | dernier test Microcks        |
      | refund-25-eur   | refunds.create   | réussi le 2026-12-08 à 06:10 |
      | refund-full     | refunds.create   | réussi le 2026-12-07 à 18:00 |
      | capture-full    | payments.capture | réussi le 2026-12-06 à 09:00 |
      | refund-partial  | refunds.create   | aucun                        |
      | capture-minimal | payments.capture | aucun                        |
    When Claire regarde la carte d'acme-payments au catalogue
    Then la carte montre « 3 exemples vérifiés »
    And ce compte porte la date du 2026-12-08

  @AC-maquette-1 @happy-path
  Scenario Outline: S7_Claire lit sur la carte de <api> son compte d'exemples vérifiés dans Microcks
    Given <api> v<version>, API <protocole> de payments-team, a <nombre> exemples relus et livrés, tous au dernier test Microcks réussi, le plus récent le 2026-12-08
    When Claire regarde la carte de l'API <api> au catalogue
    Then la carte de l'API <api> montre « <ligne> »
    And ce compte porte la date du 2026-12-08

    Examples:
      | api           | version | protocole  | nombre | ligne                              |
      | acme-payments | 2.3.0   | REST       | 48     | 48 exemples vérifiés dans Microcks |
      | orders-events | 1.2.0   | Événements | 12     | 12 messages exemples vérifiés      |
