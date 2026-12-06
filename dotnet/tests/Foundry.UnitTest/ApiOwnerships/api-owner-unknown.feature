@api-ownership @api-owner-unknown
Feature: Une API dont l'importeur a perdu son lien n'est jamais commune par défaut

  Avant chaque import, Microcks oublie les services qu'un importeur a importés et ne les nomme de nouveau que si
  l'import réussit : un import qui échoue (dépôt ou jeton injoignable) laisse l'importeur avec l'URL de son dépôt et
  sans service. Foundry ne rend pas commune une API qu'un tel importeur d'un dépôt lié à une équipe peut importer : son
  propriétaire est inconnu, chaque équipe la lit, aucune ne la modifie (corriger son contrat, proposer ses exemples,
  ouvrir sa pull request) ni ne voit son audit, jusqu'à ce que l'importeur l'importe de nouveau (§11 Isolation). Une API
  qu'aucun importeur d'un dépôt lié ne peut importer reste commune. La lecture des importeurs de Microcks est prouvée
  contre un Microcks en conteneur par les tests de foundry-app.

  Background:
    Given l'administrateur lie les dépôts « payments/* » à payments-team et « shipping/* » à shipping-team
    And ces API importées dans Microcks :
      | API              | dépôt de l'importeur  | labels        |
      | Order API 1.3    | payments/order-api    | domain=orders |
      | Shipping API 1.0 | shipping/shipping-api | domain=orders |
      | Payment API 2.1  |                       |               |

  @AC-07 @error-case
  Scenario: S1_L'API d'un importeur dont le dernier import a échoué a un propriétaire inconnu et ne se modifie pas
    Given Claims API 0.9 importée dans Microcks par l'importeur du dépôt « payments/claims-api », dont le dernier import a échoué
    When payments-team liste les API de Microcks
    Then payments-team voit ces propriétaires :
      | API              | propriétaire  | modifiable |
      | Order API 1.3    | payments-team | oui        |
      | Shipping API 1.0 | shipping-team | non        |
      | Payment API 2.1  | commune       | oui        |
      | Claims API 0.9   | inconnu       | non        |
    When payments-team génère les exemples de Claims API 0.9
    Then la modification est refusée : le propriétaire de Claims API 0.9 est inconnu
    When shipping-team envoie en fichier le contrat de Claims API 0.9
    Then la modification est refusée : le propriétaire de Claims API 0.9 est inconnu
    And payments-team n'a aucune proposition
    And shipping-team n'a aucune proposition
    But payments-team lit le contrat de Claims API 0.9

  @AC-07 @error-case
  Scenario: S2_L'audit d'une API au propriétaire inconnu n'est visible d'aucune équipe
    Given Claims API 0.9 importée dans Microcks par l'importeur du dépôt « payments/claims-api », dont le dernier import a échoué
    When payments-team audite ses contrats
    And shipping-team audite ses contrats
    Then l'audit de payments-team liste Order API 1.3, et Payment API 2.1 marquée commune
    And l'audit de shipping-team liste Shipping API 1.0, et Payment API 2.1 marquée commune

  @AC-07 @edge-case
  Scenario: S3_L'importeur en échec d'un dépôt lié à aucune équipe laisse l'API commune
    Given Claims API 0.9 importée dans Microcks par l'importeur du dépôt « claims/claims-api », dont le dernier import a échoué
    When payments-team liste les API de Microcks
    Then payments-team voit ces propriétaires :
      | API              | propriétaire  | modifiable |
      | Order API 1.3    | payments-team | oui        |
      | Shipping API 1.0 | shipping-team | non        |
      | Payment API 2.1  | commune       | oui        |
      | Claims API 0.9   | commune       | oui        |

  @AC-07 @edge-case
  Scenario: S4_Une API dont un importeur nomme encore le dépôt garde son équipe quand un autre importeur échoue
    Given l'importeur du dépôt « shipping/order-api », qui peut importer Order API 1.3, a échoué son dernier import
    When shipping-team liste les API de Microcks
    Then shipping-team voit ces propriétaires :
      | API              | propriétaire  | modifiable |
      | Order API 1.3    | payments-team | non        |
      | Shipping API 1.0 | shipping-team | oui        |
      | Payment API 2.1  | commune       | oui        |

  @AC-07 @error-case
  Scenario: S5_L'importeur actif en échec d'un dépôt lié à aucune équipe ne rend pas commune l'API qu'un importeur arrêté donne à une équipe
    Given Claims API 0.9 importée dans Microcks par l'importeur du dépôt « claims/claims-api », dont le dernier import a échoué, et nommée par l'importeur arrêté du dépôt « shipping/claims-api »
    When payments-team liste les API de Microcks
    Then payments-team voit ces propriétaires :
      | API              | propriétaire  | modifiable |
      | Order API 1.3    | payments-team | oui        |
      | Shipping API 1.0 | shipping-team | non        |
      | Payment API 2.1  | commune       | oui        |
      | Claims API 0.9   | inconnu       | non        |
