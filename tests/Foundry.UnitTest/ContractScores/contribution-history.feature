@contribution-history
Feature: Nadia lit quand et pourquoi l'apport de Foundry et Microcks a bougé

  Chaque passe du catalogue garde l'apport de chaque API. Quand il bouge, l'historique le dit, à part des mouvements de la
  note du contrat : la date, le total avant et après et, pour l'équipe propriétaire, les besoins dont les points ont changé.
  La carte du catalogue montre le total gardé par la dernière passe.

  Background:
    Given Claims API, de claims-team, dont une opération sur deux a un mock
    And une passe du catalogue le 27/12/2026 à 10:00

  @AC-02 @walking-skeleton @happy-path
  Scenario: S1_Des exemples importés dans Microcks font monter l'apport, et l'historique le dit
    Given un mock répond pour chaque opération de Claims API
    And une passe du catalogue le 27/12/2026 à 10:10
    When Lina, de claims-team, lit l'historique de l'apport de Claims API
    Then elle lit ces mouvements :
      | date             | avant   | après   | besoins              |
      | 27/12/2026 10:10 | 10 / 40 | 15 / 40 | mock 5 / 10 → 10 / 10 |

  @AC-02 @happy-path
  Scenario: S2_Une autre équipe lit le total avant et après, sans les besoins
    Given un mock répond pour chaque opération de Claims API
    And une passe du catalogue le 27/12/2026 à 10:10
    When Nadia, de platform-team, lit l'historique de l'apport de Claims API
    Then elle lit ces mouvements :
      | date             | avant   | après   | besoins |
      | 27/12/2026 10:10 | 10 / 40 | 15 / 40 |         |

  @AC-02 @edge-case
  Scenario: S3_Rien n'a bougé, rien n'est dit
    Given une passe du catalogue le 27/12/2026 à 10:10
    When Lina, de claims-team, lit l'historique de l'apport de Claims API
    Then elle ne lit aucun mouvement

  @AC-02 @edge-case
  Scenario: S4_Une API jamais passée a un apport et aucun mouvement
    Given Quotes API, de claims-team, arrive après la passe
    When Lina, de claims-team, lit l'historique de l'apport de Quotes API
    Then elle ne lit aucun mouvement

  @AC-02 @edge-case
  Scenario: S5_Un changement à signaler entre dans le total, et l'historique dit d'où vient la baisse de la part
    Given Claims API change de version, sans comparaison
    And une passe du catalogue le 27/12/2026 à 10:10
    When Lina, de claims-team, lit l'historique de l'apport de Claims API
    Then elle lit ces mouvements :
      | date             | avant   | après   | besoins                    |
      | 27/12/2026 10:10 | 10 / 40 | 10 / 45 | told-changes 0 / 0 → 0 / 5 |

  @AC-02 @edge-case
  Scenario: S12_Un besoin qui n'a plus rien à juger sort du total, dit après les autres
    Given Claims API change de version, sans comparaison
    And une passe du catalogue le 27/12/2026 à 10:10
    And Claims API n'a plus qu'une opération sur deux avec un mock, et gagne un dépôt SDK
    And une passe du catalogue le 27/12/2026 à 10:20
    When Lina, de claims-team, lit l'historique de l'apport de Claims API
    Then elle lit ces mouvements :
      | date             | avant   | après   | besoins                                                |
      | 27/12/2026 10:20 | 10 / 45 | 15 / 40 | typed-client 0 / 5 → 5 / 5, told-changes 0 / 5 → 0 / 0 |
      | 27/12/2026 10:10 | 10 / 40 | 10 / 45 | told-changes 0 / 0 → 0 / 5                             |

  @AC-02 @edge-case
  Scenario: S6_Le mouvement le plus récent vient en premier, un besoin qui en compense un autre est dit aussi
    Given un mock répond pour chaque opération de Claims API
    And une passe du catalogue le 27/12/2026 à 10:10
    And Claims API n'a plus qu'une opération sur deux avec un mock, et gagne un dépôt SDK
    And une passe du catalogue le 27/12/2026 à 10:20
    When Lina, de claims-team, lit l'historique de l'apport de Claims API
    Then elle lit ces mouvements :
      | date             | avant   | après   | besoins                                            |
      | 27/12/2026 10:20 | 15 / 40 | 15 / 40 | mock 10 / 10 → 5 / 10, typed-client 0 / 5 → 5 / 5 |
      | 27/12/2026 10:10 | 10 / 40 | 15 / 40 | mock 5 / 10 → 10 / 10                              |

  @AC-02 @edge-case
  Scenario: S7_Ce que la passe n'a pas pu lire ne fait pas bouger l'apport gardé
    Given une partie de Claims API ne se lit plus
    And une passe du catalogue le 27/12/2026 à 10:10
    And un mock répond pour chaque opération de Claims API
    And une passe du catalogue le 27/12/2026 à 10:20
    When Lina, de claims-team, lit l'historique de l'apport de Claims API
    Then elle lit ces mouvements :
      | date             | avant   | après   | besoins              |
      | 27/12/2026 10:20 | 10 / 40 | 15 / 40 | mock 5 / 10 → 10 / 10 |

  @AC-02 @edge-case
  Scenario: S8_Les trente derniers mouvements sont gardés
    Given 31 passes où le mock de Claims API apparaît et disparaît tour à tour
    When Lina, de claims-team, lit l'historique de l'apport de Claims API
    Then elle lit 30 mouvements

  @AC-02 @edge-case
  Scenario: S9_Une API illisible n'empêche pas de garder l'apport des autres
    Given Broken API, de claims-team, dont la lecture échoue
    And un mock répond pour chaque opération de Claims API
    When une passe du catalogue le 27/12/2026 à 10:10 échoue en nommant Broken API
    And Lina, de claims-team, lit l'historique de l'apport de Claims API
    Then elle lit ces mouvements :
      | date             | avant   | après   | besoins              |
      | 27/12/2026 10:10 | 10 / 40 | 15 / 40 | mock 5 / 10 → 10 / 10 |

  @AC-01 @happy-path
  Scenario: S10_La carte du catalogue montre l'apport gardé, à côté des deux statuts
    Given un mock répond pour chaque opération de Claims API
    When Nadia, de platform-team, lit les notes du catalogue
    Then la carte de Claims API montre « +10 » sur 40

  @AC-01 @edge-case
  Scenario: S11_Une API notée dont l'apport n'est pas encore gardé n'en montre aucun
    Given Quotes API, de claims-team, arrive après la passe
    When Nadia, de platform-team, lit les notes du catalogue
    Then la carte de Quotes API ne montre aucun apport
