@contract-score
Feature: Lina lit à coup sûr la note du dernier contrat de son API

  Chaque passe du catalogue garde une tâche par contrat à noter. Foundry fait celles qui sont dues à la passe, puis chaque
  minute : à faire, réalisée quand la note est gardée, terminée quand elle a été relue et qu'elle est celle du dernier contrat.
  Cinq essais en une heure, puis la tâche est en échec et l'équipe propriétaire peut la relancer.

  @AC-01 @AC-06 @walking-skeleton @happy-path
  Scenario: S1_Un contrat importé est noté sans que personne n'ouvre la page
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    When une passe du catalogue voit les contrats le 2026-12-27 à 10:00
    Then Lina, de claims-team, lit que la note de Claims API 1.0 est à faire
    When les notes dues sont faites le 2026-12-27 à 10:01
    Then Lina, de claims-team, lit que la note de Claims API 1.0 est réalisée
    When les notes dues sont faites le 2026-12-27 à 10:02
    Then Lina, de claims-team, lit que la note de Claims API 1.0 est terminée
    And un seul calcul a été fait
    When Lina, de claims-team, lit la note de Claims API
    Then la note est celle de la version 1.0, calculée le 2026-12-27 à 10:01

  @AC-01 @happy-path
  Scenario: S2_Une nouvelle version rouvre la tâche, et l'ancienne note reste lisible en attendant
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And Claims API passée de 1.0 à 1.1 avec le contrat « claims-api-1.0-with-examples.yaml »
    When une passe du catalogue voit les contrats le 2026-12-27 à 10:10
    Then Karim, de checkout-team, lit que la note de Claims API 1.1 est à faire
    When Karim, de checkout-team, lit la note de Claims API
    Then la note est celle de la version 1.0, calculée le 2026-12-27 à 10:00

  @AC-02 @error-path
  Scenario Outline: S3_Foundry arrêté au milieu d'un calcul le reprend à son redémarrage, sans deux lignes d'historique
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And Claims API passée de 1.0 à 1.1 avec le contrat « claims-api-1.0-with-examples.yaml »
    And une passe du catalogue le 2026-12-27 à 10:10, où Foundry s'arrête <moment>
    When les notes dues sont faites le 2026-12-27 à 10:11
    Then Lina, de claims-team, lit que la note de Claims API 1.1 est <état>
    When Lina, de claims-team, lit la note de Claims API
    Then la note est celle de la version 1.1, calculée le 2026-12-27 à <calcul>
    And la note a bougé une seule fois

    Examples:
      | moment                          | état     | calcul |
      | avant de garder la note         | réalisée | 10:11  |
      | juste après avoir gardé la note | terminée | 10:10  |

  @AC-03 @error-path
  Scenario: S4_Un calcul qui échoue est essayé cinq fois en une heure, puis passe en échec
    Given Claims API 1.0, de claims-team, importée dans Microcks avec un contrat qui fait échouer la lecture
    When une passe du catalogue voit les contrats le 2026-12-27 à 10:00
    And les notes dues sont faites chaque minute le 2026-12-27, de 10:00 à 12:00
    Then les calculs ont été essayés à 10:00, 10:05, 10:15, 10:30, 11:00
    And Lina, de claims-team, lit que la note de Claims API 1.0 est en échec

  @AC-03 @edge-case
  Scenario: S5_Avant le dernier essai, la tâche reste à faire
    Given Claims API 1.0, de claims-team, importée dans Microcks avec un contrat qui fait échouer la lecture
    When une passe du catalogue voit les contrats le 2026-12-27 à 10:00
    And les notes dues sont faites chaque minute le 2026-12-27, de 10:00 à 10:59
    Then Lina, de claims-team, lit que la note de Claims API 1.0 est à faire

  @AC-02 @AC-03 @edge-case
  Scenario: S6_Un contrat qui arrête Foundry à chaque calcul n'est pas essayé sans fin
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And 5 passes du catalogue le 2026-12-27 à 10:00, où Foundry s'arrête avant de garder la note
    When les notes dues sont faites le 2026-12-27 à 10:01
    Then Lina, de claims-team, lit que la note de Claims API 1.0 est en échec
    And 5 calculs ont été faits

  @AC-04 @happy-path
  Scenario: S7_En échec, la dernière note reste, et l'équipe propriétaire relance cinq essais
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And Claims API 1.0 réimportée avec un contrat qui fait échouer la lecture
    And une passe du catalogue voit les contrats le 2026-12-27 à 10:10
    And les notes dues sont faites chaque minute le 2026-12-27, de 10:10 à 12:00
    When Lina, de claims-team, lit la note de Claims API
    Then la note est celle de la version 1.0, calculée le 2026-12-27 à 10:00
    And Lina, de claims-team, peut relancer la note de Claims API
    And Karim, de checkout-team, ne peut pas relancer la note de Claims API
    When Lina, de claims-team, relance la note de Claims API le 2026-12-27 à 14:00
    Then Lina, de claims-team, lit que la note de Claims API 1.0 est à faire
    When les notes dues sont faites chaque minute le 2026-12-27, de 14:00 à 16:00
    Then les calculs ont été essayés à 10:10, 10:15, 10:25, 10:40, 11:10, 14:00, 14:05, 14:15, 14:30, 15:00
    And Lina, de claims-team, lit que la note de Claims API 1.0 est en échec

  @AC-04 @error-path
  Scenario: S8_Une autre équipe ne relance rien, un partenaire non plus
    Given Claims API 1.0, de claims-team, importée dans Microcks avec un contrat qui fait échouer la lecture
    And une passe du catalogue voit les contrats le 2026-12-27 à 10:00
    And les notes dues sont faites chaque minute le 2026-12-27, de 10:00 à 12:00
    When Karim, de checkout-team, relance la note de Claims API le 2026-12-27 à 14:00
    Then Karim, de checkout-team, lit que la note de Claims API 1.0 est en échec
    When un partenaire relance la note de Claims API
    Then la lecture de la note lui est refusée

  @AC-04 @edge-case
  Scenario: S9_Relancer une note qui n'est pas en échec ne change rien
    Given Claims API 1.0, de claims-team, importée dans Microcks avec un contrat qui fait échouer la lecture
    And une passe du catalogue voit les contrats le 2026-12-27 à 10:00
    And les notes dues sont faites chaque minute le 2026-12-27, de 10:00 à 10:01
    When Lina, de claims-team, relance la note de Claims API le 2026-12-27 à 10:02
    And Lina, de claims-team, relance la note de Quotes API le 2026-12-27 à 10:02
    And les notes dues sont faites chaque minute le 2026-12-27, de 10:02 à 10:06
    Then les calculs ont été essayés à 10:00, 10:05

  @AC-03 @AC-05 @happy-path
  Scenario: S10_Un nouveau contrat remplace la tâche en échec
    Given Claims API 1.0, de claims-team, importée dans Microcks avec un contrat qui fait échouer la lecture
    And une passe du catalogue voit les contrats le 2026-12-27 à 10:00
    And les notes dues sont faites chaque minute le 2026-12-27, de 10:00 à 12:00
    And une passe du catalogue voit les contrats le 2026-12-27 à 12:10
    When les notes dues sont faites le 2026-12-27 à 12:10
    Then Lina, de claims-team, lit que la note de Claims API 1.0 est en échec
    Given Claims API 1.0 réimportée avec le contrat « claims-api-1.0.yaml »
    When une passe du catalogue le 2026-12-27 à 12:20
    Then Lina, de claims-team, lit que la note de Claims API 1.0 est réalisée

  @AC-05 @error-path
  Scenario Outline: S11_Ce qui est perdu est retrouvé à la passe suivante
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And <perte>
    When une passe du catalogue le 2026-12-27 à 10:10
    Then Lina, de claims-team, lit que la note de Claims API 1.0 est <état>
    When Lina, de claims-team, lit la note de Claims API
    Then la note est celle de la version 1.0, calculée le 2026-12-27 à <calcul>

    Examples:
      | perte                                | état     | calcul |
      | la tâche de Claims API est perdue    | terminée | 10:00  |
      | la tâche de Claims API est illisible | terminée | 10:00  |
      | la note de Claims API est perdue     | réalisée | 10:10  |

  @AC-01 @edge-case
  Scenario: S12_Un contrat changé entre la passe et le calcul est celui qui est noté
    Given Claims API 1.0, de claims-team, importée dans Microcks avec un contrat qui fait échouer la lecture
    And une passe du catalogue voit les contrats le 2026-12-27 à 10:00
    And les notes dues sont faites chaque minute le 2026-12-27, de 10:00 à 10:01
    And Claims API 1.0 réimportée avec le contrat « claims-api-1.0.yaml »
    And les contrats sont relus le 2026-12-27 à 10:04
    When les notes dues sont faites le 2026-12-27 à 10:05
    Then Lina, de claims-team, lit que la note de Claims API 1.0 est réalisée

  @AC-04 @edge-case
  Scenario Outline: S13_Sans contrat à noter ou sans droit de le voir, il n'y a pas d'état
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And <raison>
    And les contrats sont relus le 2026-12-27 à 10:10
    When Karim, de checkout-team, lit où en est la note de Claims API
    Then il ne lit aucun état

    Examples:
      | raison                                      |
      | Claims API 1.0 réimportée comme API GraphQL |
      | Claims API 1.0 retirée de Microcks          |
      | claims-team rend Claims API privée          |

  @AC-04 @error-path
  Scenario: S14_Un partenaire ne lit pas où en est la note
    When un partenaire lit où en est la note de Claims API
    Then la lecture de la note lui est refusée

  @AC-03 @error-path
  Scenario Outline: S15_Un contrat que Foundry ne peut pas lire n'est jamais dit à jour
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And <import>
    When une passe du catalogue voit les contrats le 2026-12-27 à 10:10
    Then Lina, de claims-team, lit que la note de Claims API <version> est à faire
    When les notes dues sont faites chaque minute le 2026-12-27, de 10:10 à 12:00
    Then les calculs ont été essayés à 10:10, 10:15, 10:25, 10:40, 11:10
    And Lina, de claims-team, lit que la note de Claims API <version> est en échec

    Examples:
      | import                                                        | version |
      | Claims API 1.0 réimportée avec un contrat illisible           | 1.0     |
      | Claims API passée de 1.0 à 1.1 avec un contrat illisible      | 1.1     |

  @AC-03 @error-path
  Scenario: S16_Un premier import que Foundry ne peut pas lire finit en échec, puis le contrat corrigé est noté
    Given Claims API 1.0, de claims-team, importée dans Microcks avec un contrat illisible
    When une passe du catalogue voit les contrats le 2026-12-27 à 10:00
    And les notes dues sont faites chaque minute le 2026-12-27, de 10:00 à 12:00
    Then Lina, de claims-team, lit que la note de Claims API 1.0 est en échec
    Given Claims API 1.0 réimportée avec le contrat « claims-api-1.0.yaml »
    When une passe du catalogue le 2026-12-27 à 12:10
    Then Lina, de claims-team, lit que la note de Claims API 1.0 est réalisée

  @AC-01 @edge-case
  Scenario: S17_Une version dont Microcks ne donne pas encore le contrat est à noter
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And Claims API passée de 1.0 à 1.1, dont Microcks ne donne pas encore le contrat
    When une passe du catalogue voit les contrats le 2026-12-27 à 10:10
    Then Lina, de claims-team, lit que la note de Claims API 1.1 est à faire
    When les notes dues sont faites chaque minute le 2026-12-27, de 10:10 à 12:00
    Then Lina, de claims-team, lit que la note de Claims API 1.1 est en échec
    Given Claims API 1.1 réimportée avec le contrat « claims-api-1.0.yaml »
    When une passe du catalogue le 2026-12-27 à 12:10
    Then Lina, de claims-team, lit que la note de Claims API 1.1 est réalisée

  @AC-03 @error-path
  Scenario: S18_Une note gardée qui ne se relit pas compte comme un essai
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue voit les contrats le 2026-12-27 à 10:00
    When les notes dues sont faites chaque minute le 2026-12-27, de 10:00 à 12:00, sans pouvoir relire les notes gardées
    Then les calculs ont été essayés à 10:00, 10:05, 10:15, 10:30, 11:00
    And Lina, de claims-team, lit que la note de Claims API 1.0 est en échec

  @AC-05 @edge-case
  Scenario: S19_Le délai de trente jours finit même quand le dernier contrat est en échec
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0-with-examples.yaml »
    And Claims API 1.0 notée par la première grille le 2026-12-27 à 10:00
    And une passe du catalogue le 2026-12-28 à 10:00
    And Claims API 1.0 réimportée avec un contrat illisible
    And une passe du catalogue voit les contrats le 2026-12-29 à 10:00
    And les notes dues sont faites chaque minute le 2026-12-29, de 10:00 à 12:00
    When une passe du catalogue le 2027-01-27 à 10:00
    And Lina, de claims-team, lit la note de Claims API
    Then il lit le statut « almost-ready » à 62 % pour les humains, sans plafond
    And Lina, de claims-team, lit que la note de Claims API 1.0 est en échec

  @AC-05 @edge-case
  Scenario: S20_Une nouvelle grille redonne ses essais à une note en échec
    Given Claims API 1.0, de claims-team, importée dans Microcks avec un contrat qui fait échouer la lecture
    And une passe du catalogue voit les contrats le 2026-12-27 à 10:00
    And les notes dues sont faites chaque minute le 2026-12-27, de 10:00 à 12:00
    And la note de Claims API avait échoué avec la grille précédente
    When une passe du catalogue voit les contrats le 2026-12-27 à 12:10
    Then Lina, de claims-team, lit que la note de Claims API 1.0 est à faire

  @AC-05 @edge-case
  Scenario: S21_Un nouveau contrat attend l'instance qui a la grille la plus récente, sans perdre d'essai
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And Claims API 1.0 notée le 2026-12-27 à 10:01 par une grille que cette version de Foundry ne connaît pas
    And Claims API passée de 1.0 à 1.1 avec le contrat « claims-api-1.0-with-examples.yaml »
    When une passe du catalogue voit les contrats le 2026-12-27 à 10:10
    And les notes dues sont faites chaque minute le 2026-12-27, de 10:10 à 12:00
    Then Lina, de claims-team, lit que la note de Claims API 1.1 est à faire
    And un seul calcul a été fait

  @AC-04 @error-path
  Scenario: S22_Un lecteur de l'équipe propriétaire ne relance rien
    Given Claims API 1.0, de claims-team, importée dans Microcks avec un contrat qui fait échouer la lecture
    And une passe du catalogue voit les contrats le 2026-12-27 à 10:00
    And les notes dues sont faites chaque minute le 2026-12-27, de 10:00 à 12:00
    Then Paul, lecteur de claims-team, ne peut pas relancer la note de Claims API
    When Paul, lecteur de claims-team, relance la note de Claims API le 2026-12-27 à 14:00
    Then Lina, de claims-team, lit que la note de Claims API 1.0 est en échec

  @AC-04 @edge-case
  Scenario: S23_Un contrat relu mais pas encore vu par une tâche n'est pas dit à jour
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue le 2026-12-27 à 10:00
    And une passe du catalogue le 2026-12-27 à 10:10
    And Claims API 1.0 réimportée avec le contrat « claims-api-1.0-with-examples.yaml »
    When les contrats sont relus le 2026-12-27 à 10:20
    Then Lina, de claims-team, lit que la note de Claims API 1.0 est à faire

  @AC-03 @error-path
  Scenario: S24_Une note gardée puis introuvable n'est pas refaite sans fin
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And une passe du catalogue voit les contrats le 2026-12-27 à 10:00
    When les notes dues sont faites chaque minute le 2026-12-27, de 10:00 à 12:00, sans qu'aucune note gardée ne se retrouve
    Then 5 calculs ont été faits
    And Lina, de claims-team, lit que la note de Claims API 1.0 est en échec

  @AC-04 @edge-case
  Scenario: S25_Une API sans aucun contrat dans Microcks n'a pas d'état
    Given Claims API 1.0, de claims-team, importée dans Microcks avec le contrat « claims-api-1.0.yaml »
    And Claims API passée de 1.0 à 1.1, dont Microcks ne donne pas encore le contrat
    When une passe du catalogue le 2026-12-27 à 10:00
    And Lina, de claims-team, lit où en est la note de Claims API
    Then il ne lit aucun état
