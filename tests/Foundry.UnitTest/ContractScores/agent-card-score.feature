@contract-score
Feature: Lina voit la carte de son agent compter dans la note de son API

  La carte d'agent posée à côté du contrat vaut 2 points, pour les agents seulement. Une API sans carte n'est pas jugée dessus. Une
  carte corrigée fait recalculer la note comme un nouveau contrat, et l'historique dit que la carte en est la cause. Rien n'est bloqué.

  @AC-01 @happy-path
  Scenario: S1_Sans carte, le critère est sans objet et sort du total
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Lina, de claims-team, lit la note de Claims API
    Then elle lit « Agents : 67 / 149 » et « Humains : 63 / 132 »
    And elle ne lit pas « agent-card » pour les agents

  @AC-02 @walking-skeleton @happy-path
  Scenario: S2_Une carte valide rapporte 2 points aux agents, et rien ne change pour les humains
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And Claims API a une carte d'agent valide
    And une passe du catalogue le 2026-12-27 à 10:00
    When Lina, de claims-team, lit la note de Claims API
    Then elle lit « Agents : 69 / 151 » et « Humains : 63 / 132 »
    And elle lit « agent-card : 2 / 2 » pour les agents
    And elle ne lit pas « agent-card » pour les humains

  @AC-03 @error-path
  Scenario: S3_Une carte invalide n'en rapporte pas, et l'équipe propriétaire lit qu'elle est à corriger
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And Claims API a une carte d'agent invalide
    And une passe du catalogue le 2026-12-27 à 10:00
    When Lina, de claims-team, lit la note de Claims API
    Then elle lit « Agents : 67 / 151 » et « Humains : 63 / 132 »
    And elle lit « agent-card : 0 / 2 » pour les agents
    And elle lit plus loin quoi corriger :
      | critère    | agents | humains | combien | où |
      | agent-card | +2     | +0      | 1       |    |

  @AC-04 @happy-path
  Scenario: S4_Corriger la carte sans toucher au contrat fait monter la note, à cause de la carte
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And Claims API a une carte d'agent invalide
    And une passe du catalogue le 2026-12-27 à 10:00
    And la carte d'agent de Claims API est maintenant valide
    When une passe du catalogue voit les contrats le 2026-12-27 à 10:10
    Then Lina, de claims-team, lit que la note de Claims API 1.0 est à faire
    When les notes dues sont faites le 2026-12-27 à 10:11
    And Lina, de claims-team, lit la note de Claims API
    Then elle lit pourquoi la note a bougé :
      | quand            | version | cause      | agents                                                | humains                          |
      | 2026-12-27 10:11 | 1.0     | agent-card | 67 / 151 machine-readable → 69 / 151 machine-readable | 63 / 132 basic → 63 / 132 basic |
    And elle lit les critères qui ont bougé :
      | critère    | agents        | humains |
      | agent-card | 0 / 2 → 2 / 2 |         |

  @AC-03 @AC-04 @error-path
  Scenario: S5_Une carte qui casse perd ses points, même si la dernière valide reste publiée
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And Claims API a une carte d'agent valide
    And une passe du catalogue le 2026-12-27 à 10:00
    And la carte d'agent de Claims API est maintenant invalide
    And une passe du catalogue le 2026-12-27 à 10:10
    When Lina, de claims-team, lit la note de Claims API
    Then elle lit pourquoi la note a bougé :
      | quand            | version | cause      | agents                                                | humains                          |
      | 2026-12-27 10:10 | 1.0     | agent-card | 69 / 151 machine-readable → 67 / 151 machine-readable | 63 / 132 basic → 63 / 132 basic |

  @AC-03 @AC-04 @edge-case
  Scenario: S11_Une autre équipe ne lit pas que la carte a cassé
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And Claims API a une carte d'agent valide
    And une passe du catalogue le 2026-12-27 à 10:00
    And la carte d'agent de Claims API est maintenant invalide
    And une passe du catalogue le 2026-12-27 à 10:10
    When Karim, de checkout-team, lit la note de Claims API
    Then il lit « Agents : 67 / 151 » et « Humains : 63 / 132 »
    And il ne lit aucune raison pour laquelle la note a bougé

  @AC-01 @AC-04 @edge-case
  Scenario: S6_Une carte retirée sort du total
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And Claims API a une carte d'agent valide
    And une passe du catalogue le 2026-12-27 à 10:00
    And la carte d'agent de Claims API est retirée
    And une passe du catalogue le 2026-12-27 à 10:10
    When Lina, de claims-team, lit la note de Claims API
    Then elle lit « Agents : 67 / 149 » et « Humains : 63 / 132 »

  @AC-04 @edge-case
  Scenario: S7_Une carte valide récrite, toujours valide, ne fait rien recalculer
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And Claims API a une carte d'agent valide
    And une passe du catalogue le 2026-12-27 à 10:00
    And la carte d'agent de Claims API est maintenant valide
    And une passe du catalogue le 2026-12-27 à 10:10
    When Lina, de claims-team, lit la note de Claims API
    Then la note est celle de la version 1.0, calculée le 2026-12-27 à 10:00
    And un seul calcul a été fait

  @AC-04 @edge-case
  Scenario: S8_Le contrat et la carte changés avant la même passe font deux lignes, chacune avec sa cause
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And Claims API a une carte d'agent invalide
    And une passe du catalogue le 2026-12-27 à 10:00
    And Claims API 1.0 réimportée avec le contrat « claims-api-1.0-with-examples.yaml »
    And la carte d'agent de Claims API est maintenant valide
    And une passe du catalogue le 2026-12-27 à 10:10
    When Lina, de claims-team, lit la note de Claims API
    Then elle lit pourquoi la note a bougé :
      | quand            | version | cause      | agents                                                | humains                                         |
      | 2026-12-27 10:10 | 1.0     | agent-card | 77 / 151 machine-readable → 79 / 151 machine-readable | 83 / 132 almost-ready → 83 / 132 almost-ready |
      | 2026-12-27 10:10 | 1.0     | contract   | 67 / 151 machine-readable → 77 / 151 machine-readable | 63 / 132 basic → 83 / 132 almost-ready         |

  @AC-01 @edge-case
  Scenario: S9_Une API d'événements n'est pas jugée sur sa carte
    Given l'API d'événements Quotes Events 1.0, de sales-team, importée dans Microcks avec le contrat « quotes-events-1.0.yaml »
    And la carte d'agent de l'API d'événements est invalide
    And une passe du catalogue le 2026-12-27 à 10:00
    When Karim, de checkout-team, lit la note de Quotes Events
    Then il lit « Agents : 97 / 97 » et « Humains : 79 / 79 »

  @AC-01 @edge-case
  Scenario: S10_Un contrat noté avant son import n'a pas de carte
    When Lina, de claims-team, fait noter le contrat « claims-api-1.0.yaml » qu'elle n'a pas importé
    Then ce contrat vaut 67 / 149 pour les agents et 63 / 132 pour les humains
