@graphql-changes
Feature: Karim voit, avant la fusion, ce qu'un schéma GraphQL change et ce qui casse pour son service

  Karim, développeur du service checkout, lit ce qu'une pull request change dans le schéma de films-graph, comme pour une
  API REST et pour une API d'événements (FR-301, FR-303, FR-304, NFR-03) : même algorithme, diff.classifier v1, même page
  « Changements », mêmes guides et mêmes avis. Le sens de la donnée décide de ce qui casse : ce que le client reçoit, ce
  qu'il envoie, ou les deux. Une API GraphQL évolue souvent sans changer de version : la même version réécrite se compare
  aussi, et un schéma dont seul l'ordre change n'annonce rien. Ce que Foundry ne compare pas est nommé, jamais tu.

  Background:
    Given films-graph v1.0.0, API GraphQL de films-team, importée dans Microcks

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim voit qu'un champ qu'il lit est retiré, sans que la version change
    Given une PR qui garde films-graph v1.0.0, où Film.rating est retiré
    When Karim ouvre la page « Changements » de films-graph
    Then la page compare la version 1.0.0 à la version 1.0.0
    And la page titre cette comparaison « v1.0.0, même version »
    And la page montre ces changements :
      | élément   | utilisé par              | changement          | classement |
      | type Film | QUERY film, QUERY search | champ rating retiré | cassant    |

  @AC-01 @happy-path
  Scenario Outline: S2_Karim voit si un argument ajouté casse ses appels
    Given une PR qui garde films-graph v1.0.0, où <ajout> est ajouté à film
    When Karim ouvre la page « Changements » de films-graph
    Then la page montre ces changements :
      | élément      | utilisé par | changement   | classement   |
      | requête film |             | <changement> | <classement> |

    Examples:
      | ajout                                  | changement                          | classement |
      | locale, obligatoire et sans valeur     | argument locale ajouté, obligatoire | cassant    |
      | locale, obligatoire, « fr » par défaut | argument locale ajouté              | compatible |
      | locale, facultatif                     | argument locale ajouté              | compatible |

  @AC-01 @happy-path
  Scenario Outline: S3_Karim voit que la même règle a l'effet inverse selon qu'il reçoit ou envoie la donnée
    Given une PR qui garde films-graph v1.0.0, où <change>
    When Karim ouvre la page « Changements » de films-graph
    Then la page classe « <changement> » comme <classement>

    Examples:
      | change                                  | changement                          | classement |
      | Film.title ne peut plus être vide       | champ title ne peut plus être vide  | compatible |
      | Director.name peut désormais être vide  | champ name peut désormais être vide | cassant    |
      | ReviewInput.comment devient obligatoire | champ comment devient obligatoire   | cassant    |
      | ReviewInput.stars devient facultatif    | champ stars n'est plus obligatoire  | compatible |

  @AC-01 @happy-path
  Scenario: S4_Karim voit qu'une valeur ajoutée à une énumération lue et envoyée est risquée là où il la lit
    Given une PR qui garde films-graph v1.0.0, où HORROR est ajouté à Genre
    When Karim ouvre la page « Changements » de films-graph
    Then la page classe « valeur HORROR ajoutée à celles que le client reçoit » comme risqué
    And la page classe « valeur HORROR ajoutée à celles que le client envoie » comme compatible

  @AC-01 @edge-case
  Scenario: S5_Karim voit qu'une valeur retirée d'une énumération casse des deux côtés
    Given une PR qui garde films-graph v1.0.0, où DRAMA est retiré de Genre
    When Karim ouvre la page « Changements » de films-graph
    Then la page classe « valeur DRAMA retirée de celles que le client reçoit » comme cassant
    And la page classe « valeur DRAMA retirée de celles que le client envoie » comme cassant

  @AC-01 @happy-path
  Scenario: S6_Karim lit qu'un champ sera abandonné, sans que rien ne casse
    Given une PR qui garde films-graph v1.0.0, où Film.rating est déprécié
    When Karim ouvre la page « Changements » de films-graph
    Then la page classe « champ rating : abandon annoncé (@deprecated) » comme compatible
    And au catalogue, la carte de films-graph ne porte pas « changement cassant »

  @AC-01 @edge-case
  Scenario Outline: S7_Karim voit qu'une opération retirée ou renommée casse ses appels
    Given une PR qui garde films-graph v1.0.0, où <change>
    When Karim ouvre la page « Changements » de films-graph
    Then la page montre ces changements :
      | élément     | utilisé par | changement        | classement |
      | <opération> |             | opération retirée | cassant    |
      | <nouvelle>  |             | opération ajoutée | compatible |

    Examples:
      | change                           | opération              | nouvelle                |
      | la requête shop devient store    | requête shop           | requête store           |
      | addReview devient review         | modification addReview | modification review     |
      | reviewAdded devient reviewPosted | abonnement reviewAdded | abonnement reviewPosted |

  @AC-01 @edge-case
  Scenario: S8_Karim voit qu'un type de résultat de plus est risqué et qu'un de moins casse
    Given une PR qui garde films-graph v1.0.0, où Shop remplace Director dans SearchResult
    When Karim ouvre la page « Changements » de films-graph
    Then la page montre ces changements :
      | élément           | utilisé par  | changement                          | classement |
      | type SearchResult | QUERY search | Director retiré des types possibles | cassant    |
      | type SearchResult | QUERY search | Shop ajouté aux types possibles     | risqué     |

  @AC-02 @happy-path
  Scenario: S9_Le catalogue porte l'alerte, et l'équipe propriétaire publie un guide que Karim lit
    Given une PR qui garde films-graph v1.0.0, où Film.rating est retiré
    When films-team publie le guide « Lisez score. » pour ce changement
    And Karim ouvre la page « Changements » de films-graph
    Then au catalogue, la carte de films-graph porte « changement cassant »
    And sous « champ rating retiré », la page montre le guide « Lisez score. », relu par films-team

  @AC-02 @happy-path
  Scenario Outline: S10_Les équipes abonnées à une requête qui atteint le type changé sont prévenues
    Given checkout-team abonnée à <abonnement>
    And stock-team abonnée à QUERY shop de films-graph
    When une PR garde films-graph v1.0.0, où Film.rating est retiré
    Then l'espace de checkout-team montre l'avis de films-graph v1.0.0 → v1.0.0 sur Film
    And stock-team ne reçoit aucun avis

    Examples:
      | abonnement                  |
      | toute l'API films-graph     |
      | QUERY film de films-graph   |
      | QUERY search de films-graph |

  @AC-02 @edge-case
  Scenario: S11_Karim lit encore le changement une fois la même version fusionnée
    Given une PR qui garde films-graph v1.0.0, où Film.rating est retiré
    When la PR est fusionnée et Microcks importe le nouveau schéma
    And Karim ouvre la page « Changements » de films-graph
    Then la page montre un changement cassant, fusionné
    And depuis la version 1.0.0, Karim lit ce même changement

  @AC-03 @happy-path
  Scenario Outline: S12_Karim ne voit aucun changement quand seuls l'ordre, les extensions et les descriptions changent
    Given une PR qui propose films-graph v<version>, où le schéma est réécrit
    When Karim ouvre la page « Changements » de films-graph
    Then la page n'annonce aucun changement

    Examples:
      | version |
      | 1.0.0   |
      | 1.1.0   |

  @AC-01 @edge-case
  Scenario: S13_Karim lit ce que Foundry n'a pas comparé plutôt que « rien ne casse »
    Given une PR qui garde films-graph v1.0.0, où Shop.city devient d'un type que le schéma ne déclare pas
    When Karim ouvre la page « Changements » de films-graph
    Then la page classe « champ city n'est plus de type String » comme cassant
    And la page dit que Foundry n'a pas comparé le type Place

  @AC-01 @error-case
  Scenario: S14_Karim lit qu'un schéma trop grand n'a pas pu être comparé
    Given une PR qui garde films-graph v1.0.0, où le schéma est trop grand
    When Karim ouvre la page « Changements » de films-graph
    Then la page dit que Foundry n'a pas pu classer les changements
