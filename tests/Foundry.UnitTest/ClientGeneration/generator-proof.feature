@generator-proof
Feature: Savoir que la version de Kiota qui produit le client a été éprouvée, sur quel contrat et quand

  Karim, développeur du service checkout, génère le client typé d'acme-payments avec le Kiota que Foundry épingle. Le job
  de preuve de la CI d'API Foundry a fait générer par cette version le client complet du contrat de référence
  order-api-1.3, l'a publié en Native AOT et l'a appelé avec ses 12 exemples vérifiés contre le mock Microcks ; à chaque
  succès sur la branche principale il publie la version de Kiota et la date (FR-404). L'onglet « SDK » montre la preuve
  de la version épinglée, jamais celle d'une autre version, et la signale ancienne au-delà du seuil d'ancienneté du
  portail.

  Chaque langage a sa preuve : le code Python et le code Java sont appelés avec les mêmes exemples et passent le même
  contrat hostile (FR-408), chacun dans son job. Tant que la version épinglée n'est pas éprouvée dans un langage, l'onglet
  le dit et en donne quand même la commande (FR-410, FR-411) ; un langage qui échoue ne change rien pour les autres. L'onglet
  redit aussi ce que Kiota annonce de la maturité de chaque langage.

  Background:
    Given Foundry épingle Kiota et le seuil d'ancienneté du portail est de 7 jours

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_La preuve de la version épinglée dit sur quel contrat de référence et combien d'exemples Kiota a été éprouvé
    Given la preuve de la version épinglée a réussi le 2026-12-08 à 06:00 sur order-api-1.3 avec 12 exemples vérifiés
    When Karim lit le générateur de l'onglet « SDK » le 2026-12-09 à 10:00
    Then le générateur est « Kiota » à sa version épinglée
    And il est éprouvé le 2026-12-08 à 06:00 sur order-api-1.3 avec 12 exemples vérifiés, preuve récente

  @AC-02 @error-path
  Scenario: S2_La preuve d'une autre version de Kiota n'est pas celle de la version épinglée
    Given la preuve de Kiota 1.39.0 a réussi le 2026-12-08 à 06:00 sur order-api-1.3 avec 12 exemples vérifiés
    When Karim lit le générateur de l'onglet « SDK » le 2026-12-09 à 10:00
    Then le générateur est « Kiota » à sa version épinglée
    And aucune preuve n'est montrée

  @AC-01 @edge-case
  Scenario: S3_Avant la première preuve, aucune preuve n'est montrée
    Given aucune preuve n'a encore été publiée
    When Karim lit le générateur de l'onglet « SDK » le 2026-12-09 à 10:00
    Then aucune preuve n'est montrée

  @Q2 @edge-case
  Scenario Outline: S4_Une preuve plus ancienne que le seuil d'ancienneté est signalée ancienne
    Given la preuve de la version épinglée a réussi le 2026-12-08 à 06:00 sur order-api-1.3 avec 12 exemples vérifiés
    When Karim lit le générateur de l'onglet « SDK » le <jour>
    Then la preuve est <état>

    Examples:
      | jour                | état     |
      | 2026-12-15 à 06:00  | récente  |
      | 2026-12-15 à 06:01  | ancienne |

  @AC-01 @error-path
  Scenario Outline: S5_Un langage dont la version épinglée n'a jamais été éprouvée est proposé, non éprouvé
    Given aucune preuve n'a encore été publiée
    When Karim lit le générateur de l'onglet « SDK » le 2026-12-09 à 10:00
    Then « <langage> » est non éprouvé, avec sa commande

    Examples:
      | langage    |
      | python     |
      | java       |
      | typescript |
      | go         |
      | php        |
      | ruby       |
      | dart       |

  @AC-02 @happy-path
  Scenario Outline: S6_Une fois la preuve passée, le langage est éprouvé, avec ses paquets et la commande à copier
    Given la preuve de la version épinglée a réussi en « <langage> » le 2026-12-08 à 06:00 sur order-api-1.3 avec 12 exemples vérifiés
    When Karim lit le générateur de l'onglet « SDK » le 2026-12-09 à 10:00
    Then « <langage> » est éprouvé le 2026-12-08 à 06:00 sur order-api-1.3 avec 12 exemples vérifiés
    And ses paquets sont ceux que liste Kiota, dont « <paquet> »
    And la commande de « refunds.create » d'« acme-payments » est « foundry client generate acme-payments --ops refunds.create --lang <langage> »
    And la commande du client entier d'« acme-payments » est « foundry client generate acme-payments --lang <langage> »

    Examples:
      | langage | paquet                                             |
      | python  | microsoft-kiota-bundle                             |
      | java    | com.microsoft.kiota:microsoft-kiota-bundle         |

  @AC-04 @error-path
  Scenario Outline: S7_La preuve d'une autre version de Kiota n'éprouve pas le langage
    Given la preuve de Kiota 1.39.0 a réussi en « <langage> » le 2026-12-08 à 06:00 sur order-api-1.3 avec 12 exemples vérifiés
    When Karim lit le générateur de l'onglet « SDK » le 2026-12-09 à 10:00
    Then « <langage> » est non éprouvé, avec sa commande

    Examples:
      | langage    |
      | python     |
      | java       |
      | typescript |
      | go         |
      | php        |
      | ruby       |
      | dart       |

  @AC-01 @AC-02 @edge-case
  Scenario Outline: S8_Un langage non éprouvé ne cache ni ne bloque l'état des autres
    Given la preuve de la version épinglée a réussi en « csharp » le 2026-12-08 à 06:00 sur order-api-1.3 avec 12 exemples vérifiés
    And la preuve de la version épinglée a réussi en « <éprouvé> » le 2026-12-08 à 06:00 sur order-api-1.3 avec 12 exemples vérifiés
    And <état> en « <non éprouvé> »
    When Karim lit le générateur de l'onglet « SDK » le 2026-12-09 à 10:00
    Then les langages sont « csharp, java, python, typescript, go, php, ruby, dart »
    And « csharp » est éprouvé le 2026-12-08 à 06:00 sur order-api-1.3 avec 12 exemples vérifiés
    And « <éprouvé> » est éprouvé le 2026-12-08 à 06:00 sur order-api-1.3 avec 12 exemples vérifiés
    And « <non éprouvé> » est non éprouvé, avec sa commande

    Examples:
      | éprouvé | non éprouvé | état                                      |
      | java    | python      | aucune preuve n'a été publiée             |
      | python  | java        | aucune preuve n'a été publiée             |
      | java    | python      | la preuve publiée est illisible           |
      | python  | java        | la preuve publiée est celle d'un autre langage |

  @AC-02 @edge-case
  Scenario: S9_Une preuve ancienne laisse le langage éprouvé et le dit
    Given la preuve de la version épinglée a réussi en « python » le 2026-12-08 à 06:00 sur order-api-1.3 avec 12 exemples vérifiés
    When Karim lit le générateur de l'onglet « SDK » le 2026-12-20 à 10:00
    Then « python » est éprouvé, sa preuve ancienne

  @AC-01 @happy-path
  Scenario: S10_Les huit langages de Kiota sont proposés, .NET d'abord, quand aucune preuve n'est embarquée
    Given aucune preuve n'a encore été publiée
    When Karim lit le générateur de l'onglet « SDK » le 2026-12-09 à 10:00
    Then aucune preuve n'est montrée
    And les langages sont « csharp, java, python, typescript, go, php, ruby, dart »
    And la commande du client entier d'« acme-payments » en « csharp » est « foundry client generate acme-payments --lang csharp »
    And la commande du client entier d'« acme-payments » en « typescript » est « foundry client generate acme-payments --lang typescript »

  @AC-03 @happy-path
  Scenario Outline: S11_La maturité d'un langage est celle que Kiota annonce
    Given aucune preuve n'a encore été publiée
    When Karim lit le générateur de l'onglet « SDK » le 2026-12-09 à 10:00
    Then Kiota annonce « <langage> » en « <maturité> »

    Examples:
      | langage    | maturité     |
      | csharp     | stable       |
      | java       | stable       |
      | python     | stable       |
      | typescript | préversion   |
      | go         | stable       |
      | php        | stable       |
      | ruby       | préversion   |
      | dart       | expérimental |
