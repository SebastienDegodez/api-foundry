@contract-score
Feature: Karim et Lina lisent les points du contrat d'une API : pour les agents et pour les humains, et son statut

  Chaque passe du catalogue note les contrats qui ont changé, avec la grille de l'instance, la même pour toutes les équipes
  et sans IA (docs/domain/event-model/contract-score/grid.md). Toute l'entreprise lit les deux totaux et les points par famille, l'équipe
  propriétaire lit aussi les points de chaque critère. Le statut suit la part des points gagnés, sous quelques plafonds.

  @AC-01 @AC-02 @walking-skeleton @happy-path
  Scenario: S1_Karim lit les points de Claims API pour les agents et pour les humains, sans le détail des critères
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Karim, de checkout-team, lit la note de Claims API
    Then il lit « Agents : 67 / 149 » et « Humains : 63 / 132 »
    And la note est celle de la version 1.0, calculée le 2026-12-27 à 10:00
    And il lit les points de chaque famille :
      | famille    | agents  | humains |
      | understand | 31 / 70 | 32 / 76 |
      | call       | 20 / 25 | 25 / 27 |
      | recover    | 11 / 35 | 6 / 15  |
      | secure     | 5 / 19  | 0 / 10  |
      | follow     |         | 0 / 4   |
    And il ne lit les points d'aucun critère

  @AC-02 @happy-path
  Scenario: S2_Lina, de l'équipe propriétaire, lit les points de chaque critère
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Lina, de claims-team, lit la note de Claims API
    Then elle lit les points de chaque critère :
      | critère                | agents  | humains |
      | permitted-values       | 11 / 15 |         |
      | described-fields       | 0 / 15  | 0 / 15  |
      | described-operations   | 10 / 10 | 15 / 15 |
      | conforming-examples    | 0 / 10  | 0 / 20  |
      | unique-identifiers     | 5 / 5   |         |
      | presentation           |         | 10 / 10 |
      | described-success      | 10 / 10 | 10 / 10 |
      | complete-address       | 5 / 5   |         |
      | methods-as-defined     | 5 / 5   | 5 / 5   |
      | paths-without-verb     |         | 10 / 10 |
      | declared-errors        | 6 / 10  | 6 / 10  |
      | stable-errors          | 5 / 10  |         |
      | idempotent-creations   | 0 / 5   |         |
      | call-limit             | 0 / 5   |         |
      | declared-access        | 0 / 10  | 0 / 10  |
      | encrypted-calls        | 5 / 5   |         |
      | standard-schemas       | 0 / 5   |         |
      | explained-operations   | 0 / 5   | 0 / 5   |
      | consistent-names       |         | 2 / 2   |
      | grouped-operations     |         | 0 / 2   |
      | guide                  |         | 0 / 2   |
      | linked-operations      | 0 / 5   |         |
      | described-servers      |         | 0 / 2   |
      | declared-duplicates    | 0 / 5   | 0 / 5   |
      | dry-run                | 0 / 2   |         |
      | reversible-actions     | 0 / 2   |         |
      | contact                |         | 0 / 2   |
      | terms-of-use           |         | 0 / 2   |
      | written-dates          | 5 / 5   | 5 / 5   |

  @AC-03 @happy-path
  Scenario: S3_Des exemples conformes ajoutés au contrat rapportent leurs points à la passe suivante
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And Claims API 1.0 réimportée avec le contrat « claims-api-1.0-with-examples.yaml »
    And une passe du catalogue le 2026-12-27 à 10:10
    When Karim, de checkout-team, lit la note de Claims API
    Then il lit « Agents : 77 / 149 » et « Humains : 83 / 132 »
    And la note est celle de la version 1.0, calculée le 2026-12-27 à 10:10

  @AC-01 @happy-path
  Scenario: S4_Un contrat qui dit tout gagne tous les points
    Given Quotes API 1.0, de sales-team, importée dans Microcks avec le contrat « quotes-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Karim, de checkout-team, lit la note de Quotes API
    Then il lit « Agents : 166 / 166 » et « Humains : 129 / 129 »

  @AC-03 @edge-case
  Scenario: S5_Un contrat inchangé garde la date de sa note
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And une passe du catalogue le 2026-12-27 à 10:10
    When Karim, de checkout-team, lit la note de Claims API
    Then la note est celle de la version 1.0, calculée le 2026-12-27 à 10:00

  @AC-04 @edge-case
  Scenario: S6_Une API GraphQL n'a pas de note
    Given l'API GraphQL Claims Graph 1.0, de claims-team, importée dans Microcks
    And une passe du catalogue le 2026-12-27 à 10:00
    When Lina, de claims-team, lit la note de Claims Graph
    Then elle ne lit aucune note

  @AC-05 @error-path
  Scenario: S7_Un contrat devenu illisible laisse la dernière note, avec sa date
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And Claims API 1.0 réimportée avec un contrat illisible
    When une passe du catalogue le 2026-12-27 à 10:10 signale que Claims API n'a pas pu être notée
    And Karim, de checkout-team, lit la note de Claims API
    Then il lit « Agents : 67 / 149 » et « Humains : 63 / 132 »
    And la note est celle de la version 1.0, calculée le 2026-12-27 à 10:00

  @AC-02 @error-path
  Scenario: S8_Une API qu'aucune équipe ne possède ne montre pas de note
    Given Claims API 1.0, sans équipe, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Karim, de checkout-team, lit la note de Claims API
    Then il ne lit aucune note

  @AC-02 @error-path
  Scenario: S9_Un partenaire n'a pas accès à la note
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When un partenaire lit la note de Claims API
    Then la lecture de la note lui est refusée

  @AC-02 @error-path
  Scenario: S10_Une API privée ne montre sa note qu'à son équipe
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And claims-team rend Claims API privée
    When Karim, de checkout-team, lit la note de Claims API
    Then il ne lit aucune note
    When Lina, de claims-team, lit la note de Claims API
    Then elle lit « Agents : 67 / 149 » et « Humains : 63 / 132 »

  @AC-04 @edge-case
  Scenario: S11_Un contrat seulement proposé, déduit du trafic, n'a pas de note
    Given Claims API 1.0, de claims-team, sans contrat dans Microcks, dont le contrat « claims-api-1.0.yaml » est proposé
    And une passe du catalogue le 2026-12-27 à 10:00
    When Lina, de claims-team, lit la note de Claims API
    Then elle ne lit aucune note

  @AC-05 @error-path
  Scenario: S12_Un contrat dont la lecture échoue n'empêche pas de noter les autres
    Given Broken API 1.0, de sales-team, importée dans Microcks avec un contrat qui fait échouer la lecture
    And Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    When une passe du catalogue le 2026-12-27 à 10:00 signale que Broken API n'a pas pu être notée
    And Karim, de checkout-team, lit la note de Claims API
    Then il lit « Agents : 67 / 149 » et « Humains : 63 / 132 »

  @AC-04 @edge-case
  Scenario: S13_Une API réimportée comme API GraphQL ne montre plus son ancienne note
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And Claims API 1.0 réimportée comme API GraphQL
    And une passe du catalogue le 2026-12-27 à 10:10
    When Lina, de claims-team, lit la note de Claims API
    Then elle ne lit aucune note

  @AC-02 @edge-case
  Scenario: S14_Chaque équipe propriétaire lit les points de chaque critère
    Given Claims API 1.0, de claims-team et de sales-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Nora, de sales-team, lit la note de Claims API
    Then elle lit les points de 21 critères pour les agents et de 18 pour les humains

  @AC-03 @edge-case
  Scenario: S15_Une API en lecture seule n'est pas jugée sur ses créations, ses écritures ni ses traitements longs
    Given Rates API 1.0, de sales-team, importée dans Microcks avec le contrat « rates-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Nora, de sales-team, lit la note de Rates API
    Then elle lit les points de chaque critère :
      | critère                | agents  | humains |
      | described-operations   | 10 / 10 | 15 / 15 |
      | conforming-examples    | 0 / 10  | 0 / 20  |
      | unique-identifiers     | 5 / 5   |         |
      | presentation           |         | 0 / 10  |
      | described-success      | 10 / 10 | 10 / 10 |
      | complete-address       | 5 / 5   |         |
      | methods-as-defined     | 5 / 5   | 5 / 5   |
      | paths-without-verb     |         | 10 / 10 |
      | stable-errors          | 0 / 10  |         |
      | declared-access        | 0 / 10  | 0 / 10  |
      | encrypted-calls        | 5 / 5   |         |
      | standard-schemas       | 0 / 5   |         |
      | explained-operations   | 0 / 5   | 0 / 5   |
      | grouped-operations     |         | 0 / 2   |
      | guide                  |         | 0 / 2   |
      | paged-lists            | 0 / 2   |         |
      | described-servers      |         | 0 / 2   |
      | contact                |         | 0 / 2   |
      | terms-of-use           |         | 0 / 2   |

  @AC-01 @happy-path
  Scenario: S16_Le statut suit la part des points gagnés
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Karim, de checkout-team, lit la note de Claims API
    Then il lit le statut « machine-readable » à 44 % pour les agents, sans plafond
    And il lit le statut « basic » à 47 % pour les humains, sans plafond

  @AC-01 @happy-path
  Scenario: S17_Un contrat qui dit tout a les meilleurs statuts
    Given Quotes API 1.0, de sales-team, importée dans Microcks avec le contrat « quotes-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Karim, de checkout-team, lit la note de Quotes API
    Then il lit le statut « agent-native » à 100 % pour les agents, sans plafond
    And il lit le statut « exemplary » à 100 % pour les humains, sans plafond

  @AC-02 @edge-case
  Scenario: S18_Sans clé d'idempotence, une API n'est pas « Agent-native »
    Given Quotes API 1.0, de sales-team, importée dans Microcks avec le contrat « quotes-api-1.0.yaml », sans clé d'idempotence
    And une passe du catalogue le 2026-12-27 à 10:00
    When Karim, de checkout-team, lit la note de Quotes API
    Then il lit le statut « agent-ready » à 96 % pour les agents, plafonné par « idempotent-creations »
    And il lit le statut « exemplary » à 100 % pour les humains, sans plafond

  @AC-03 @error-path
  Scenario: S19_Une référence cassée donne « Human-only » et « Pas prête », quels que soient les points
    Given Quotes API 1.0, de sales-team, importée dans Microcks avec le contrat « quotes-api-1.0.yaml », avec une référence cassée
    And une passe du catalogue le 2026-12-27 à 10:00
    When Karim, de checkout-team, lit la note de Quotes API
    Then il lit le statut « human-only » à 100 % pour les agents, plafonné par « broken-reference »
    And il lit le statut « not-ready » à 100 % pour les humains, plafonné par « broken-reference »

  @AC-04 @error-path
  Scenario: S20_Un serveur en http donne « Base » au mieux
    Given Quotes API 1.0, de sales-team, importée dans Microcks avec le contrat « quotes-api-1.0.yaml », avec un serveur en http
    And une passe du catalogue le 2026-12-27 à 10:00
    When Karim, de checkout-team, lit la note de Quotes API
    Then il lit le statut « machine-readable » à 96 % pour les agents, plafonné par « encrypted-calls »
    And il lit le statut « basic » à 100 % pour les humains, plafonné par « encrypted-calls »

  @AC-01 @happy-path
  Scenario: S21_Un contact ajouté rapporte ses 2 points aux humains
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml », avec un contact
    And une passe du catalogue le 2026-12-27 à 10:00
    When Lina, de claims-team, lit la note de Claims API
    Then elle lit « Agents : 67 / 149 » et « Humains : 65 / 132 »
    And elle lit « contact : 2 / 2 » pour les humains

  @AC-01 @edge-case
  Scenario: S22_Un contact absent coûte ses 2 points
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Lina, de claims-team, lit la note de Claims API
    Then elle lit « contact : 0 / 2 » pour les humains

  @AC-02 @happy-path
  Scenario: S23_Une création dit quoi faire d'un doublon, et comment revenir en arrière
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And Quotes API 1.0, de sales-team, importée dans Microcks avec le contrat « quotes-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Lina, de claims-team, lit la note de Claims API
    Then elle lit « declared-duplicates : 0 / 5 » pour les agents
    And elle lit « reversible-actions : 0 / 2 » pour les agents
    When Nora, de sales-team, lit la note de Quotes API
    Then elle lit « declared-duplicates : 5 / 5 » pour les agents
    And elle lit « reversible-actions : 2 / 2 » pour les agents

  @AC-01 @AC-02 @AC-03 @happy-path
  Scenario: S24_Lina lit quoi corriger pour gagner des points, le plus rentable d'abord
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Lina, de claims-team, lit la note de Claims API
    Then elle lit d'abord quoi corriger :
      | critère              | agents | humains | combien | où                                                                                                                           |
      | conforming-examples  | +10    | +20     | 8       | POST /claims › requestBody, POST /claims/{claimId}/close › requestBody, POST /claims › 201                                     |
    And elle lit plus loin quoi corriger :
      | critère              | agents | humains | combien | où                                                                                                                           |
      | declared-errors      | +4     | +4      | 1       | POST /claims/{claimId}/close                                                                                                 |
      | contact              | +0     | +2      | 1       |                                                                                                                              |

  @AC-04 @edge-case
  Scenario: S25_Une autre équipe ne lit pas quoi corriger
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Karim, de checkout-team, lit la note de Claims API
    Then il ne lit pas quoi corriger

  @AC-01 @edge-case
  Scenario: S26_Une API au maximum des points n'a plus rien à gagner
    Given Quotes API 1.0, de sales-team, importée dans Microcks avec le contrat « quotes-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Nora, de sales-team, lit la note de Quotes API
    Then elle ne lit rien à corriger

  @AC-01 @happy-path
  Scenario: S27_Karim lit les deux statuts de chaque API du catalogue
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And Quotes API 1.0, de sales-team, importée dans Microcks avec le contrat « quotes-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Karim, de checkout-team, lit les statuts du catalogue
    Then il lit les statuts :
      | API        | agents                | humains         |
      | Claims API | machine-readable 44 % | basic 47 %      |
      | Quotes API | agent-native 100 %    | exemplary 100 % |

  @AC-03 @edge-case
  Scenario: S28_Une API sans équipe, privée, sans contrat ou réimportée comme API GraphQL n'a pas de statut
    Given Orphan API 1.0, sans équipe, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And Quotes API 1.0, de sales-team, importée dans Microcks avec le contrat « quotes-api-1.0.yaml »
    And Draft API 1.0, de sales-team, sans contrat dans Microcks, dont le contrat « claims-api-1.0.yaml » est proposé
    And Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And sales-team rend Quotes API privée
    And Claims API 1.0 réimportée comme API GraphQL
    And une passe du catalogue le 2026-12-27 à 10:10
    When Karim, de checkout-team, lit les statuts du catalogue
    Then il ne lit aucun statut

  @AC-01 @edge-case
  Scenario: S29_Avant la première passe, le catalogue n'a aucun statut
    When Karim, de checkout-team, lit les statuts du catalogue
    Then il ne lit aucun statut

  @AC-01 @error-path
  Scenario: S30_Un partenaire n'a pas accès aux statuts du catalogue
    When un partenaire lit les statuts du catalogue
    Then la lecture de la note lui est refusée

  @AC-01 @happy-path
  Scenario: S31_Des exemples ajoutés dans une nouvelle version expliquent la hausse
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And Claims API passée de 1.0 à 1.1 avec le contrat « claims-api-1.0-with-examples.yaml »
    And une passe du catalogue le 2026-12-28 à 10:00
    When Lina, de claims-team, lit la note de Claims API
    Then elle lit pourquoi la note a bougé :
      | quand            | version | cause    | agents                                                | humains                                |
      | 2026-12-28 10:00 | 1.1     | contract | 67 / 149 machine-readable → 77 / 149 machine-readable | 63 / 132 basic → 83 / 132 almost-ready |
    And elle lit les critères qui ont bougé :
      | critère             | agents            | humains           |
      | conforming-examples | 0 / 10 → 10 / 10 | 0 / 20 → 20 / 20 |

  @AC-02 @happy-path
  Scenario: S32_Un contrat qui perd des points perd son statut dès la passe, et l'historique dit pourquoi
    Given Quotes API 1.0, de sales-team, importée dans Microcks avec le contrat « quotes-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And Quotes API 1.0 réimportée avec le contrat « quotes-api-1.0.yaml », sans clé d'idempotence
    And une passe du catalogue le 2026-12-27 à 10:10
    When Nora, de sales-team, lit la note de Quotes API
    Then il lit le statut « agent-ready » à 96 % pour les agents, plafonné par « idempotent-creations »
    And elle lit pourquoi la note a bougé :
      | quand            | version | cause    | agents                                         | humains                                   |
      | 2026-12-27 10:10 | 1.0     | contract | 166 / 166 agent-native → 161 / 166 agent-ready | 129 / 129 exemplary → 129 / 129 exemplary |
    And elle lit les critères qui ont bougé :
      | critère              | agents        | humains |
      | idempotent-creations | 5 / 5 → 0 / 5 |         |

  @AC-03 @edge-case
  Scenario: S33_Un contrat réimporté sans changement, ou dont le changement ne touche aucun point, n'ajoute aucune ligne
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And une passe du catalogue le 2026-12-27 à 10:10
    And Claims API 1.0 réimportée avec le contrat « claims-api-1.0.yaml », avec un commentaire
    And une passe du catalogue le 2026-12-27 à 10:20
    When Lina, de claims-team, lit la note de Claims API
    Then la note n'a jamais bougé
    And la note est celle de la version 1.0, calculée le 2026-12-27 à 10:20

  @AC-04 @happy-path
  Scenario: S34_Karim, d'une autre équipe, lit la cause et les totaux, sans les critères
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And Claims API 1.0 réimportée avec le contrat « claims-api-1.0-with-examples.yaml »
    And une passe du catalogue le 2026-12-27 à 10:10
    And Claims API 1.0 réimportée avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:20
    When Karim, de checkout-team, lit la note de Claims API
    Then il lit pourquoi la note a bougé :
      | quand            | version | cause    | agents                                                | humains                                |
      | 2026-12-27 10:20 | 1.0     | contract | 77 / 149 machine-readable → 67 / 149 machine-readable | 83 / 132 almost-ready → 63 / 132 basic |
      | 2026-12-27 10:10 | 1.0     | contract | 67 / 149 machine-readable → 77 / 149 machine-readable | 63 / 132 basic → 83 / 132 almost-ready |
    And il ne lit pas quels critères ont bougé

  @AC-01 @happy-path
  Scenario: S35_Une grille plus exigeante laisse 30 jours avant de retirer un statut
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0-with-examples.yaml »
    And Claims API 1.0 notée par la première grille le 2026-12-27 à 10:00
    And une passe du catalogue le 2026-12-28 à 10:00
    When Lina, de claims-team, lit la note de Claims API
    Then il lit le statut « ready » à 62 % pour les humains, sans plafond
    And ce statut est gardé jusqu'au 2027-01-27 à 10:00 pour les humains, il manque 16 points
    And il lit le statut « machine-readable » à 51 % pour les agents, sans plafond
    And le statut pour les agents n'est pas à confirmer
    And elle lit pourquoi la note a bougé :
      | quand            | version | cause | agents                                               | humains                        |
      | 2026-12-28 10:00 | 1.0     | grid  | 36 / 55 machine-readable → 77 / 149 machine-readable | 45 / 60 ready → 83 / 132 ready |

  @AC-02 @happy-path
  Scenario: S36_Sans changement utile au bout de 30 jours, le statut tombe, et l'historique dit que la grille a changé
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0-with-examples.yaml »
    And Claims API 1.0 notée par la première grille le 2026-12-27 à 10:00
    And une passe du catalogue le 2026-12-28 à 10:00
    And Claims API 1.0 réimportée avec le contrat « claims-api-1.0-with-examples.yaml », avec un commentaire
    And une passe du catalogue le 2027-01-27 à 09:50
    And une passe du catalogue le 2027-01-27 à 10:00
    And une passe du catalogue le 2027-01-27 à 10:10
    When Lina, de claims-team, lit la note de Claims API
    Then il lit le statut « almost-ready » à 62 % pour les humains, sans plafond
    And aucun statut n'est à confirmer
    And la note est celle de la version 1.0, calculée le 2027-01-27 à 10:00
    And elle lit pourquoi la note a bougé :
      | quand            | version | cause | agents                                                | humains                                |
      | 2027-01-27 10:00 | 1.0     | grid  | 77 / 149 machine-readable → 77 / 149 machine-readable | 83 / 132 ready → 83 / 132 almost-ready |
      | 2026-12-28 10:00 | 1.0     | grid  | 36 / 55 machine-readable → 77 / 149 machine-readable  | 45 / 60 ready → 83 / 132 ready         |

  @AC-03 @happy-path
  Scenario: S37_Le contrat et la grille changés avant la même passe donnent deux lignes, une par cause
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And Claims API 1.0 notée par la première grille le 2026-12-27 à 10:00
    And Claims API 1.0 réimportée avec le contrat « claims-api-1.0-with-examples.yaml »
    And une passe du catalogue le 2026-12-28 à 10:00
    When Lina, de claims-team, lit la note de Claims API
    Then elle lit pourquoi la note a bougé :
      | quand            | version | cause    | agents                                               | humains                        |
      | 2026-12-28 10:00 | 1.0     | grid     | 36 / 55 machine-readable → 77 / 149 machine-readable | 45 / 60 ready → 83 / 132 ready |
      | 2026-12-28 10:00 | 1.0     | contract | 26 / 55 machine-readable → 36 / 55 machine-readable  | 25 / 60 basic → 45 / 60 ready  |
    And ce statut est gardé jusqu'au 2027-01-27 à 10:00 pour les humains, il manque 16 points

  @AC-04 @edge-case
  Scenario: S38_Un contrat qui perd des points pendant le délai perd son statut tout de suite
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0-with-examples.yaml »
    And Claims API 1.0 notée par la première grille le 2026-12-27 à 10:00
    And une passe du catalogue le 2026-12-28 à 10:00
    And Claims API 1.0 réimportée avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-29 à 10:00
    When Lina, de claims-team, lit la note de Claims API
    Then il lit le statut « basic » à 47 % pour les humains, sans plafond
    And aucun statut n'est à confirmer

  @AC-01 @edge-case
  Scenario: S39_Un contrat corrigé pendant le délai garde son statut pour de bon
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0-with-examples.yaml »
    And Claims API 1.0 notée par la première grille le 2026-12-27 à 10:00
    And une passe du catalogue le 2026-12-28 à 10:00
    And Claims API 1.0 réimportée avec le contrat « claims-api-1.0-with-examples.yaml », avec ses champs décrits, un contact et une licence
    And une passe du catalogue le 2026-12-29 à 10:00
    When Lina, de claims-team, lit la note de Claims API
    Then il lit le statut « ready » à 77 % pour les humains, sans plafond
    And aucun statut n'est à confirmer

  @AC-01 @edge-case
  Scenario: S40_Un statut gardé dont seul un plafond manque le dit, sans point à gagner
    Given Quotes API 1.0, de sales-team, importée dans Microcks avec le contrat « quotes-api-1.0.yaml », sans clé d'idempotence
    And Quotes API 1.0 notée par la première grille le 2026-12-27 à 10:00
    And une passe du catalogue le 2026-12-28 à 10:00
    When Nora, de sales-team, lit la note de Quotes API
    Then il lit le statut « agent-native » à 96 % pour les agents, plafonné par « idempotent-creations »
    And ce statut est gardé jusqu'au 2027-01-27 à 10:00 pour les agents, il manque 0 point

  @AC-01 @happy-path
  Scenario: S41_La carte du catalogue montre le statut à confirmer
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0-with-examples.yaml »
    And Claims API 1.0 notée par la première grille le 2026-12-27 à 10:00
    And Quotes API 1.0, de sales-team, importée dans Microcks avec le contrat « quotes-api-1.0.yaml », sans clé d'idempotence
    And Quotes API 1.0 notée par la première grille le 2026-12-27 à 10:00
    And une passe du catalogue le 2026-12-28 à 10:00
    When Karim, de checkout-team, lit les statuts du catalogue
    Then le statut de Claims API est à confirmer jusqu'au 2027-01-27 à 10:00 pour les humains seuls
    And le statut de Quotes API est à confirmer jusqu'au 2027-01-27 à 10:00 pour les agents seuls

  @AC-01 @walking-skeleton @happy-path
  Scenario: S42_Lina lit la note de la version qu'elle vient d'importer, sans rien demander
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And Claims API passée de 1.0 à 1.1 avec le contrat « claims-api-1.0-with-examples.yaml »
    And une passe du catalogue le 2026-12-27 à 10:02
    When Lina, de claims-team, lit la note de Claims API
    Then la note est celle de la version 1.1, calculée le 2026-12-27 à 10:02
    And elle lit pourquoi la note a bougé :
      | quand            | version | cause    | agents                                                | humains                                |
      | 2026-12-27 10:02 | 1.1     | contract | 67 / 149 machine-readable → 77 / 149 machine-readable | 63 / 132 basic → 83 / 132 almost-ready |

  @AC-02 @AC-03 @happy-path
  Scenario: S43_Une version moins bonne perd son statut à la passe qui la voit, et la passe suivante n'ajoute aucune ligne
    Given Quotes API 1.0, de sales-team, importée dans Microcks avec le contrat « quotes-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And Quotes API 1.0 réimportée avec le contrat « quotes-api-1.0.yaml », sans clé d'idempotence
    And une passe du catalogue le 2026-12-27 à 10:02
    And une passe du catalogue le 2026-12-27 à 10:10
    When Karim, de checkout-team, lit la note de Quotes API
    Then il lit le statut « agent-ready » à 96 % pour les agents, plafonné par « idempotent-creations »
    And la note est celle de la version 1.0, calculée le 2026-12-27 à 10:02
    When Nora, de sales-team, lit la note de Quotes API
    Then elle lit pourquoi la note a bougé :
      | quand            | version | cause    | agents                                         | humains                                   |
      | 2026-12-27 10:02 | 1.0     | contract | 166 / 166 agent-native → 161 / 166 agent-ready | 129 / 129 exemplary → 129 / 129 exemplary |

  @AC-03 @edge-case
  Scenario: S44_Une passe à laquelle Microcks ne répond pas ne ramène pas l'ancien contrat
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And Claims API passée de 1.0 à 1.1 avec le contrat « claims-api-1.0-with-examples.yaml »
    And une passe du catalogue le 2026-12-27 à 10:02
    And une passe du catalogue le 2026-12-27 à 10:10, à laquelle Microcks ne répond pas
    When Lina, de claims-team, lit la note de Claims API
    Then la note est celle de la version 1.1, calculée le 2026-12-27 à 10:02

  @AC-01 @edge-case
  Scenario: S45_Une API qui n'a pas pu être notée l'est à la passe qui voit son contrat corrigé
    Given Claims API 1.0, de claims-team, importée dans Microcks avec un contrat qui fait échouer la lecture
    When une passe du catalogue le 2026-12-27 à 10:00 signale que Claims API n'a pas pu être notée
    Given Claims API 1.0 réimportée avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:02
    When Lina, de claims-team, lit la note de Claims API
    Then elle lit « Agents : 67 / 149 » et « Humains : 63 / 132 »

  @AC-01 @error-path
  Scenario Outline: S46_Un contrat que Foundry ne sait pas noter laisse la dernière note
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And Claims API 1.0 réimportée avec un contrat <défaut>
    When une passe du catalogue le 2026-12-27 à 10:02 signale que Claims API n'a pas pu être notée
    And Lina, de claims-team, lit la note de Claims API
    Then la note est celle de la version 1.0, calculée le 2026-12-27 à 10:00

    Examples:
      | défaut                      |
      | illisible                   |
      | qui fait échouer la lecture |

  @AC-03 @edge-case
  Scenario: S47_Une grille plus récente, sur une autre instance de Foundry, garde sa note
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And Claims API 1.0 notée le 2026-12-27 à 10:01 par une grille que cette version de Foundry ne connaît pas
    And une passe du catalogue le 2026-12-27 à 10:02
    When Lina, de claims-team, lit la note de Claims API
    Then la note est celle de la version 1.0, calculée le 2026-12-27 à 10:01
    And la note n'a jamais bougé

  @AC-02 @edge-case
  Scenario: S48_Un contrat corrigé est noté à la passe qui voit finir les trente jours
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0-with-examples.yaml »
    And Claims API 1.0 notée par la première grille le 2026-12-27 à 10:00
    And une passe du catalogue le 2026-12-28 à 10:00
    And Claims API passée de 1.0 à 1.1 avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue lue le 2027-02-01 à 10:00 et notée à 10:01
    When Lina, de claims-team, lit la note de Claims API
    Then la note est celle de la version 1.1, calculée le 2027-02-01 à 10:01

  # Un contrat noté avant son import : rien n'est gardé.

  @AC-01 @AC-02 @happy-path
  Scenario: S49_L'agent de Lina note le contrat qu'elle vient de corriger, la note de l'API ne bouge pas
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Lina, de claims-team, fait noter le contrat « claims-api-1.0-with-examples.yaml » qu'elle n'a pas importé
    Then ce contrat vaut 77 / 149 pour les agents et 83 / 132 pour les humains
    And « permitted-values » y rapporte 11 / 15 aux agents, « described-operations » 15 / 15 aux humains
    And il reste à y corriger, d'abord, « described-fields » : 15 points pour les agents, 15 pour les humains
    When Lina, de claims-team, lit la note de Claims API
    Then il lit « Agents : 67 / 149 » et « Humains : 63 / 132 »
    And la note n'a jamais bougé

  @AC-03 @error-path
  Scenario Outline: S50_Un contrat illisible n'a pas de note, et la raison est dite
    When Lina, de claims-team, fait noter un contrat <défaut>
    Then la note est refusée : <raison>

    Examples:
      | défaut                                     | raison                                                         |
      | qui n'est ni de l'OpenAPI ni de l'AsyncAPI | NEITHER_OPENAPI_NOR_ASYNCAPI                                   |
      | qui écrit deux fois la même clé            | DUPLICATE_KEY                                                  |
      | plus grand que ce que Foundry lit          | TOO_LARGE                                                      |
      | qui renvoie à un autre document            | ContractNotSelfContained https://elsewhere.example.test/a.yaml |
      | que le lecteur ne comprend pas             | ContractNotSupported                                           |

  @AC-01 @error-path
  Scenario: S51_Un partenaire ne fait pas noter de contrat
    When un partenaire fait noter le contrat « claims-api-1.0.yaml »
    Then la lecture de la note lui est refusée

  # Une API d'événements (AsyncAPI) : ses propres critères, les mêmes familles et les mêmes statuts.

  @AC-01 @AC-02 @AC-06 @happy-path
  Scenario: S52_Lina lit la note de son API d'événements, critère par critère
    Given l'API d'événements Claims Events 1.0, de claims-team, importée dans Microcks avec le contrat « claims-events-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Lina, de claims-team, lit la note de Claims Events
    Then elle lit « Agents : 43 / 97 » et « Humains : 38 / 79 »
    And elle lit les points de chaque critère :
      | critère                | agents  | humains |
      | asyncapi-3             | 0 / 5   | 0 / 5   |
      | described-channels     | 2 / 5   | 5 / 10  |
      | explained-messages     | 5 / 10  | 5 / 10  |
      | defined-contents       | 10 / 10 | 10 / 10 |
      | described-event-fields | 10 / 15 | 6 / 10  |
      | conforming-messages    | 2 / 5   | 5 / 10  |
      | explained-exchanges    | 5 / 10  | 2 / 5   |
      | complete-broker        | 5 / 5   | 5 / 5   |
      | content-format         | 2 / 5   |         |
      | protocol-settings      | 0 / 2   |         |
      | followed-messages      | 0 / 5   |         |
      | recognised-duplicates  | 2 / 5   |         |
      | broker-access          | 0 / 10  | 0 / 10  |
      | encrypted-broker       | 0 / 5   |         |
      | event-contact          |         | 0 / 2   |
      | event-licence          |         | 0 / 2   |

  @AC-01 @AC-02 @happy-path
  Scenario: S53_Un contrat d'événements qui dit tout gagne tous les points
    Given l'API d'événements Quotes Events 1.0, de sales-team, importée dans Microcks avec le contrat « quotes-events-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Karim, de checkout-team, lit la note de Quotes Events
    Then il lit « Agents : 97 / 97 » et « Humains : 79 / 79 »

  @AC-05 @happy-path
  Scenario: S54_L'agent de Lina note un contrat d'événements avant son import
    When Lina, de claims-team, fait noter le contrat « quotes-events-1.0.yaml » qu'elle n'a pas importé
    Then ce contrat vaut 97 / 97 pour les agents et 79 / 79 pour les humains

  @AC-01 @edge-case
  Scenario: S55_Une API qui passe aux événements est notée avec leur grille
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And Claims API 1.0 réimportée comme API d'événements avec le contrat « quotes-events-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:02
    When Lina, de claims-team, lit la note de Claims API
    Then elle lit « Agents : 97 / 97 » et « Humains : 79 / 79 »

  # #1019

  @AC-01 @AC-03 @happy-path
  Scenario: S56_Lina apprend quelles dates et quelles listes ne suivent pas les autres
    Given Bookings API 1.0, de claims-team, importée dans Microcks avec le contrat « bookings-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Lina, de claims-team, lit la note de Bookings API
    Then elle lit « written-dates : 3 / 5 » pour les agents
    And elle lit « written-dates : 3 / 5 » pour les humains
    And elle lit « one-way-to-page : 0 / 2 » pour les agents
    And elle lit « one-way-to-page : 0 / 2 » pour les humains
    And elle lit plus loin quoi corriger :
      | critère         | agents | humains | combien | où                       |
      | written-dates   | +2     | +2      | 1       | GET /guests › birthDate  |
      | one-way-to-page | +2     | +2      | 1       | GET /guests              |

  # #1021 : ce qui est trop lourd pour un agent, sans effet sur les points.

  @AC-01 @AC-03 @AC-04 @AC-05 @happy-path
  Scenario: S57_Lina apprend ce que son API fait lire et écrire de trop à un agent
    Given Shipments API 1.0, de claims-team, importée dans Microcks avec le contrat « shipments-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Lina, de claims-team, lit la note de Shipments API
    Then elle lit ce qui est trop lourd pour un agent :
      | correction    | combien | où              | poids                                                                      |
      | lighten-sends | 1       | POST /shipments | 3 champs, 6 niveaux                                                        |
      | write-maximum | 2       | GET /carriers   | 20 tokens par ligne, 501 lignes de trop, sans maximum, 100 conseillées    |
      | write-maximum | 2       | GET /shipments  | 10 tokens par ligne, 1001 lignes de trop, sans maximum, 100 conseillées    |
      | lower-maximum | 1       | GET /parcels    | 25 tokens par ligne, 401 lignes de trop, 1000 au maximum, 100 conseillées |

  @AC-02 @AC-06 @AC-07 @happy-path
  Scenario: S58_Lina écrit les maximums et allège l'envoi, l'alerte s'éteint et la note ne bouge pas
    Given Shipments API 1.0, de claims-team, importée dans Microcks avec le contrat « shipments-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And Shipments API 1.0 réimportée avec le contrat « shipments-api-1.0.yaml », avec un maximum à chaque liste et un envoi plus léger
    And une passe du catalogue le 2026-12-27 à 10:02
    When Lina, de claims-team, lit la note de Shipments API
    Then elle lit que rien n'est trop lourd pour un agent
    And la note n'a jamais bougé

  @AC-09 @edge-case
  Scenario: S59_Karim, d'une autre équipe, ne lit pas ce qui est trop lourd
    Given Shipments API 1.0, de claims-team, importée dans Microcks avec le contrat « shipments-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    When Karim, de checkout-team, lit la note de Shipments API
    Then il ne lit pas ce qui est trop lourd pour un agent

  @AC-08 @happy-path
  Scenario: S60_L'agent de Lina apprend la même chose d'un contrat qu'elle n'a pas importé
    When Lina, de claims-team, fait noter le contrat « shipments-api-1.0.yaml » qu'elle n'a pas importé
    Then ce contrat est trop lourd pour un agent :
      | correction    | combien |
      | lighten-sends | 1       |
      | write-maximum | 2       |
      | lower-maximum | 1       |

  @AC-01 @edge-case
  Scenario: S61_Une API d'événements n'a rien de trop lourd à corriger
    When Lina, de claims-team, fait noter le contrat « quotes-events-1.0.yaml » qu'elle n'a pas importé
    Then ce contrat n'a rien de trop lourd pour un agent
