@contribution
Feature: L'équipe est créditée de ce que Foundry suit d'une API : son trafic, ses versions et ses clients

  Trois besoins de plus, au même titre que les autres (docs/domain/event-model/contract-score/grid.md) : le contrat comparé au
  trafic observé, chaque écart accepté ou corrigé (10 points), les changements signalés entre la version en vigueur et la précédente
  (5 points), un dépôt SDK relié (5 points). Une API sans version précédente est notée sur 40, les autres sur 45. Le dernier
  résultat connu reste, avec sa date, quand le trafic manque ou ne se lit pas.

  Background:
    Given Claims API 1.0, de claims-team, aux trois opérations declareClaim, getClaim et closeClaim

  @AC-01 @AC-02 @walking-skeleton @happy-path
  Scenario: F1_Chaque écart accepté donne les dix points du trafic à la fin de la passe, sur 40 avec une seule version
    Given le trafic de Claims API comparé le 27/12/2026 à 09:00 montre 2 écarts, dont 2 acceptés
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then elle lit les points de chaque besoin :
      | besoin            | points  |
      | mock              | 0 / 10  |
      | reviewed-examples | 0 / 10  |
      | compared-traffic  | 10 / 10 |
      | owner             | 5 / 5   |
      | typed-client      | 0 / 5   |
    And son apport est de 15 points sur 40
    And son dernier trafic comparé date du 27/12/2026 à 09:00

  @AC-01 @edge-case
  Scenario Outline: F2_Un écart ni accepté ni corrigé retient les points, un écart corrigé ne compte plus
    Given le trafic de Claims API comparé le 27/12/2026 à 08:00 montre 2 écarts, dont 1 accepté
    And une passe du catalogue
    And le trafic de Claims API comparé le 27/12/2026 à 09:00 montre <trouvés> écarts, dont <acceptés> acceptés
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin compared-traffic a <points>

    Examples:
      | trouvés | acceptés | points  |
      | 2       | 1        | 0 / 10  |
      | 1       | 1        | 10 / 10 |
      | 0       | 0        | 10 / 10 |

  @AC-01 @edge-case
  Scenario Outline: F3_Sans trafic dans la fenêtre, le dernier résultat reste avec sa date
    Given le trafic de Claims API comparé le 20/12/2026 à 09:00 montre 2 écarts, dont <acceptés> acceptés
    And une passe du catalogue
    And plus aucun trafic de Claims API dans la fenêtre
    And une passe du catalogue
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin compared-traffic a <points>
    And son dernier trafic comparé date du 20/12/2026 à 09:00

    Examples:
      | acceptés | points  |
      | 2        | 10 / 10 |
      | 1        | 0 / 10  |

  @AC-01 @edge-case
  Scenario: F4_Une API dont le trafic n'a jamais été comparé attend ces points, sans date
    Given une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin compared-traffic a 0 / 10
    And aucun trafic n'a été comparé

  @AC-01 @error-path
  Scenario: F5_Une décision illisible ne retire pas les points du trafic
    Given le trafic de Claims API comparé le 26/12/2026 à 09:00 montre 2 écarts, dont 2 acceptés
    And une passe du catalogue
    And le trafic de Claims API comparé le 27/12/2026 à 09:00 montre 2 écarts, dont 0 acceptés
    And une partie des compteurs ou des décisions du trafic est illisible
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin compared-traffic a 10 / 10
    And son dernier trafic comparé date du 26/12/2026 à 09:00

  @AC-01 @error-path
  Scenario: F6_Aucun total tant que l'état du trafic n'a jamais été dit
    Given une passe du catalogue
    And les opérations de Claims API gardées avant que le trafic ne compte
    When Nadia, de platform-team, lit l'apport de Claims API
    Then elle ne lit aucun apport

  @AC-01 @error-path
  Scenario Outline: F7_Aucun total tant que le seul trafic compté n'a pas pu être lu en entier
    Given <passé>
    And le trafic de Claims API comparé le 27/12/2026 à 09:00 montre 2 écarts, dont 0 acceptés
    And une partie des compteurs ou des décisions du trafic est illisible
    And une passe du catalogue
    When Nadia, de platform-team, lit l'apport de Claims API
    Then elle ne lit aucun apport

    Examples:
      | passé                                           |
      | plus aucun trafic de Claims API dans la fenêtre |
      | une passe du catalogue                          |

  @AC-01 @error-path
  Scenario: F24_Un trafic lu en partie puis sorti de la fenêtre ne devient pas un trafic jamais comparé
    Given le trafic de Claims API comparé le 20/12/2026 à 09:00 montre 2 écarts, dont 0 acceptés
    And une partie des compteurs ou des décisions du trafic est illisible
    And une passe du catalogue
    And plus aucun trafic de Claims API dans la fenêtre
    And une passe du catalogue
    When Nadia, de platform-team, lit l'apport de Claims API
    Then elle ne lit aucun apport
    Given le trafic de Claims API comparé le 27/12/2026 à 09:00 montre 2 écarts, dont 2 acceptés
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin compared-traffic a 10 / 10

  @AC-01 @error-path
  Scenario: F25_Des compteurs illisibles qui ne disent pas de quelle API ils parlent gardent le dernier résultat
    Given le trafic de Claims API comparé le 26/12/2026 à 09:00 montre 2 écarts, dont 2 acceptés
    And une passe du catalogue
    And plus aucun trafic de Claims API dans la fenêtre
    And une partie des compteurs ou des décisions du trafic est illisible
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin compared-traffic a 10 / 10
    And son dernier trafic comparé date du 26/12/2026 à 09:00

  @AC-01 @error-path
  Scenario: F26_Sans dernier résultat, ces compteurs illisibles retiennent le total jusqu'à leur réparation
    Given une passe du catalogue
    And une partie des compteurs ou des décisions du trafic est illisible
    And une passe du catalogue
    When Nadia, de platform-team, lit l'apport de Claims API
    Then elle ne lit aucun apport
    Given plus aucun trafic de Claims API dans la fenêtre
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin compared-traffic a 0 / 10
    And aucun trafic n'a été comparé

  @AC-01 @edge-case
  Scenario: F8_Une nouvelle version attend son propre trafic, une API qui revient retrouve le sien
    Given le trafic de Claims API comparé le 26/12/2026 à 09:00 montre 0 écarts, dont 0 acceptés
    And une passe du catalogue
    And plus aucun trafic de Claims API dans la fenêtre
    And une passe où Microcks ne sert plus Claims API
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin compared-traffic a 10 / 10
    Given Claims API passe en version 1.1
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin compared-traffic a 0 / 10
    And aucun trafic n'a été comparé

  @AC-02 @happy-path
  Scenario: F9_Une nouvelle version comparée à la précédente donne cinq points, sur 45
    Given une passe du catalogue
    And Foundry a comparé la version 1.1 à la 1.0, puis elle est fusionnée
    And Claims API passe en version 1.1
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then elle lit les points de chaque besoin :
      | besoin            | points |
      | mock              | 0 / 10 |
      | reviewed-examples | 0 / 10 |
      | compared-traffic  | 0 / 10 |
      | told-changes      | 5 / 5  |
      | owner             | 5 / 5  |
      | typed-client      | 0 / 5  |
    And son apport est de 10 points sur 45

  @AC-02 @edge-case
  Scenario: F10_Une version arrivée sans comparaison laisse les cinq points à gagner
    Given une passe du catalogue
    And Claims API passe en version 1.1
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin told-changes a 0 / 5
    And son apport est de 5 points sur 45

  @AC-02 @edge-case
  Scenario: F11_Seul le dernier changement compte, pas ceux d'avant
    Given une passe du catalogue
    And Foundry a comparé la version 1.1 à la 1.0, puis elle est fusionnée
    And Claims API passe en version 1.1
    And une passe du catalogue
    And Claims API passe en version 1.2
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin told-changes a 0 / 5

  @AC-02 @edge-case
  Scenario: F12_Proposer la version suivante ne fait pas perdre les changements déjà signalés
    Given une passe du catalogue
    And Foundry a comparé la version 1.1 à la 1.0, puis elle est fusionnée
    And Claims API passe en version 1.1
    And une passe du catalogue
    And Foundry compare la version 1.2, encore proposée, à la 1.1
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin told-changes a 5 / 5

  @AC-02 @edge-case
  Scenario: F18_Abandonner la proposition de la version suivante ne les fait pas perdre non plus
    Given une passe du catalogue
    And Foundry a comparé la version 1.1 à la 1.0, puis elle est fusionnée
    And Claims API passe en version 1.1
    And une passe du catalogue
    And Foundry compare la version 1.2, encore proposée, à la 1.1
    And une passe du catalogue
    And toutes les propositions sont closes, seules les comparaisons gardées restent
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin told-changes a 5 / 5

  @AC-02 @error-path
  Scenario: F13_Des changements dont Foundry n'a plus la trace ne sont pas comptés zéro
    Given une passe du catalogue
    And Foundry compare la version 1.2, encore proposée, à la 1.1
    And Claims API passe en version 1.1
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin told-changes n'est pas compté
    And son apport est de 5 points sur 40

  @AC-02 @edge-case
  Scenario: F19_Un changement signalé compte encore quand une proposition plus récente l'a remplacé puis a été close
    Given une passe du catalogue
    And Foundry a comparé la version 1.1 à la 1.0, puis elle est fusionnée
    And Foundry compare la version 1.2, encore proposée, à la 1.0
    And une passe du catalogue
    And toutes les propositions sont closes, seules les comparaisons gardées restent
    And Claims API passe en version 1.1
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin told-changes a 5 / 5

  @AC-02 @error-path
  Scenario: F20_Un changement signalé compte encore quand la proposition suivante part toujours de la version d'avant
    Given une passe du catalogue
    And Foundry a comparé la version 1.1 à la 1.0, puis elle est fusionnée
    And Foundry compare la version 1.2, encore proposée, à la 1.0
    And Claims API passe en version 1.1
    And une passe du catalogue
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin told-changes a 5 / 5

  @AC-02 @edge-case
  Scenario: F21_Une version plus ancienne que Microcks sert encore est une version précédente
    Given une passe où Microcks sert aussi Claims API 0.9
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin told-changes a 0 / 5
    And son apport est de 5 points sur 45

  @AC-02 @edge-case
  Scenario: F22_Une version seulement proposée ne fait pas de la première une deuxième version
    Given Foundry compare la version 1.1, encore proposée, à la 1.0
    And Claims API passe en version 1.1
    And une passe où Microcks sert aussi Claims API 1.0
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin told-changes n'est pas compté

  @AC-02 @edge-case
  Scenario: F23_Une version retirée ne laisse aucun changement à signaler dans celle d'avant
    Given une passe du catalogue
    And Claims API passe en version 1.1
    And une passe du catalogue
    And Claims API passe en version 1.0
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin told-changes n'est pas compté

  @AC-03 @happy-path
  Scenario Outline: F14_Un dépôt SDK relié donne cinq points, quelle que soit sa forge
    Given une passe du catalogue
    And le dépôt SDK <dépôt> sur <forge> est donné à Claims API
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin typed-client a 5 / 5
    And son apport est de 10 points sur 40

    Examples:
      | dépôt             | forge        |
      | claims/claims-sdk | GitHub       |
      | claims/sdk/csharp | Azure DevOps |

  @AC-03 @edge-case
  Scenario: F15_Le dépôt SDK d'une autre API, ou celui dont la pipeline est révoquée, ne compte pas
    Given une passe du catalogue
    And le dépôt SDK payments/payments-sdk sur GitHub est donné à Payments API
    And le dépôt SDK claims/claims-sdk sur GitHub est donné à Claims API
    And la pipeline du dépôt SDK claims/claims-sdk est révoquée
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin typed-client a 0 / 5
    Given le dépôt SDK claims/claims-sdk sur GitHub est donné de nouveau à Claims API
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin typed-client a 5 / 5

  @AC-03 @error-path
  Scenario: F16_Aucun total tant qu'on ne sait pas si le dépôt SDK est révoqué
    Given une passe du catalogue
    And le dépôt SDK claims/claims-sdk sur GitHub est donné à Claims API
    And les pipelines révoquées ne se lisent plus
    When Nadia, de platform-team, lit l'apport de Claims API
    Then elle ne lit aucun apport

  @AC-03 @error-path
  Scenario: F17_Une ligne tronquée ne fait perdre que ce qu'elle cache
    Given une passe du catalogue
    And une ligne des dépôts SDK est tronquée
    When Nadia, de platform-team, lit l'apport de Claims API
    Then elle ne lit aucun apport
    Given le dépôt SDK claims/claims-sdk sur GitHub est donné à Claims API
    When Lina, de claims-team, lit l'apport de Claims API
    Then le besoin typed-client a 5 / 5
