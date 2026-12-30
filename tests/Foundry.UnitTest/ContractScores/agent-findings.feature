@contract-score @agent-findings
Feature: Inès lit dans « Qualité » ce qui manque à ses contrats pour un agent, sans points et sans doublon avec l'audit

  Un critère de la grille que le contrat ne remplit pas en entier pour les agents est un constat « Agents ». La grille reste la seule source :
  les constats sont lus dans la dernière note gardée. Un défaut que l'audit signale déjà n'est lu qu'une fois, sous le type de l'audit.

  @AC-01 @happy-path
  Scenario: S1_Un critère que le contrat ne remplit pas devient un constat, avec ses endroits
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Inès, de claims-team, lit les constats pour les agents de claims-team
    Then elle lit ces constats sur Claims API 1.0 :
      | described-fields     |
      | conforming-examples  |
      | declared-access      |
      | declared-duplicates  |
      | explained-operations |
      | idempotent-creations |
      | standard-schemas     |
      | linked-operations    |
      | call-limit           |
      | stable-errors        |
      | declared-errors      |
      | permitted-values     |
      | dry-run              |
      | reversible-actions   |
    And « idempotent-creations » manque à 1 endroit : « POST /claims »

  @AC-01 @edge-case
  Scenario: S2_Un critère que seuls les humains comptent n'est pas un constat pour les agents
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Inès, de claims-team, lit les constats pour les agents de claims-team
    Then elle ne lit pas de constat « contact »

  @AC-01 @edge-case
  Scenario: S3_Un critère corrigé disparaît au passage suivant
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And Claims API 1.0 réimportée avec le contrat « claims-api-1.0-with-examples.yaml »
    And une passe du catalogue le 2026-12-27 à 10:10
    When Inès, de claims-team, lit les constats pour les agents de claims-team
    Then elle ne lit pas de constat « conforming-examples »

  @AC-01 @edge-case
  Scenario: S4_Un contrat qui dit tout n'a aucun constat
    Given Quotes API 1.0, de sales-team, importée dans Microcks avec le contrat « quotes-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Inès, de sales-team, lit les constats pour les agents de sales-team
    Then elle ne lit aucun constat

  @AC-03 @happy-path
  Scenario Outline: S5_Un défaut que l'audit signale déjà n'est pas lu une deuxième fois
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And l'audit de Claims API <version> a trouvé « <règle> »
    When Inès, de claims-team, lit les constats pour les agents de claims-team
    Then elle <lit> « <critère> »

    Examples:
      | version | règle                        | lit                   | critère             |
      | 1.0     | audit.examples               | ne lit pas de constat | conforming-examples |
      | 1.0     | audit.expected-errors        | ne lit pas de constat | declared-errors     |
      | 1.0     | audit.error-responses        | ne lit pas de constat | declared-errors     |
      | 1.0     | security.forbidden-responses | ne lit pas de constat | declared-errors     |
      | 1.0     | security.rate-limits         | ne lit pas de constat | call-limit          |
      | 1.0     | security.authentication      | ne lit pas de constat | declared-access     |
      | 1.0     | security.rate-limits         | lit un constat        | declared-access     |
      | 1.0     | security.unbounded-inputs    | lit un constat        | permitted-values    |
      | 0.9     | security.rate-limits         | lit un constat        | call-limit          |

  @AC-03 @edge-case
  Scenario: S6_Un serveur en http signalé par l'audit n'est pas lu une deuxième fois
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml », avec un serveur en http
    And une passe du catalogue le 2026-12-27 à 10:00
    And l'audit de Claims API 1.0 a trouvé « security.transport »
    When Inès, de claims-team, lit les constats pour les agents de claims-team
    Then elle ne lit pas de constat « encrypted-calls »

  @AC-04 @edge-case
  Scenario: S7_Karim, d'une autre équipe, ne lit pas les constats de claims-team
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Karim, de checkout-team, lit les constats pour les agents de claims-team
    Then les constats lui sont refusés
    When Karim, de checkout-team, lit les constats pour les agents de checkout-team
    Then il ne lit aucun constat

  @AC-01 @edge-case
  Scenario: S8_Une API sans contrat à noter n'a plus de constat
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And Claims API 1.0 réimportée comme API GraphQL
    And une passe du catalogue le 2026-12-27 à 10:10
    When Inès, de claims-team, lit les constats pour les agents de claims-team
    Then elle ne lit aucun constat

  @AC-01 @edge-case
  Scenario: S9_Les constats de plusieurs API se suivent par le nom de l'API, le même ordre d'une page à l'autre
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And Bookings API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And Shipments API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Inès, de claims-team, lit les constats pour les agents de claims-team
    Then elle lit les constats de ces API, dans cet ordre : « Bookings API », « Claims API », « Shipments API »
