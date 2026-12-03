@contract-audit
Feature: Auditer son contrat

  Inès, propriétaire du contrat Order API, audite les contrats de son équipe par des règles déterministes et versionnées
  qui expliquent chaque constat, afin de corriger les défauts de son contrat avant qu'ils ne gênent ses consommateurs
  (E1.9). Les constats d'un contrat s'exportent en SARIF 2.1.0, lisible par l'onglet de revue de code (E1.19). L'audit
  lit les contrats de l'équipe dans Microcks et dans son dépôt, sans jamais les modifier. Le rapport SARIF lui-même est
  validé contre son schéma par les tests de foundry-infrastructure, et l'écran Audit par ceux de foundry-app.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Une référence vers un schéma inexistant donne une erreur qui nomme la référence et l'opération
    Given Order API 1.3 importée dans Microcks, dont POST /orders référence « #/components/schemas/Adress », un schéma inexistant
    When Inès lance l'audit des contrats de payments-team
    Then une erreur de la règle « audit.references v1 » de la famille validité nomme « #/components/schemas/Adress » à l'opération « POST /orders »

  @AC-02
  Scenario: S2_Un contrat défectueux donne un constat par famille de règles
    Given Order API 1.3 importée dans Microcks, avec une erreur manquante, un exemple absent et un nommage incohérent
    When Inès lance l'audit des contrats de payments-team
    Then l'audit d'Order API 1.3 donne ces constats, dans cet ordre :
      | famille           | règle                    | niveau        | nomme                       | où                                 |
      | validité          | audit.references v1      | erreur        | #/components/schemas/Adress | POST /orders                       |
      | réponses d'erreur | audit.error-responses v1 | erreur        |                             | POST /orders                       |
      | exemples          | audit.examples v1        | avertissement |                             | GET /orders/{orderId}              |
      | nommage           | audit.naming v1          | avertissement | orderId / order_id          | GET /orders/{orderId}, GET /shipments |
    And la liste des contrats audités montre Order API 1.3 de Microcks avec 2 erreurs et 2 avertissements

  @AC-03
  Scenario: S3_Le rapport d'un audit de 4 constats garde l'emplacement de chacun
    Given Order API 1.3 dans le fichier « contracts/order-api.yaml » du dépôt payments/order-api de payments-team
    When Inès lance l'audit des contrats de payments-team
    And Inès exporte le rapport d'audit de « git:contracts/order-api.yaml »
    Then le rapport contient 4 constats, chacun dans l'artefact « contracts/order-api.yaml » à ces lignes :
      | règle                    | lignes |
      | audit.references v1      | 20     |
      | audit.error-responses v1 | 8      |
      | audit.examples v1        | 35     |
      | audit.naming v1          | 38, 56 |

  @AC-03
  Scenario: S4_Un contrat sans défaut donne un rapport sans constat
    Given Payment API 2.1, sans défaut, importée dans Microcks
    When Inès lance l'audit des contrats de payments-team
    Then le rapport de Payment API 2.1 ne contient aucun constat
    And la liste des contrats audités montre Payment API 2.1 de Microcks avec 0 erreur et 0 avertissement

  @isolation
  Scenario: S5_Le dépôt et les audits d'une autre équipe restent invisibles
    Given Order API 1.3 dans le fichier « contracts/order-api.yaml » du dépôt payments/order-api de payments-team
    And claims-team, dont la première configuration nomme aussi le dépôt payments/order-api, qui ne lui est pas lié
    When Inès lance l'audit des contrats de payments-team
    And Karim lance l'audit des contrats de claims-team
    Then claims-team n'a aucun contrat audité et son audit n'a jamais lu le dépôt payments/order-api
    And l'audit de « git:contracts/order-api.yaml » est introuvable pour claims-team

  @error-case
  Scenario: S6_Microcks injoignable n'empêche pas l'audit des contrats du dépôt
    Given Order API 1.3 dans le fichier « contracts/order-api.yaml » du dépôt payments/order-api de payments-team
    And Microcks qui ne répond plus
    When Inès lance l'audit des contrats de payments-team
    Then l'audit signale Microcks injoignable
    And la liste des contrats audités montre Order API 1.3 de git avec 2 erreurs et 2 avertissements

  @determinism
  Scenario: S7_Le même contrat audité deux fois donne les mêmes constats
    Given Order API 1.3 importée dans Microcks, avec une erreur manquante, un exemple absent et un nommage incohérent
    When Inès lance l'audit des contrats de payments-team
    And Inès relance l'audit des contrats de payments-team
    Then l'audit d'Order API 1.3 donne les mêmes constats qu'au premier passage

  @error-case
  Scenario: S8_Un contrat dont la lecture échoue n'empêche pas l'audit des autres
    Given Payment API 2.1, sans défaut, importée dans Microcks
    And un contrat importé dans Microcks dont la lecture échoue
    When Inès lance l'audit des contrats de payments-team
    Then la liste des contrats audités montre Payment API 2.1 de Microcks avec 0 erreur et 0 avertissement
    And la liste des contrats audités de payments-team compte 1 contrat

  @isolation
  Scenario: S9_Un dépôt que l'administrateur ne lie plus à l'équipe ne laisse aucun audit
    Given Order API 1.3 dans le fichier « contracts/order-api.yaml » du dépôt payments/order-api de payments-team
    When Inès lance l'audit des contrats de payments-team
    And l'administrateur ne lie plus le dépôt payments/order-api à payments-team
    And Inès relance l'audit des contrats de payments-team
    Then l'audit de « git:contracts/order-api.yaml » est introuvable pour payments-team
    And la liste des contrats audités de payments-team compte 0 contrat

  @error-case
  Scenario: S10_Microcks injoignable garde le dernier audit de ses contrats
    Given Order API 1.3 importée dans Microcks, avec une erreur manquante, un exemple absent et un nommage incohérent
    When Inès lance l'audit des contrats de payments-team
    And Microcks qui ne répond plus
    And Inès relance l'audit des contrats de payments-team
    Then l'audit signale Microcks injoignable
    And la liste des contrats audités montre Order API 1.3 de Microcks avec 2 erreurs et 2 avertissements
