@api-ownership
Feature: Une API appartient à l'équipe de son dépôt

  Le dépôt appartient à l'équipe : l'administrateur lie chaque dépôt à une équipe (foundry.github.team-bindings,
  foundry.azure-devops.team-bindings, §11 Isolation). Une API appartient à l'équipe à laquelle est lié le dépôt que lit l'importeur de son artefact principal
  dans Microcks. Chaque équipe voit chaque API ; seule l'équipe propriétaire la modifie (corriger son contrat, proposer
  ses exemples, ouvrir sa pull request) et voit son audit. Une API importée sans dépôt, ou depuis un dépôt lié à aucune
  équipe, est sans propriétaire : aucune équipe ne la modifie ni ne voit son audit ou ses labels (A4.2). Les labels de
  Microcks ne servent qu'à filtrer. Un dépôt GitHub ou Azure DevOps se nomme sans tenir compte de la casse ; un
  importeur d'un autre hôte (GitLab, un serveur HTTP) ne nomme aucun dépôt : son API est sans propriétaire. La lecture des importeurs de Microcks est prouvée contre un Microcks en conteneur
  par les tests de foundry-app.

  Background:
    Given l'administrateur lie les dépôts « payments/* » à payments-team et « shipping/* » à shipping-team
    And ces API importées dans Microcks :
      | API              | dépôt de l'importeur  | labels        |
      | Order API 1.3    | payments/order-api    | domain=orders |
      | Shipping API 1.0 | shipping/shipping-api | domain=orders |
      | Payment API 2.1  |                       |               |

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Chaque équipe voit chaque API, avec son équipe propriétaire et ses labels
    When payments-team liste les API de Microcks
    Then payments-team voit ces API :
      | API              | propriétaire  | modifiable | labels        |
      | Order API 1.3    | payments-team | oui        | domain=orders |
      | Shipping API 1.0 | shipping-team | non        | domain=orders |
      | Payment API 2.1  | aucun         | non        |               |

  @AC-02 @error-case
  Scenario: S2_payments-team ne propose pas d'exemples pour l'API de shipping-team
    When payments-team génère les exemples de Shipping API 1.0
    Then la génération est refusée : Shipping API 1.0 appartient à shipping-team
    And payments-team n'a aucune proposition

  @AC-03 @error-case
  Scenario: S3_Une API sans propriétaire n'est modifiée par aucune équipe
    When payments-team génère les exemples de Payment API 2.1
    Then la modification est refusée : Payment API 2.1 n'a pas de propriétaire
    When shipping-team envoie en fichier le contrat de Payment API 2.1
    Then la modification est refusée : Payment API 2.1 n'a pas de propriétaire
    And payments-team n'a aucune proposition
    And shipping-team n'a aucune proposition

  @AC-04 @happy-path
  Scenario: S4_L'audit d'une API n'est visible que de son équipe ; celui d'une API sans propriétaire, d'aucune
    When payments-team audite ses contrats
    And shipping-team audite ses contrats
    Then l'audit de payments-team liste Order API 1.3 seule
    And l'audit de shipping-team liste Shipping API 1.0 seule
    And payments-team ne trouve pas l'audit de Shipping API 1.0

  @AC-05 @error-case
  Scenario: S5_Une API passée à une autre équipe depuis son audit ne se corrige plus
    Given un importeur de Microcks importe désormais Payment API 2.1 depuis le dépôt « payments/payment-api »
    And payments-team a audité ses contrats
    And un importeur de Microcks importe désormais Payment API 2.1 depuis le dépôt « shipping/payment-api »
    When payments-team demande la correction de Payment API 2.1
    Then l'audit de payments-team ne liste plus Payment API 2.1
    And la correction est refusée comme celle d'un audit absent

  @AC-06 @edge-case
  Scenario: S6_Le lien le plus précis désigne l'équipe ; un dépôt lié à aucune équipe donne une API sans propriétaire
    Given l'administrateur lie aussi le dépôt « payments/order-api » à orders-team
    And Claims API 0.9 importée dans Microcks depuis le dépôt « claims/claims-api »
    When payments-team liste les API de Microcks
    Then payments-team voit ces API :
      | API              | propriétaire  | modifiable | labels        |
      | Order API 1.3    | orders-team   | non        | domain=orders |
      | Shipping API 1.0 | shipping-team | non        | domain=orders |
      | Payment API 2.1  | aucun         | non        |               |
      | Claims API 0.9   | aucun         | non        |               |

  @AC-02 @error-case
  Scenario: S7_Un fichier envoyé ou des scénarios d'une API d'une autre équipe ne donnent pas d'exemples
    When shipping-team envoie le contrat d'Order API 1.3 en fichier
    Then la génération est refusée : Order API 1.3 appartient à payments-team
    When shipping-team envoie le contrat d'Order API 1.3 avec ses scénarios Gherkin
    Then la génération est refusée : Order API 1.3 appartient à payments-team
    And shipping-team n'a aucune proposition

  @AC-03 @happy-path
  Scenario: S8_Le fichier d'une API que Microcks ne connaît pas reste celui de l'équipe
    When shipping-team envoie le contrat de Claims API 0.9 en fichier
    Then shipping-team a une proposition de Claims API 0.9

  @AC-06 @edge-case
  Scenario: S9_Deux importeurs actifs de dépôts d'équipes différentes donnent l'API aux deux équipes
    Given un second importeur actif de Microcks importe aussi Order API 1.3 depuis le dépôt « shipping/order-api »
    When payments-team liste les API de Microcks
    Then payments-team voit ces API :
      | API              | propriétaire                | modifiable | labels        |
      | Order API 1.3    | payments-team,shipping-team | oui        | domain=orders |
      | Shipping API 1.0 | shipping-team               | non        | domain=orders |
      | Payment API 2.1  | aucun                       | non        |               |

  @AC-01 @happy-path
  Scenario: S10_Une API importée d'un dépôt Azure DevOps appartient à l'équipe liée à son organisation
    Given l'administrateur lie les dépôts Azure DevOps « contoso/* » à claims-team
    And Claims API 0.9 importée dans Microcks depuis le dépôt Azure DevOps « contoso/Claims/claims-api »
    When payments-team liste les API de Microcks
    Then payments-team voit ces API :
      | API              | propriétaire  | modifiable | labels        |
      | Order API 1.3    | payments-team | oui        | domain=orders |
      | Shipping API 1.0 | shipping-team | non        | domain=orders |
      | Payment API 2.1  | aucun         | non        |               |
      | Claims API 0.9   | claims-team   | non        |               |
    When payments-team génère les exemples de Claims API 0.9
    Then la génération est refusée : Claims API 0.9 appartient à claims-team

  @AC-06 @edge-case
  Scenario: S11_Azure DevOps compare les noms sans tenir compte de la casse
    Given l'administrateur lie les dépôts Azure DevOps « Contoso/Claims/Claims-API » à claims-team
    And Claims API 0.9 importée dans Microcks depuis le dépôt Azure DevOps « CONTOSO/claims/claims-api »
    When claims-team liste les API de Microcks
    Then claims-team voit ces API :
      | API              | propriétaire  | modifiable | labels        |
      | Order API 1.3    | payments-team | non        | domain=orders |
      | Shipping API 1.0 | shipping-team | non        | domain=orders |
      | Payment API 2.1  | aucun         | non        |               |
      | Claims API 0.9   | claims-team   | oui        |               |

  @AC-06 @edge-case
  Scenario: S12_Un dépôt Azure DevOps n'est jamais le dépôt GitHub aux segments semblables
    Given Claims API 0.9 importée dans Microcks depuis le dépôt Azure DevOps « payments/order-api/order-api »
    When payments-team liste les API de Microcks
    Then payments-team voit ces API :
      | API              | propriétaire  | modifiable | labels        |
      | Order API 1.3    | payments-team | oui        | domain=orders |
      | Shipping API 1.0 | shipping-team | non        | domain=orders |
      | Payment API 2.1  | aucun         | non        |               |
      | Claims API 0.9   | aucun         | non        |               |

  @AC-02 @error-case
  Scenario: S13_L'IA ne comble pas les manques d'une API d'une autre équipe, importée ou envoyée en fichier
    When payments-team fait combler par l'IA les manques de Shipping API 1.0
    Then la génération est refusée : Shipping API 1.0 appartient à shipping-team
    When shipping-team fait combler par l'IA les manques du contrat d'Order API 1.3 envoyé en fichier
    Then la génération est refusée : Order API 1.3 appartient à payments-team
    And aucun manque n'est demandé à l'IA
