@delivered-examples-in-microcks
Feature: Lire dans Microcks les exemples livrés importés et le résultat de leur dernier test

  Inès, propriétaire de l'API acme-payments chez payments-team, voit dans l'espace de son équipe, pour chaque exemple
  livré, s'il est importé dans Microcks et le résultat daté de son dernier test, avant que le portail l'annonce comme
  vérifié (FR-104, NFR-03). Foundry ne fait que lire Microcks, avec son compte de service en lecture seule : la CI de
  l'équipe lance les tests, Foundry n'en lance aucun et n'écrit rien dans Microcks. Seule la passe du projecteur lit
  Microcks ; l'espace d'équipe montre ce que la dernière passe a lu, daté, et le signale « ancienne » au-delà du seuil
  d'ancienneté de l'instance, le même que celui du catalogue.

  Les scénarios entrent par la passe du projecteur et par la lecture des exemples livrés de l'espace d'équipe, avec le
  journal des exemples livrés, un Microcks, la lecture gardée et une horloge en mémoire. Un exemple se lit « état dans
  Microcks · dernier test », avec les libellés français du produit ; les dates et heures sont en UTC. Le journal des
  exemples livrés de payments-team porte, sauf mention contraire, les exemples ci-dessous, chacun livré par sa PR.

  Background:
    Given le journal des exemples livrés de payments-team porte ces exemples :
      | exemple                 | API           | version | opération      | relu par | PR  | état de la PR |
      | remboursement-nominal   | acme-payments | 2.3.0   | refunds.create | Inès     | 212 | fusionnée     |
      | devise-inconnue         | acme-payments | 2.3.0   | refunds.create | Inès     | 213 | fusionnée     |
      | remboursement-en-double | acme-payments | 2.3.0   | refunds.create | Inès     | 214 | fusionnée     |
      | remboursement-partiel   | acme-payments | 2.3.0   | refunds.create | Inès     | 215 | ouverte       |
    And le seuil d'ancienneté de l'instance est de 7 jours

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Inès voit « remboursement-nominal » importé dans Microcks et son dernier test réussi, daté
    Given Microcks a importé pour acme-payments 2.3.0 sur refunds.create « remboursement-nominal », « devise-inconnue » et « remboursement-en-double »
    And Microcks a rejoué « remboursement-nominal » avec succès le 2027-01-06 à 09:12
    And la passe du projecteur a lu Microcks le 2027-01-06 à 09:20
    When Inès ouvre les exemples livrés de son espace d'équipe le 2027-01-06 à 09:30
    Then « remboursement-nominal » porte « importé dans Microcks »
    And « remboursement-nominal » porte « dernier test réussi le 2027-01-06 à 09:12 »

  @AC-02 @edge-case
  Scenario: S2_Seul le dernier test de « devise-inconnue » compte, même en échec
    Given Microcks a importé pour acme-payments 2.3.0 sur refunds.create « remboursement-nominal », « devise-inconnue » et « remboursement-en-double »
    And Microcks a rejoué « devise-inconnue » avec succès le 2027-01-06 à 10:00
    And Microcks a rejoué « devise-inconnue » en échec le 2027-01-07 à 14:03
    And la passe du projecteur a lu Microcks le 2027-01-07 à 14:30
    When Inès ouvre les exemples livrés de son espace d'équipe le 2027-01-07 à 15:00
    Then « devise-inconnue » porte « dernier test échoué le 2027-01-07 à 14:03 »
    And « devise-inconnue » ne porte pas « dernier test réussi »

  @AC-03 @edge-case
  Scenario: S3_« remboursement-partiel », que Microcks ne connaît pas, est montré non importé et sans test
    Given Microcks a importé pour acme-payments 2.3.0 sur refunds.create « remboursement-nominal », « devise-inconnue » et « remboursement-en-double »
    And la passe du projecteur a lu Microcks le 2027-01-06 à 09:20
    When Inès ouvre les exemples livrés de son espace d'équipe le 2027-01-06 à 09:30
    Then « remboursement-partiel » porte « pas encore importé dans Microcks »
    And aucun résultat de test n'est affiché pour « remboursement-partiel »

  @AC-04 @edge-case
  Scenario: S4_« remboursement-en-double », importé mais jamais rejoué, est montré jamais testé
    Given Microcks a importé pour acme-payments 2.3.0 sur refunds.create « remboursement-nominal », « devise-inconnue » et « remboursement-en-double »
    And Microcks a rejoué « remboursement-nominal » avec succès le 2027-01-06 à 09:12
    And la passe du projecteur a lu Microcks le 2027-01-06 à 09:20
    When Inès ouvre les exemples livrés de son espace d'équipe le 2027-01-06 à 09:30
    Then « remboursement-en-double » porte « importé dans Microcks, jamais testé »
    And aucun résultat de test n'est affiché pour « remboursement-en-double »

  @AC-05 @error-case
  Scenario: S5_Microcks arrêté depuis 8 jours : le dernier état lu est gardé, daté et signalé « ancienne »
    Given Microcks a importé pour acme-payments 2.3.0 sur refunds.create « remboursement-nominal », « devise-inconnue » et « remboursement-en-double »
    And Microcks a rejoué « remboursement-nominal » avec succès le 2027-01-06 à 09:12
    And la passe du projecteur a lu Microcks le 2027-01-07 à 08:00
    And Microcks est arrêté depuis le 2027-01-07 à 09:00
    And la passe du projecteur a tenté de lire Microcks le 2027-01-15 à 08:00
    When Inès ouvre les exemples livrés de son espace d'équipe le 2027-01-15 à 09:00
    Then « remboursement-nominal » porte « dernier test réussi le 2027-01-06 à 09:12 »
    And les exemples livrés portent la date de la dernière lecture de Microcks, 2027-01-07
    And l'état lu dans Microcks porte la mention « ancienne »

  @AC-06 @edge-case
  Scenario: S6_« remboursement-nominal », livré pour v2.3.0, n'est pas montré importé dans v2.4.0 qui ne le porte pas
    Given Microcks a importé pour acme-payments 2.3.0 sur refunds.create « remboursement-nominal », « devise-inconnue » et « remboursement-en-double »
    And Microcks a rejoué « remboursement-nominal » avec succès le 2027-01-06 à 09:12
    And Microcks a importé pour acme-payments 2.4.0 sur refunds.create « devise-inconnue »
    And la passe du projecteur a lu Microcks le 2027-01-08 à 09:00
    When Inès ouvre les exemples livrés de son espace d'équipe le 2027-01-08 à 09:30
    Then « remboursement-nominal » porte « livré pour v2.3.0, pas encore importé dans v2.4.0 »
    And aucun résultat de test n'est affiché pour « remboursement-nominal »

  @AC-07 @edge-case
  Scenario: S7_« remboursement-manuel », importé dans Microcks hors du journal, n'est pas montré
    Given Microcks a importé pour acme-payments 2.3.0 sur refunds.create « remboursement-nominal », « devise-inconnue », « remboursement-en-double » et « remboursement-manuel »
    And la passe du projecteur a lu Microcks le 2027-01-06 à 09:20
    When Inès ouvre les exemples livrés de son espace d'équipe le 2027-01-06 à 09:30
    Then les exemples livrés ne montrent pas « remboursement-manuel »
