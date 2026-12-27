@contribution
Feature: Nadia lit ce que Foundry et Microcks ajoutent à une API, à côté des points de son contrat

  Les mêmes besoins pour toutes les API (docs/domain/event-model/contract-score/grid.md). Ici : un mock répond (10 points,
  à proportion des opérations), des exemples relus par une personne, livrés et importés dans Microcks (10 points, à
  proportion des opérations), une équipe propriétaire connue (5 points) ; le trafic, les changements et le SDK sont dans
  contribution-followed.feature. Ce total ne change jamais les points du contrat. Ce
  que la passe n'a pas pu lire n'est jamais compté zéro : le dernier apport connu reste, ou rien n'est montré.

  Background:
    Given Claims API 1.0, de claims-team, aux trois opérations declareClaim, getClaim et closeClaim

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Nadia lit l'apport d'une API qui a une équipe et aucun exemple
    Given une passe du catalogue
    When Nadia, de platform-team, lit l'apport de Claims API
    Then elle lit « Avec Foundry et Microcks : +5 »
    And elle ne lit les points d'aucun besoin
    And la note du contrat est « Agents : 62 / 144 » et « Humains : 58 / 127 »

  @AC-02 @happy-path
  Scenario: S2_Cinq exemples relus, livrés et importés font monter l'apport, pas la note du contrat
    Given une passe du catalogue
    And ces exemples de Claims API 1.0 :
      | exemple            | opération                    | accepté par | livré | importé |
      | declaration-auto   | POST /claims                 | Lina        | oui   | oui     |
      | declaration-maison | POST /claims                 | Lina        | oui   | oui     |
      | lecture            | GET /claims/{claimId}        | Lina        | oui   | oui     |
      | cloture-payee      | POST /claims/{claimId}/close | Lina        | oui   | oui     |
      | cloture-refusee    | POST /claims/{claimId}/close | Lina        | oui   | oui     |
    And une passe du catalogue
    When Nadia, de platform-team, lit l'apport de Claims API
    Then elle lit « Avec Foundry et Microcks : +25 »
    And la note du contrat est « Agents : 62 / 144 » et « Humains : 58 / 127 »

  @AC-03 @edge-case
  Scenario: S3_Des exemples acceptés par la règle de l'équipe ne rapportent rien au besoin « exemples relus »
    Given ces exemples de Claims API 1.0 :
      | exemple     | opération                    | accepté par        | livré | importé |
      | declaration | POST /claims                 | la règle d'équipe  | oui   | oui     |
      | lecture     | GET /claims/{claimId}        | la règle d'équipe  | oui   | oui     |
      | cloture     | POST /claims/{claimId}/close | la règle d'équipe  | oui   | oui     |
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then elle lit les points de chaque besoin :
      | besoin            | points  |
      | mock              | 10 / 10 |
      | reviewed-examples | 0 / 10  |
      | compared-traffic  | 0 / 10  |
      | owner             | 5 / 5   |
      | typed-client      | 0 / 5   |

  @AC-01 @edge-case
  Scenario: S4_Des exemples que Foundry n'a pas livrés donnent un mock, pas des exemples relus
    Given Microcks a importé un exemple de chaque opération de Claims API 1.0, que Foundry n'a pas livré
    And une passe du catalogue
    When Nadia, de platform-team, lit l'apport de Claims API
    Then elle lit « Avec Foundry et Microcks : +15 »

  @AC-02 @edge-case
  Scenario: S5_Une opération couverte sur trois rapporte le tiers des points, arrondi vers le bas
    Given ces exemples de Claims API 1.0 :
      | exemple            | opération    | accepté par | livré | importé |
      | declaration-auto   | POST /claims | Lina        | oui   | oui     |
      | declaration-maison | POST /claims | Lina        | oui   | oui     |
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then elle lit les points de chaque besoin :
      | besoin            | points |
      | mock              | 3 / 10 |
      | reviewed-examples | 3 / 10 |
      | compared-traffic  | 0 / 10 |
      | owner             | 5 / 5  |
      | typed-client      | 0 / 5  |

  @AC-02 @edge-case
  Scenario Outline: S6_Un exemple relu doit aussi être livré, puis importé dans Microcks
    Given ces exemples de Claims API 1.0 :
      | exemple     | opération                    | accepté par | livré   | importé   |
      | declaration | POST /claims                 | Lina        | <livré> | <importé> |
      | lecture     | GET /claims/{claimId}        | Lina        | <livré> | <importé> |
      | cloture     | POST /claims/{claimId}/close | Lina        | <livré> | <importé> |
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then elle lit les points de chaque besoin :
      | besoin            | points |
      | mock              | <mock> |
      | reviewed-examples | 0 / 10 |
      | compared-traffic  | 0 / 10 |
      | owner             | 5 / 5  |
      | typed-client      | 0 / 5  |

    Examples:
      | livré | importé | mock    |
      | oui   | non     | 0 / 10  |
      | non   | oui     | 10 / 10 |

  @AC-03 @edge-case
  Scenario: S7_Un exemple relu puis livré de nouveau sans relecture ne compte plus
    Given ces exemples de Claims API 1.0 :
      | exemple     | opération                    | accepté par | livré | importé |
      | declaration | POST /claims                 | Lina        | oui   | oui     |
      | lecture     | GET /claims/{claimId}        | Lina        | oui   | oui     |
      | cloture     | POST /claims/{claimId}/close | Lina        | oui   | oui     |
    And l'exemple declaration de POST /claims livré de nouveau, accepté par la règle d'équipe
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then elle lit les points de chaque besoin :
      | besoin            | points  |
      | mock              | 10 / 10 |
      | reviewed-examples | 6 / 10  |
      | compared-traffic  | 0 / 10  |
      | owner             | 5 / 5   |
      | typed-client      | 0 / 5   |

  @AC-02 @edge-case
  Scenario: S8_Une nouvelle version du contrat attend ses propres exemples
    Given ces exemples de Claims API 1.0 :
      | exemple | opération             | accepté par | livré | importé |
      | lecture | GET /claims/{claimId} | Lina        | oui   | oui     |
    And une passe du catalogue
    And Claims API passe en version 1.1
    And une passe du catalogue
    When Nadia, de platform-team, lit l'apport de Claims API
    Then elle lit « Avec Foundry et Microcks : +5 »

  @AC-01 @edge-case
  Scenario: S9_Un contrat sans opération n'a que son équipe à compter
    Given le contrat de Claims API 1.0 n'a plus aucune opération
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then elle lit les points de chaque besoin :
      | besoin           | points |
      | compared-traffic | 0 / 10 |
      | owner            | 5 / 5  |
      | typed-client     | 0 / 5  |

  @AC-02 @error-path
  Scenario Outline: S10_Ce que la première passe n'a pas pu lire n'est jamais compté zéro
    Given <panne>
    And une passe du catalogue
    When Nadia, de platform-team, lit l'apport de Claims API
    Then elle ne lit aucun apport

    Examples:
      | panne                                                      |
      | Microcks ne donne plus ses exemples                        |
      | le journal des exemples livrés est inaccessible            |
      | les lignes du journal des exemples livrés sont tronquées   |

  @AC-02 @error-path
  Scenario Outline: S11_Une panne laisse le dernier apport connu
    Given ces exemples de Claims API 1.0 :
      | exemple     | opération                    | accepté par | livré | importé |
      | declaration | POST /claims                 | Lina        | oui   | oui     |
      | lecture     | GET /claims/{claimId}        | Lina        | oui   | oui     |
      | cloture     | POST /claims/{claimId}/close | Lina        | oui   | oui     |
    And une passe du catalogue
    And <panne>
    And une passe du catalogue
    When Nadia, de platform-team, lit l'apport de Claims API
    Then elle lit « Avec Foundry et Microcks : +25 »

    Examples:
      | panne                                                      |
      | Microcks ne donne plus ses exemples                        |
      | le journal des exemples livrés est inaccessible            |
      | les lignes du journal des exemples livrés sont tronquées   |

  @AC-02 @error-path
  Scenario: S12_Une opération ajoutée pendant une panne de Microcks empêche de donner un total
    Given le contrat de Claims API 1.0 n'a plus aucune opération
    And une passe du catalogue
    And Microcks ne donne plus ses exemples
    And le contrat de Claims API 1.0 retrouve ses trois opérations
    And une passe du catalogue
    When Nadia, de platform-team, lit l'apport de Claims API
    Then elle ne lit aucun apport

  @AC-03 @error-path
  Scenario: S17_Un journal qui perd la fusion d'un exemple accepté par la règle ne le fait pas redevenir relu
    Given ces exemples de Claims API 1.0 :
      | exemple     | opération                    | accepté par | livré | importé |
      | declaration | POST /claims                 | Lina        | oui   | oui     |
      | lecture     | GET /claims/{claimId}        | Lina        | oui   | oui     |
      | cloture     | POST /claims/{claimId}/close | Lina        | oui   | oui     |
    And l'exemple declaration de POST /claims livré de nouveau, accepté par la règle d'équipe
    And une passe du catalogue
    And la dernière ligne du journal des exemples livrés est tronquée
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then elle lit les points de chaque besoin :
      | besoin            | points  |
      | mock              | 10 / 10 |
      | reviewed-examples | 6 / 10  |
      | compared-traffic  | 0 / 10  |
      | owner             | 5 / 5   |
      | typed-client      | 0 / 5   |

  @AC-02 @error-path
  Scenario Outline: S18_Une API qui revient dans la même version retrouve son dernier apport connu
    Given ces exemples de Claims API 1.0 :
      | exemple     | opération                    | accepté par | livré | importé |
      | declaration | POST /claims                 | Lina        | oui   | oui     |
      | lecture     | GET /claims/{claimId}        | Lina        | oui   | oui     |
      | cloture     | POST /claims/{claimId}/close | Lina        | oui   | oui     |
    And une passe du catalogue
    And une passe où Microcks ne sert plus Claims API
    And <panne>
    And une passe du catalogue
    When Nadia, de platform-team, lit l'apport de Claims API
    Then elle lit « Avec Foundry et Microcks : +25 »

    Examples:
      | panne                                                      |
      | Microcks ne donne plus ses exemples                        |
      | le journal des exemples livrés est inaccessible            |
      | les lignes du journal des exemples livrés sont tronquées   |

  @AC-01 @error-path
  Scenario: S19_Un propriétaire qui ne se lit plus retire le total, même après une bonne passe
    Given une passe du catalogue
    And les équipes propriétaires ne se lisent plus
    When Nadia, de platform-team, lit l'apport de Claims API
    Then elle ne lit aucun apport

  @AC-01 @error-path
  Scenario: S13_Une équipe que Foundry ne peut plus nommer n'est pas comptée absente
    Given Foundry ne sait plus à qui est Claims API
    And une passe du catalogue
    When Nadia, de platform-team, lit l'apport de Claims API
    Then elle ne lit aucun apport

  @AC-01 @edge-case
  Scenario Outline: S14_Pas d'apport pour qui ne lit pas la note, ni pour une API d'événements
    Given <situation>
    And une passe du catalogue
    When Nadia, de platform-team, lit l'apport de Claims API
    Then elle ne lit aucun apport

    Examples:
      | situation                              |
      | claims-team rend Claims API privée     |
      | Claims API n'a plus d'équipe           |
      | Claims API devient une API d'événements |
      | Claims API n'a qu'un contrat proposé   |

  @AC-01 @edge-case
  Scenario: S15_L'équipe d'une API privée lit son apport
    Given claims-team rend Claims API privée
    And une passe du catalogue
    When Lina, de claims-team, lit l'apport de Claims API
    Then elle lit « Avec Foundry et Microcks : +5 »

  @AC-01 @error-path
  Scenario: S16_Aucun apport avant la première passe, ni pour un partenaire
    When Nadia, de platform-team, lit l'apport de Claims API
    Then elle ne lit aucun apport
    When un partenaire lit l'apport de Claims API
    Then la lecture de l'apport lui est refusée
