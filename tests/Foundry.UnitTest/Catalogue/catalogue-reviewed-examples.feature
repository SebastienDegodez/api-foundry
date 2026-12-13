@catalogue-reviewed-examples
Feature: Claire voit les exemples relus et livrés d'une opération et leur compte par API

  Claire, QA de payments-team qui écrit ses scénarios de test, retrouve sur la page d'une opération ses exemples nominaux
  et d'erreur relus par l'équipe, avec la technique qui les a produits, la provenance de leurs valeurs et qui les a relus,
  et voit sur la carte de chaque API combien elle en compte, daté de la fusion du dernier (FR-102, FR-104, NFR-02). La
  passe du catalogue lit le journal des exemples livrés de chaque espace d'équipe, jamais les propositions ; un exemple
  n'est livré qu'une fois sa PR mergée. Un exemple accepté par la règle automatique d'une équipe n'est jamais compté
  comme relu : la page le montre à part, « accepté par la règle automatique, non relu ». Aucun exemple n'est libellé
  « vérifié » : aucun n'a encore été rejoué contre le mock.

  Background:
    Given acme-payments v2.3.0, de payments-team, importée dans Microcks, dont l'opération refunds.create
    And le journal des exemples livrés de payments-team, de référence

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Claire voit sur la carte d'acme-payments le compte de ses exemples relus et livrés, daté de la fusion du dernier
    Given 12 exemples d'acme-payments relus par une personne de payments-team et livrés par PR mergée, le dernier livré (PR mergée) le 2026-12-08
    When Claire ouvre le catalogue
    Then la carte d'acme-payments affiche « 12 exemples relus et livrés »
    And le compte porte « au 2026-12-08 »

  @AC-02 @edge-case
  Scenario: S2_Claire ne voit pas compter comme relus les exemples acceptés par la règle automatique de l'équipe
    Given 12 exemples d'acme-payments relus par une personne de payments-team et livrés par PR mergée, le dernier livré (PR mergée) le 2026-12-08
    And 3 exemples d'acme-payments livrés (PR mergée) le 2026-12-10 après acceptation par la règle automatique de payments-team
    When Claire ouvre le catalogue
    Then la carte d'acme-payments affiche « 12 exemples relus et livrés »
    And les 3 exemples acceptés par la règle automatique n'entrent pas dans ce compte

  @AC-03 @happy-path
  Scenario: S3_Claire voit sur la page de refunds.create ses exemples nominal et d'erreur relus, et à part celui de la règle automatique
    Given l'exemple nominal « remboursement-total » de refunds.create, technique « nominal », valeurs tirées du dictionnaire, relu par Inès Garnier le 2026-12-08
    And l'exemple d'erreur « montant-superieur-au-paiement » de refunds.create, réponse 422, technique « erreur déclarée », valeurs fixées par la technique, relu par Inès Garnier le 2026-12-08
    And l'exemple « remboursement-partiel » de refunds.create livré après acceptation par la règle automatique de payments-team
    When Claire ouvre la page de refunds.create
    Then « remboursement-total » est affiché comme nominal, technique « nominal », provenance « dictionnaire », « relu par Inès Garnier le 2026-12-08 »
    And « montant-superieur-au-paiement » est affiché comme erreur 422, technique « erreur déclarée », provenance « technique », « relu par Inès Garnier le 2026-12-08 »
    And « remboursement-partiel » est affiché à part, « accepté par la règle automatique, non relu », sans relecteur

  @AC-04 @edge-case
  Scenario: S4_Claire ne lit « vérifié » ni sur la carte d'acme-payments ni sur la page de refunds.create
    Given 12 exemples d'acme-payments relus par une personne de payments-team et livrés par PR mergée, le dernier livré (PR mergée) le 2026-12-08
    And aucun de ces exemples n'a encore été rejoué contre le mock
    When Claire consulte la carte d'acme-payments et la page de refunds.create
    Then le libellé affiché est « relu et livré »
    And le mot « vérifié » n'apparaît pour aucun de ces exemples

  @AC-05 @edge-case
  Scenario: S5_Claire ne voit ni compté ni montré un exemple dont la PR n'est pas mergée
    Given 12 exemples d'acme-payments relus par une personne de payments-team et livrés par PR mergée, le dernier livré (PR mergée) le 2026-12-08
    And l'exemple « remboursement-en-devise » de refunds.create relu par Inès Garnier dans une PR encore ouverte
    And l'exemple « remboursement-annule » de refunds.create relu par Inès Garnier dans une PR fermée sans fusion
    When Claire ouvre le catalogue puis la page de refunds.create
    Then la carte d'acme-payments affiche toujours « 12 exemples relus et livrés »
    And ni « remboursement-en-devise » ni « remboursement-annule » n'apparaissent sur la page de refunds.create
