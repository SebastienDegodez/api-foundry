@contract-audit
Feature: Auditer son contrat

  Inès, propriétaire du contrat Order API, audite les contrats de son équipe par des règles déterministes et versionnées
  qui expliquent chaque constat, afin de corriger les défauts de son contrat avant qu'ils ne gênent ses consommateurs
  (E1.9). Les constats d'un contrat s'exportent en SARIF 2.1.0, lisible par l'onglet de revue de code (E1.19). L'audit
  lit les contrats de l'équipe dans Microcks et dans son dépôt, sans jamais les modifier. Le rapport SARIF lui-même est
  validé contre son schéma par les tests de foundry-infrastructure, et l'écran Audit par ceux de foundry-app. Chaque
  équipe règle ses règles dans .foundry/rules/audit.yaml : erreur, avertissement ou désactivée, et active si elle veut le
  jeu « security » inspiré de l'OWASP API Top 10 (E1.18) ; sans ce fichier, elle audite avec « foundry v1 ». L'audit
  nomme aussi chaque réponse d'erreur attendue que le contrat ne déclare pas : 404 pour une ressource identifiée dans le
  chemin, 400 pour un corps de requête contraint, 401 sous un schéma de sécurité et 403 quand il porte des scopes.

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
    And l'audit signale « microcks:Broken API-1.0.yaml » écarté de l'audit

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

  @AC-01 @team-rules
  Scenario: S11_La même règle donne une erreur chez payments-team et un avertissement chez claims-team
    Given Order API 1.3 dans le fichier « contracts/order-api.yaml » du dépôt payments/order-api de payments-team
    And le même contrat dans le fichier « contracts/order-api.yaml » du dépôt claims/order-api de claims-team
    And payments-team règle « audit.error-responses » en erreur dans .foundry/rules/audit.yaml, version 3
    And claims-team règle « audit.error-responses » en avertissement dans .foundry/rules/audit.yaml, version 1
    When Inès lance l'audit des contrats de payments-team
    And Karim lance l'audit des contrats de claims-team
    Then payments-team voit la règle « audit.error-responses v1 » en erreur, avec le jeu de règles « payments-team v3 »
    And claims-team voit la règle « audit.error-responses v1 » en avertissement, avec le jeu de règles « claims-team v1 »

  @AC-02 @team-rules
  Scenario: S12_Le jeu sécurité cite la catégorie OWASP d'une opération sans schéma de sécurité
    Given Claims API 0.9 importée dans Microcks, dont l'opération GET /claims/{claimId} ne déclare aucun schéma de sécurité
    And payments-team active le jeu « security » dans .foundry/rules/audit.yaml, version 1
    When Inès lance l'audit des contrats de payments-team
    Then une erreur de la règle « security.authentication v1 » cite « API2:2023 » à l'opération « GET /claims/{claimId} »
    And le jeu de règles de payments-team couvre les 10 catégories de l'OWASP API Top 10, de API1:2023 à API10:2023

  @AC-03 @team-rules
  Scenario: S13_Une règle désactivée ne donne aucun constat et l'audit compte les règles désactivées
    Given Order API 1.3 importée dans Microcks, avec une erreur manquante, un exemple absent et un nommage incohérent
    And payments-team règle « audit.naming » en désactivée dans .foundry/rules/audit.yaml, version 2
    When Inès lance l'audit des contrats de payments-team
    Then l'audit d'Order API 1.3 ne donne aucun constat de la règle « audit.naming »
    And l'audit indique 1 règle désactivée
    And la liste des contrats audités montre Order API 1.3 de Microcks avec 2 erreurs et 1 avertissement

  @error-case @team-rules
  Scenario: S14_Une règle inconnue dans la configuration de l'équipe est refusée en la nommant
    Given Order API 1.3 importée dans Microcks, avec une erreur manquante, un exemple absent et un nommage incohérent
    And payments-team règle « audit.nameing » en désactivée dans .foundry/rules/audit.yaml, version 2
    When Inès tente l'audit des contrats de payments-team
    Then l'audit est refusé en nommant « audit.nameing »
    And l'audit de « microcks:Order API-1.3.yaml » est introuvable pour payments-team

  @AC-03 @team-rules
  Scenario: S15_La liste des audits nomme le jeu de règles qui les a produits, même après un changement des règles
    Given Order API 1.3 importée dans Microcks, avec une erreur manquante, un exemple absent et un nommage incohérent
    And payments-team règle « audit.naming » en désactivée dans .foundry/rules/audit.yaml, version 2
    And Inès lance l'audit des contrats de payments-team
    When payments-team règle « audit.naming » en avertissement dans .foundry/rules/audit.yaml, version 3
    Then la liste des contrats audités de payments-team nomme le jeu de règles « payments-team v2 » avec 1 règle désactivée
    When payments-team règle « audit.nameing » en désactivée dans .foundry/rules/audit.yaml, version 4
    Then la liste des contrats audités de payments-team nomme le jeu de règles « payments-team v2 » avec 1 règle désactivée
    And la liste des contrats audités montre Order API 1.3 de Microcks avec 2 erreurs et 1 avertissement

  @rules
  Scenario: S10_Le dépôt de l'équipe est la source primaire d'une API aussi importée dans Microcks
    Given Order API 1.3 importée dans Microcks, avec une erreur manquante, un exemple absent et un nommage incohérent
    And Order API 1.3 dans le fichier « contracts/order-api.yaml » du dépôt payments/order-api de payments-team
    And Payment API 2.1, sans défaut, importée dans Microcks
    When Inès lance l'audit des contrats de payments-team
    Then la liste des contrats audités donne à chaque source sa part :
      | contrat                       | part      |
      | microcks:Order API-1.3.yaml   | secondary |
      | git:contracts/order-api.yaml  | primary   |
      | microcks:Payment API-2.1.yaml | primary   |


  @AC-01 @expected-errors @happy-path
  Scenario: S16_Une ressource identifiée dans le chemin sans réponse 404 donne un constat « 404 attendue »
    Given Customer Accounts 1.0 importée dans Microcks, dont GET /customers/by-siren/{siren} ne déclare que 200 et 400
    When Karim lance l'audit des contrats de claims-team
    Then l'audit de claims-team donne ces constats d'erreur attendue :
      | famille           | règle                    | niveau        | cite         | où                              |
      | réponses d'erreur | audit.expected-errors v1 | avertissement | 404 attendue | GET /customers/by-siren/{siren} |

  @AC-02 @expected-errors @happy-path
  Scenario: S17_Un corps de requête contraint sans réponse 400 donne un constat « 400 attendue »
    Given API Pastry 2.0 importée dans Microcks, dont PATCH /pastry/{name} reçoit un corps à champs requis et déclare 200 et 404, sans réponse 400
    When Karim lance l'audit des contrats de claims-team
    Then l'audit de claims-team donne ces constats d'erreur attendue :
      | famille           | règle                    | niveau        | cite         | où                   |
      | réponses d'erreur | audit.expected-errors v1 | avertissement | 400 attendue | PATCH /pastry/{name} |

  @AC-03 @expected-errors @happy-path
  Scenario: S18_Une opération sous un schéma OAuth2 à scopes sans 401 ni 403 donne deux constats
    Given Claims and Contracts 1.0 importée dans Microcks, dont GET /claims est couverte par un schéma de sécurité OAuth2 à scopes et ne déclare ni 401 ni 403
    When Karim lance l'audit des contrats de claims-team
    Then l'audit de claims-team donne ces constats d'erreur attendue :
      | famille           | règle                    | niveau        | cite         | où         |
      | réponses d'erreur | audit.expected-errors v1 | avertissement | 401 attendue | GET /claims  |
      | réponses d'erreur | audit.expected-errors v1 | avertissement | 403 attendue | GET /claims  |

  @AC-03 @expected-errors @edge-case
  Scenario: S19_Une opération sous un schéma de sécurité sans scope n'attend que la 401
    Given Claims and Contracts 1.0 importée dans Microcks, dont GET /claims est couverte par un schéma de sécurité sans scope et ne déclare ni 401 ni 403
    When Karim lance l'audit des contrats de claims-team
    Then l'audit de claims-team donne ces constats d'erreur attendue :
      | famille           | règle                    | niveau        | cite         | où         |
      | réponses d'erreur | audit.expected-errors v1 | avertissement | 401 attendue | GET /claims  |

  @AC-04 @expected-errors @edge-case
  Scenario: S20_Une erreur attendue déjà déclarée, ou une opération sans paramètre de chemin, sans corps ni sécurité, ne donne aucun constat
    Given Claims and Contracts 1.0 importée dans Microcks, dont GET /customers/{customerId}/open-items déclare déjà 404 et GET /status n'a ni paramètre de chemin, ni corps, ni sécurité
    When Karim lance l'audit des contrats de claims-team
    Then l'audit de claims-team ne donne aucun constat d'erreur attendue, ni à « GET /customers/{customerId}/open-items » ni à « GET /status »

  @AC-05 @expected-errors @team-rules
  Scenario Outline: S21_Le niveau des erreurs attendues se règle par équipe, comme pour les autres règles
    Given Customer Accounts 1.0 importée dans Microcks, dont GET /customers/by-siren/{siren} ne déclare que 200 et 400
    And claims-team règle « audit.expected-errors » en <réglage> dans .foundry/rules/audit.yaml, version 2
    When Karim lance l'audit des contrats de claims-team
    Then l'audit de claims-team donne ces constats d'erreur attendue :
      | famille           | règle                    | niveau    | cite         | où                              |
      | réponses d'erreur | audit.expected-errors v1 | <réglage> | 404 attendue | GET /customers/by-siren/{siren} |
    And la liste des contrats audités de claims-team nomme le jeu de règles « claims-team v2 »

    Examples:
      | réglage       |
      | avertissement |
      | erreur        |

  @E1.18 @team-rules
  Scenario: S22_Un corps de requête décrit par un $ref est jugé comme s'il était écrit sur place
    Given Refunds API 1.0 importée dans Microcks, dont POST /refunds reçoit « #/components/schemas/Refund » et répond « #/components/schemas/Receipt »
    And payments-team active le jeu « security » dans .foundry/rules/audit.yaml, version 1
    When Inès lance l'audit des contrats de payments-team
    Then l'audit de Refunds API 1.0 donne ces constats de sécurité :
      | règle                        | cite                   | où                                                       |
      | security.unbounded-inputs v3 | API4:2023              | #/components/schemas/Refund, #/components/schemas/Line   |
      | security.url-inputs v3       | API7:2023, callbackUrl | #/components/schemas/Refund                              |

  @A2.2 @error-case
  Scenario: Un Lecteur lit les audits mais n'en lance pas
    Given Order API 1.3 importée dans Microcks, dont POST /orders référence « #/components/schemas/Adress », un schéma inexistant
    When Karim, Lecteur de payments-team, lance l'audit de ses contrats
    Then il est refusé car il lui manque « API : Modifier » dans payments-team
    And payments-team n'a aucun contrat audité

  @AC-01 @team-rules
  Scenario: S23_Les constats d'un contrat se comptent par type
    Given Order API 1.3 importée dans Microcks, avec une erreur manquante, un exemple absent et un nommage incohérent
    And Claims API 0.9 importée dans Microcks, dont l'opération GET /claims/{claimId} ne déclare aucun schéma de sécurité
    And payments-team active le jeu « security » dans .foundry/rules/audit.yaml, version 1
    When Inès lance l'audit des contrats de payments-team
    Then la liste des contrats audités donne à chaque API ses constats par type :
      | API            | type       | erreurs | avertissements |
      | Order API 1.3  | conception | 2       | 2              |
      | Order API 1.3  | sécurité   | 0       | 3              |
      | Claims API 0.9 | sécurité   | 1       | 0              |
    And la liste des contrats audités compte 4 constats de sécurité puis 4 de conception, toutes API confondues

  @AC-01
  Scenario: S24_Un contrat sans constat n'a aucun type
    Given Payment API 2.1, sans défaut, importée dans Microcks
    When Inès lance l'audit des contrats de payments-team
    Then la liste des contrats audités ne donne aucun type à Payment API 2.1
