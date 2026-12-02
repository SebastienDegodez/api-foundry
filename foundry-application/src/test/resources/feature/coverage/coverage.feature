@coverage
Feature: Voir la couverture par opération et par technique

  Claire, QA de l'équipe paiements, voit la couverture par opération et par technique avant de livrer, afin de voir
  d'un coup d'œil ce qui reste à couvrir (story #62, EP-007-S03, FR-502). C'est la couverture des artefacts produits
  par Foundry, jamais la couverture de tests d'une implémentation (E5.2, principe 7) ; les chiffres par opération sont
  ceux du rapport de la CLI.

  @AC-01 @happy-path
  Scenario: S1_Chaque technique affiche les opérations couvertes sur le total
    Given une proposition sur un contrat de 24 opérations, avec son contrat
    And des exemples « equivalence-partitions » pour 18 opérations et « boundary-values » pour 15 opérations
    When Claire ouvre la couverture
    Then la couverture de « equivalence-partitions » affiche 18 opérations sur 24
    And la couverture de « boundary-values » affiche 15 opérations sur 24

  @AC-01 @edge-case
  Scenario: S2_Un exemple rejeté ne couvre plus son opération
    Given une proposition sur un contrat de 24 opérations, avec son contrat
    And des exemples « equivalence-partitions » pour 18 opérations et « boundary-values » pour 15 opérations
    And Claire rejette l'exemple « boundary-values » de l'opération 1
    When Claire ouvre la couverture
    Then la couverture de « boundary-values » affiche 14 opérations sur 24

  @AC-02 @error-case
  Scenario: S3_Une opération sans exemple d'erreur est signalée sans cas d'erreur
    Given une proposition sur « Payment API 2.1 » dont « DELETE /payments/{paymentId} » n'a qu'un exemple nominal
    And « POST /payments » a un exemple nominal et un exemple « declared-error »
    When Claire ouvre la couverture
    Then l'opération « DELETE /payments/{paymentId} » est signalée sans cas d'erreur
    And l'opération « POST /payments » n'est pas signalée

  @AC-03 @happy-path
  Scenario: S4_La couverture Gherkin affiche les scénarios reliés sur le total
    Given une proposition issue de 12 scénarios dont 9 reliés à une opération du contrat
    When Claire ouvre la couverture
    Then la couverture Gherkin affiche 9 sur 12
