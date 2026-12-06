@confidence-score
Feature: Voir le score de confiance de chaque artefact

  Claire, QA de l'équipe paiements, voit le score de confiance de chaque exemple d'une proposition, calculé à partir de
  l'origine de ses valeurs, afin de savoir à quel point elle peut lui faire confiance avant de le relire (E4.3, E4.6).
  Les poids par origine sont fixes et versionnés avec l'algorithme « confidence.origins v1 », dégressifs dans l'ordre
  du §9 (H2) : contrat 1.00, Gherkin 0.90, dictionnaire 0.80, mémoire 0.70, générateurs 0.60, IA guidée par une
  skill versionnée 0.50, IA 0.40 ; une valeur écrite par une personne pèse 1.00, une valeur copiée d'un appel observé
  0.70, une valeur masquée à compléter et une origine inconnue 0.00. Le score est la moyenne des poids des valeurs de l'exemple. Les scénarios entrent
  par la requête de revue que l'écran Revue et « foundry review list » appellent (E5.4), avec un entrepôt de
  propositions et un dossier d'équipe en mémoire ; la lecture HTTP et l'écran sont prouvés par les tests d'intégration
  de foundry-app.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Un exemple dont toutes les valeurs viennent du contrat a le score 1.00
    Given la revue de « API Pastry 2.0 » propose « Millefeuille found » avec les valeurs :
      | chemin                  | origine  |
      | request.parameters.name | contract |
      | response.body.price     | contract |
      | response.body.size      | contract |
    When Claire ouvre la revue
    Then le score de « Millefeuille found » est 1.00
    And le seuil de la revue est 0.80
    And le seuil de la revue n'est pas signalé invalide

  @AC-02 @happy-path
  Scenario: S2_Le détail du score d'un exemple aux origines mélangées donne la contribution de chaque origine
    Given la revue de « API Pastry 2.0 » propose « Price at maximum » avec les valeurs :
      | chemin                  | origine                |
      | request.parameters.name | contract               |
      | request.body.price      | ai copilot-cli gpt-4.1 |
      | response.body.id        | generators.format v1   |
      | response.body.createdAt | generators.format v1   |
      | response.body.email     | generators.format v1   |
    When Claire ouvre la revue
    Then le score de « Price at maximum » est 0.64
    And le détail du score de « Price at maximum » est :
      | origine   | valeurs | poids | contribution |
      | contract  | 1       | 1.00  | 0.20         |
      | generator | 3       | 0.60  | 0.36         |
      | ai        | 1       | 0.40  | 0.08         |

  @AC-03 @happy-path
  Scenario: S3_Avec un seuil d'équipe de 0.80, l'exemple à 0.64 est marqué sous le seuil
    Given le fichier « .foundry/config.yaml » de l'équipe de Claire fixe « confidenceThreshold: 0.80 »
    And la revue de « API Pastry 2.0 » propose « Millefeuille found » avec les valeurs :
      | chemin                  | origine  |
      | request.parameters.name | contract |
    And la revue de « API Pastry 2.0 » propose « Price at maximum » avec les valeurs :
      | chemin                  | origine                |
      | request.parameters.name | contract               |
      | request.body.price      | ai copilot-cli gpt-4.1 |
      | response.body.id        | generators.format v1   |
      | response.body.createdAt | generators.format v1   |
      | response.body.email     | generators.format v1   |
    When Claire ouvre la revue
    Then le seuil de la revue est 0.80
    And « Price at maximum » est marqué sous le seuil
    And « Millefeuille found » n'est pas marqué sous le seuil

  @AC-03 @edge-case
  Scenario: S4_Un score égal au seuil n'est pas sous le seuil
    Given le fichier « .foundry/config.yaml » de l'équipe de Claire fixe « confidenceThreshold: 0.80 »
    And la revue de « API Pastry 2.0 » propose « Pastry from the dictionary » avec les valeurs :
      | chemin                  | origine                     |
      | request.parameters.name | dictionary pastry-names.csv |
    When Claire ouvre la revue
    Then le score de « Pastry from the dictionary » est 0.80
    And « Pastry from the dictionary » n'est pas marqué sous le seuil

  @AC-03 @edge-case
  Scenario: S5_Le seuil vient de l'équipe de Claire ; écrit mal, il vaut 0.80 et il est signalé invalide
    Given le fichier « .foundry/config.yaml » de l'équipe de Claire fixe « confidenceThreshold: 0.60 »
    And le fichier « .foundry/config.yaml » de l'équipe « claims-team » fixe « confidenceThreshold: 0.95 »
    And la revue de « API Pastry 2.0 » propose « Price at maximum » avec les valeurs :
      | chemin                  | origine                |
      | request.parameters.name | contract               |
      | request.body.price      | ai copilot-cli gpt-4.1 |
      | response.body.id        | generators.format v1   |
      | response.body.createdAt | generators.format v1   |
      | response.body.email     | generators.format v1   |
    When Claire ouvre la revue
    Then le seuil de la revue est 0.60
    And le seuil de la revue n'est pas signalé invalide
    And « Price at maximum » n'est pas marqué sous le seuil
    When l'équipe de Claire écrit « confidenceThreshold: beaucoup » dans « .foundry/config.yaml »
    And Claire ouvre la revue
    Then le seuil de la revue est 0.80
    And le seuil de la revue est signalé invalide
    And « Price at maximum » est marqué sous le seuil

  @AC-01 @edge-case
  Scenario: S6_Un exemple qui ne trace aucune valeur n'a pas de score et n'est pas marqué sous le seuil
    Given la revue de « API Pastry 2.0 » propose « Order PENDING → PAID » sans valeur tracée
    When Claire ouvre la revue
    Then « Order PENDING → PAID » n'a pas de score
    And « Order PENDING → PAID » n'est pas marqué sous le seuil

  @AC-02 @edge-case
  Scenario: S7_Une valeur IA corrigée par Claire compte comme écrite par une personne
    Given la revue de « API Pastry 2.0 » propose « Price at maximum » avec les valeurs :
      | chemin                  | origine                |
      | request.parameters.name | contract               |
      | request.body.price      | ai copilot-cli gpt-4.1 |
    And Claire a remplacé « request.body.price » de « Price at maximum » par « 999.99 »
    When Claire ouvre la revue
    Then le score de « Price at maximum » est 1.00
    And le détail du score de « Price at maximum » est :
      | origine  | valeurs | poids | contribution |
      | reviewer | 1       | 1.00  | 0.50         |
      | contract | 1       | 1.00  | 0.50         |

  @AC-02 @edge-case
  Scenario: S8_Une valeur IA qui applique une skill versionnée de l'équipe pèse un peu plus qu'une valeur IA sans skill
    Given la revue de « API Pastry 2.0 » propose « IBAN from the team skill » avec les valeurs :
      | chemin                  | origine                                                  |
      | request.parameters.name | contract                                                 |
      | request.body.iban       | ai copilot-cli gpt-4.1 skill payments-iban-rules@a41f9c2 |
      | request.body.label      | ai copilot-cli gpt-4.1                                   |
    When Claire ouvre la revue
    Then le score de « IBAN from the team skill » est 0.63
    And le détail du score de « IBAN from the team skill » est :
      | origine  | valeurs | poids | contribution |
      | contract | 1       | 1.00  | 0.33         |
      | ai-skill | 1       | 0.50  | 0.17         |
      | ai       | 1       | 0.40  | 0.13         |

  @AC-02 @edge-case
  Scenario: S8b_Une valeur IA qui cite une skill sans son commit pèse comme une valeur IA sans skill
    Given la revue de « API Pastry 2.0 » propose « IBAN from an untraced skill » avec les valeurs :
      | chemin                  | origine                                          |
      | request.parameters.name | contract                                         |
      | request.body.iban       | ai copilot-cli gpt-4.1 skill payments-iban-rules |
    When Claire ouvre la revue
    Then le score de « IBAN from an untraced skill » est 0.70
    And le détail du score de « IBAN from an untraced skill » est :
      | origine  | valeurs | poids | contribution |
      | contract | 1       | 1.00  | 0.50         |
      | ai       | 1       | 0.40  | 0.20         |

  @AC-03 @edge-case
  Scenario: S8c_Un score affiché arrondi vers le bas n'atteint jamais le seuil sous lequel il est marqué
    Given le fichier « .foundry/config.yaml » de l'équipe de Claire fixe « confidenceThreshold: 0.80 »
    And la revue de « API Pastry 2.0 » propose « Almost » avec les valeurs :
      | chemin             | origine                     |
      | request.body.a     | dictionary pastry-names.csv |
      | request.body.b     | dictionary pastry-names.csv |
      | request.body.c     | dictionary pastry-names.csv |
      | request.body.d     | dictionary pastry-names.csv |
      | request.body.e     | dictionary pastry-names.csv |
      | request.body.f     | dictionary pastry-names.csv |
      | request.body.g     | dictionary pastry-names.csv |
      | request.body.h     | dictionary pastry-names.csv |
      | request.body.i     | dictionary pastry-names.csv |
      | request.body.j     | dictionary pastry-names.csv |
      | request.body.k     | dictionary pastry-names.csv |
      | request.body.l     | dictionary pastry-names.csv |
      | request.body.m     | dictionary pastry-names.csv |
      | request.body.n     | dictionary pastry-names.csv |
      | request.body.o     | dictionary pastry-names.csv |
      | request.body.p     | dictionary pastry-names.csv |
      | request.body.q     | dictionary pastry-names.csv |
      | request.body.r     | dictionary pastry-names.csv |
      | request.body.s     | dictionary pastry-names.csv |
      | request.body.t     | memory customers.yaml       |
    When Claire ouvre la revue
    Then le score de « Almost » est 0.79
    And « Almost » est marqué sous le seuil

  @AC-03 @edge-case
  Scenario: S9_Un fichier de configuration illisible ne fait pas échouer la revue et signale le seuil invalide
    Given le fichier « .foundry/config.yaml » de l'équipe de Claire ne se lit pas
    And la revue de « API Pastry 2.0 » propose « Millefeuille found » avec les valeurs :
      | chemin                  | origine  |
      | request.parameters.name | contract |
    When Claire ouvre la revue
    Then le seuil de la revue est 0.80
    And le seuil de la revue est signalé invalide
    And « Millefeuille found » n'est pas marqué sous le seuil

  @AC-02 @edge-case
  Scenario: S10_Une valeur copiée du trafic pèse 0.70, une valeur masquée à compléter et une origine inconnue rien
    Given la revue de « API Pastry 2.0 » propose « traffic-1 » avec les valeurs :
      | chemin                     | origine             |
      | request.parameters.name    | traffic             |
      | request.body.customer.name | traffic masked      |
      | response.body.createdAt    | microcks expression |
      | response.body.label        | a plug-in we forgot |
    When Claire ouvre la revue
    Then le score de « traffic-1 » est 0.42
    And le détail du score de « traffic-1 » est :
      | origine    | valeurs | poids | contribution |
      | expression | 1       | 1.00  | 0.25         |
      | traffic    | 1       | 0.70  | 0.17         |
      | masked     | 1       | 0.00  | 0.00         |
      | unknown    | 1       | 0.00  | 0.00         |

  @AC-01 @edge-case
  Scenario: S11_Un exemple tiré du trafic a un score qui pèse chaque valeur reçue, celle masquée à compléter comprise
    Given payments-team a la graine 4211
    And Payments API 1.0, commune, dont « GET /payments/{id} » répond 200 un paiement (id, status PENDING ou PAID, createdAt date-time, requestId uuid) et « POST /payments » reçoit un client (customer.email au format email, customer.name) et un iban, et répond 201
    And payments-team a observé 40 créations « POST /payments » répondant 201, dont le corps envoie « customer.email » « lea.durand@example.com », « customer.name » « *** » et « iban » « FR76 3000 6000 0112 3456 7890 189 »
    When Claire demande les exemples de Payments API 1.0 depuis le trafic
    Then le score de confiance de l'exemple proposé de « POST /payments » est 0.56, détaillé :
      | origine | valeurs | contribution |
      | traffic | 4       | 0.56         |
      | masked  | 1       | 0.00         |
