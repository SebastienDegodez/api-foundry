@algorithm-catalogue
Feature: Voir le catalogue d'algorithmes de son espace

  Karim ouvre Contexte pour savoir quels algorithmes Foundry utilise pour son équipe : chacun des neuf algorithmes du
  PRD §8, et ceux qu'une entreprise ajoute, est listé avec sa version et son état (E1.12, §19 Contexte, zone 2). Une
  équipe désactive une technique dans .foundry/config.yaml, par la clé disabledAlgorithms : elle ne tourne plus. Les
  autres algorithmes, qu'aucune technique ne sélectionne, restent toujours actifs.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim voit les neuf algorithmes avec leur version, dans l'ordre de l'écran
    Given l'espace « payments-team » sans algorithme désactivé
    When Karim ouvre Contexte dans « payments-team »
    Then la zone des algorithmes liste :
      | algorithme             | version | état          |
      | equivalence.partitions | 1       | activé        |
      | boundary.values        | 1       | activé        |
      | state.transitions      | 1       | activé        |
      | generators.format      | 1       | toujours actif |
      | generators.required    | 1       | toujours actif |
      | path.naming            | 2       | toujours actif |
      | schema.inference       | 1       | toujours actif |
      | diff.classifier        | 1       | toujours actif |
      | traffic.dedup          | 1       | toujours actif |
    And aucun nom de disabledAlgorithms n'est signalé

  @AC-01 @happy-path
  Scenario: S2_Une technique que l'équipe a désactivée est listée comme désactivée
    Given l'espace « payments-team » dont .foundry/config.yaml désactive « state.transitions »
    When Karim ouvre Contexte dans « payments-team »
    Then l'algorithme « state.transitions » est « désactivé »
    And l'algorithme « boundary.values » est « activé »

  @AC-01 @happy-path
  Scenario: S3_Un algorithme qu'une entreprise ajoute est listé après les neuf
    Given l'espace « payments-team » sans algorithme désactivé
    And l'entreprise ajoute l'algorithme « contract.numbers v1 »
    When Karim ouvre Contexte dans « payments-team »
    Then le dernier algorithme listé est « contract.numbers » en version 1

  @isolation @edge-case
  Scenario: S4_La désactivation d'une équipe ne change pas l'état dans l'espace d'une autre
    Given l'espace « payments-team » dont .foundry/config.yaml désactive « boundary.values »
    And l'espace « claims-team » sans algorithme désactivé
    When Karim ouvre Contexte dans « claims-team »
    Then l'algorithme « boundary.values » est « activé »

  @error-case
  Scenario: S5_Un nom inconnu ou un algorithme qu'on ne peut pas désactiver est signalé
    Given l'espace « payments-team » dont .foundry/config.yaml désactive « boundary.vales » et « traffic.dedup »
    When Karim ouvre Contexte dans « payments-team »
    Then l'algorithme « traffic.dedup » est « toujours actif »
    And l'algorithme « boundary.values » est « activé »
    And les noms signalés sont :
      | nom              | raison         |
      | boundary.vales   | inconnu        |
      | traffic.dedup    | toujours actif |
