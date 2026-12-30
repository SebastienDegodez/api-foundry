@graphql-examples
Feature: Générer les exemples d'une API GraphQL depuis son schéma

  Inès, QA de l'équipe paiements, obtient les exemples des requêtes et des modifications de « films-graph » : la requête, ses
  variables et une réponse complète, avec l'origine de chaque valeur, puis les relit et les livre comme ceux d'une API REST,
  pour que les applications essaient leur code sur un mock crédible (PRD E1.11, E1.2, E1.8).

  Background:
    Given le schéma « films-graph » dont la requête « film » prend « id »
    And le dictionnaire de l'équipe donne le titre de film « Le Voyage dans la Lune »

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Inès obtient l'exemple nominal d'une requête, avec sa variable et une réponse complète
    When Inès génère les exemples du schéma
    Then « QUERY film » a l'exemple « nominal », avec la variable « id »
    And sa requête demande « id title genre director { id name } similar { __typename } »
    And sa réponse donne chaque champ demandé, « similar » étant une liste vide où le film reviendrait sur lui-même
    And l'identifiant du film de la réponse est celui de la variable
    And la valeur « film.title » de la réponse vient du dictionnaire
    And chaque valeur de chaque exemple dit son origine
    And le fichier APIExamples range l'exemple sous « film », le nom que Microcks attend

  @AC-01 @happy-path
  Scenario: S2_Inès obtient un exemple par valeur d'une énumération, et sait que le mock rend toujours le premier
    When Inès génère les exemples du schéma
    Then « QUERY films » a les exemples :
      | exemple                             | technique              | genre  |
      | nominal                             | nominal                | DRAMA  |
      | equivalence.partitions genre COMEDY | equivalence-partitions | COMEDY |
      | equivalence.partitions genre SCIFI  | equivalence-partitions | SCIFI  |
    And la valeur « genre » des exemples par valeur vient de « technique equivalence.partitions v1 »
    And la valeur « first » de l'exemple nominal vient du contrat
    And la revue prévient que le mock rend toujours le premier exemple de « QUERY films »
    And la revue ne prévient de rien pour « QUERY film »

  @AC-01 @AC-04 @edge-case
  Scenario: S3_La même graine donne les mêmes fichiers
    When Inès génère les exemples du schéma
    And Inès génère à nouveau les exemples du schéma
    Then les fichiers des deux générations sont identiques

  @AC-02 @happy-path
  Scenario: S4_Inès corrige un exemple, en refuse un, accepte les autres et livre un seul fichier
    When Inès génère les exemples du schéma
    And elle corrige « response.body.data.film.title » en « Metropolis » dans « nominal » de « QUERY film »
    And elle refuse « equivalence.partitions genre SCIFI » de « QUERY films »
    And elle accepte les autres exemples
    And elle ouvre la pull request
    Then les contrôles de la livraison sont passés
    And la pull request porte un seul fichier APIExamples
    And le fichier livré donne le titre « Metropolis » à « nominal » de « film »
    And le fichier livré ne garde pas « equivalence.partitions genre SCIFI » de « films »
    And l'archive ZIP porte le même fichier

  @AC-02 @error-case
  Scenario Outline: S5_Une correction hors du schéma est signalée comme pour le REST
    When Inès génère les exemples du schéma
    And elle vérifie la valeur « <valeur> » pour « <chemin> » dans « nominal » de « <opération> »
    Then Foundry répond « <raison> », en précisant « <précision> »

    Examples:
      | opération          | chemin                           | valeur  | raison        | précision            |
      | QUERY films        | request.body.variables.genre     | WESTERN | OutOfEnum     | DRAMA, COMEDY, SCIFI |
      | QUERY films        | request.body.variables.first     | dix     | WrongType     | null, integer        |
      | QUERY film         | response.body.data.film.genre    | WESTERN | OutOfEnum     | DRAMA, COMEDY, SCIFI, null |
      | QUERY film         | response.body.data.film.title    | 12      | WrongType     | string               |
      | MUTATION addReview | request.body.variables.review.stars | 1.5  | WrongType     | integer              |

  @AC-04 @happy-path
  Scenario: S6_La ligne de commande produit les mêmes fichiers que l'écran
    When Inès génère les exemples du schéma
    And le pipeline génère les exemples du même schéma
    Then le pipeline produit les mêmes fichiers, octet pour octet

  @AC-02 @error-case
  Scenario Outline: S7_Une technique sans objet pour une API GraphQL est refusée
    When Inès demande la technique « <technique> » pour le schéma
    Then la génération est refusée car « <technique> » ne s'applique pas à une API GraphQL

    Examples:
      | technique           |
      | declared-error      |
      | constraint-negative |
      | state-transitions   |

  @AC-03 @edge-case
  Scenario Outline: S8_Une opération que le mock ne sert pas ne reçoit aucun exemple, et le rapport dit pourquoi
    Given le schéma a aussi <cas>
    When Inès génère les exemples du schéma
    Then aucun exemple n'est produit pour « <opération> »
    And le rapport donne la raison « <raison> » pour « <opération> »
    And « QUERY film » garde son exemple

    Examples:
      | cas                                             | opération                | raison                   |
      | un abonnement                                   | SUBSCRIPTION reviewAdded | subscription-not-served  |
      | un type racine d'un autre nom                   | MUTATION rename          | root-renamed             |
      | une réponse que Microcks prend pour un modèle   | QUERY motto              | answer-read-by-microcks  |

  @AC-03 @edge-case
  Scenario: S9_Deux exemples aux mêmes arguments ne sont jamais livrés, même entre une requête et une modification du même nom
    Given le schéma a aussi une modification « film » qui prend le même « id »
    When Inès génère les exemples du schéma
    Then aucun exemple n'est produit pour « MUTATION film »
    And le rapport donne la raison « same-arguments » pour « MUTATION film »

  @AC-01 @happy-path
  Scenario: S10_Foundry dit qu'un contrat est un schéma GraphQL
    When Inès charge le schéma
    Then Foundry annonce un schéma GraphQL avec l'opération « QUERY film »
    When Inès génère les exemples du schéma
    Then la revue annonce les exemples d'une API GraphQL

  @AC-02 @error-case
  Scenario Outline: S11_Une correction que Microcks ne rendrait pas bloque la livraison
    When Inès génère les exemples du schéma
    And elle corrige « <chemin> » en « <valeur> » dans « <exemple> » de « <opération> »
    And elle accepte tous les exemples
    Then la livraison est bloquée car Microcks ne rendrait pas « <lieu> » de « <exemple> » de « <opération> »

    Examples:
      | opération   | exemple                            | chemin                        | valeur      | lieu              |
      | QUERY rated | nominal                            | response.body.data.rated.name | {{ now() }} | response          |
      | QUERY films | nominal                            | request.body.variables.first  | null        | request.variables |
      | QUERY films | equivalence.partitions genre SCIFI | request.body.variables.genre  | COMEDY      | request.variables |

  @AC-01 @edge-case
  Scenario: S12_Les valeurs aux bornes ne viennent que d'une règle écrite dans le schéma
    When Inès demande la technique « boundary-values » pour le schéma
    Then « QUERY rated » a les exemples :
      | exemple                 | technique       | stars |
      | boundary.values stars 1 | boundary-values | 1     |
      | boundary.values stars 5 | boundary-values | 5     |
    And aucun exemple n'est produit pour « QUERY film »
    And le rapport donne la raison « no-constraint » pour « QUERY film »

  @AC-01 @edge-case
  Scenario Outline: S13_Une union ou une interface reçoit un objet d'un de ses types, avec son nom
    When Inès génère les exemples du schéma
    Then la réponse de « <opération> » donne « __typename » « Film », demandé par un fragment nommé

    Examples:
      | opération    |
      | QUERY search |
      | QUERY node   |

  @AC-03 @edge-case
  Scenario: S14_Une génération trop grande s'arrête à sa borne, et dit ce qu'elle laisse
    Given le schéma a aussi 60 requêtes dont l'énumération a 100 valeurs
    When Inès génère les exemples du schéma
    Then 5000 exemples par valeur sont proposés au plus
    And « QUERY film » garde son exemple
    And le rapport donne la raison « too-many-examples » pour « QUERY q60 »

  @AC-01 @error-case
  Scenario: S15_Un schéma qui ne dit ni son nom ni sa version est refusé, avec la ligne à écrire
    Given le schéma ne porte pas la ligne « microcksId »
    When Inès charge le schéma
    Then le schéma est refusé car il manque la ligne « microcksId »

  @AC-01 @AC-03 @edge-case
  Scenario: S16_Un argument obligatoire sans valeur reste à compléter, et la requête l'attend déjà
    Given le schéma a aussi une requête « named » qui exige le texte « label »
    When Inès génère les exemples du schéma
    Then la valeur « request.body.variables.label » de « QUERY named » est signalée à compléter
    And les contrôles signalent « request.variables » de « nominal » de « QUERY named », sans bloquer la livraison
    And la requête de « QUERY named » attend « label »

  @AC-02 @happy-path
  Scenario Outline: S17_Un exemple relu et livré se lit relu sur la page de l'opération, ouvert aux agents comme en REST
    Given le dictionnaire de l'équipe donne le titre de film « Metropolis »
    When Inès génère les exemples du schéma
    And elle accepte tous les exemples
    And elle ouvre la pull request
    And la pull request est fusionnée
    Then la page de « <opération> » reconnaît « nominal » comme relu par « Inès », avec le statut « 200 »
    And les valeurs de « nominal » de « <opération> » sont <accès> aux agents

    Examples:
      | opération          | accès    |
      | QUERY film         | fermées  |
      | QUERY rated        | ouvertes |
      | MUTATION addReview | ouvertes |
