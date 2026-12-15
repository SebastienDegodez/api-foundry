@problem-details-errors
Feature: Un corps Problem Details pour les erreurs dont le contrat n'impose pas le schéma

  Karim lance « foundry generate » dans la CI d'un dépôt de contrats. Une réponse d'erreur que le contrat déclare sans
  schéma propre (sans contenu, sans schéma, un objet libre) reçoit un corps RFC 9457 Problem Details au lieu d'un corps
  vide ; une erreur qui déclare son propre schéma le garde (issue #625). Foundry n'invente aucun texte : « detail » se
  déduit du statut et du chemin de la requête, « <title> : <instance> », et chaque membre est signalé à relire, comme les
  valeurs de generators.required, pour que le niveau 2 l'améliore. Seules les erreurs qu'une requête du contrat atteint
  reçoivent un exemple (#626) : un 401 ou un 403 sans le jeton, un 404 pour un identifiant inconnu, un 400 sans un paramètre
  requis ; « instance » est le chemin de cette requête. Le corps est en application/problem+json, sauf quand la
  réponse déclare un seul type de média, qu'il garde. L'en-tête Accept qu'un exemple demande négocie son type de
  média, il ne choisit jamais l'exemple qui répond. Le contrat est Customer Errors 1.0.

  Background:
    Given le contrat « customer-errors-1.0 » et un espace d'équipe sans dictionnaire ni règles d'audit

  @AC-01 @walking-skeleton @happy-path
  Scenario Outline: S1_Karim obtient un corps Problem Details pour une erreur déclarée sans schéma
    When Karim génère la proposition du contrat
    Then « <exemple> » de « <opération> » répond le corps Problem Details <corps>

    Examples:
      | opération                       | exemple               | corps                                                                                                                                                                         |
      | GET /customers/by-siren/{siren} | declared-error-404    | {"type": "about:blank", "title": "Not Found", "status": 404, "detail": "Not Found : /customers/by-siren/unknown-siren-404", "instance": "/customers/by-siren/unknown-siren-404"} |
      | GET /customers/by-siren/{siren} | declared-error-401    | {"type": "about:blank", "title": "Unauthorized", "status": 401, "detail": "Unauthorized : /customers/by-siren/unknown-siren-401", "instance": "/customers/by-siren/unknown-siren-401"} |
      | GET /customers/{customerId}     | negative-required-view | {"type": "about:blank", "title": "Bad Request", "status": 400, "detail": "Bad Request : /customers/CUST-1001-2", "instance": "/customers/CUST-1001-2"} |

  @AC-02 @happy-path
  Scenario Outline: S2_Karim obtient le Problem Details dans le seul type de média déclaré, en application/problem+json sinon
    When Karim génère la proposition du contrat
    Then « <exemple> » de « <opération> » répond en « <type de média> »
    And « <exemple> » de « <opération> » demande « <accept> » par l'en-tête Accept

    Examples:
      | opération                       | exemple                | type de média            | accept                   |
      | GET /customers/by-siren/{siren} | declared-error-404     | application/problem+json | aucun                    |
      | GET /customers/by-siren/{siren} | declared-error-401     | application/json         | aucun                    |
      | GET /customers/{customerId}     | negative-required-view | application/json         | aucun                    |
      | GET /customers/{customerId}     | declared-error-404     | application/problem+json | application/problem+json |
      | GET /customers/{customerId}     | declared-error-403     | application/problem+json | application/problem+json |

  @AC-03 @edge-case
  Scenario: S3_Karim garde le schéma d'erreur que le contrat déclare
    When Karim génère la proposition du contrat
    Then « declared-error-404 » de « POST /customers/{customerId}/contracts » répond en « application/json » le corps {"code": "NOT_FOUND"}

  @AC-04 @happy-path
  Scenario: S4_Karim voit chaque membre du Problem Details signalé comme valeur déduite à relire
    When Karim génère la proposition du contrat
    Then le rapport signale « type, title, status, detail, instance » comme valeurs déduites à relire dans « declared-error-404 » de « GET /customers/by-siren/{siren} »

  @AC-01 @AC-02 @edge-case
  Scenario Outline: S6_Karim retrouve dans le mock chaque erreur au corps Problem Details par sa propre requête
    When Karim génère la proposition du contrat
    Then le mock déduit sert « <exemple> » de « <opération> » à sa propre requête
    And l'instance du Problem Details de « <exemple> » de « <opération> » est le chemin de sa requête

    Examples:
      | opération                       | exemple                |
      | GET /customers/by-siren/{siren} | declared-error-401     |
      | GET /customers/by-siren/{siren} | declared-error-404     |
      | GET /customers/{customerId}     | negative-required-view |
      | GET /customers/{customerId}     | declared-error-403     |
      | GET /customers/{customerId}     | declared-error-404     |

  @AC-01 @AC-02 @edge-case
  Scenario: S7_Karim obtient la 404 pour tout identifiant inconnu, que sa requête demande ou non application/problem+json
    When Karim génère la proposition du contrat
    Then la règle déduite pour « GET /customers/{customerId} » se replie sur « declared-error-404 »
    And le mock déduit sert « declared-error-404 » de « GET /customers/{customerId} » à l'identifiant inconnu « CUST-9999 » demandé sans en-tête Accept

  @AC-05 @happy-path
  Scenario: S5_Karim audite le contrat avec le jeu de règles inchangé
    When Karim audite le contrat
    Then l'audit cite le jeu de règles « foundry v1 »
    And le jeu « foundry v1 » garde les règles « audit.references v1, audit.error-responses v1, audit.expected-errors v1, audit.examples v1, audit.naming v1 »
