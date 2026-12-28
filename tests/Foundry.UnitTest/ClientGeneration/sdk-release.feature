@sdk-release
Feature: Dire dans la PR de régénération ce que le contrat change et la nouvelle version du SDK

  Le SDK a sa propre version, à partir de 1.0.0. La régénération la déduit des changements entre le contrat de la branche
  principale du dépôt SDK et celui en vigueur, classés comme le portail les classe : cassant monte la majeure, compatible ou
  risqué la mineure, rien de classé la corrective. Elle écrit cette version dans le projet et, en tête de CHANGELOG.md, l'entrée
  qui la raconte, avec le lien du guide de migration publié. Une PR encore ouverte est recalculée depuis la branche principale,
  jamais montée deux fois, et garde ce que l'équipe y a écrit.

  Background:
    Given le SDK d'acme-payments en version 1.3.0, généré depuis le contrat 2.3.0

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Une opération ajoutée monte la version mineure
    Given le contrat 2.4.0 en vigueur, qui ajoute refunds.list
    When la CI du dépôt SDK régénère le SDK
    Then le projet est en version 1.4.0
    And le CHANGELOG commence par :
      """
      ## 1.4.0

      Contrat `acme-payments` `2.4.0`.

      ### Compatible

      - Ajouté : `refunds.list`

      ## 1.3.0
      """

  @AC-02 @happy-path
  Scenario: S2_Un renommage cassant monte la version majeure et lie son guide publié
    Given le contrat 3.0.0 en vigueur, qui renomme refundId en id dans la réponse de refunds.create
    And le guide de migration de ce renommage publié
    When la CI du dépôt SDK régénère le SDK
    Then le projet est en version 2.0.0
    And le CHANGELOG commence par :
      """
      ## 2.0.0

      Contrat `acme-payments` `3.0.0`.

      ### Cassant

      - `refunds.create`, réponse `201` : `body.refundId` retiré — [guide de migration](https://foundry.acme.internal/#changes/acme-payments)

      ### Compatible

      - `refunds.create`, réponse `201` : `body.id` ajouté

      ## 1.3.0
      """

  @AC-03 @happy-path
  Scenario: S3_Des descriptions modifiées montent la version corrective
    Given le contrat 2.4.1 en vigueur, qui ne change que des descriptions
    When la CI du dépôt SDK régénère le SDK
    Then le projet est en version 1.3.1
    And l'entrée 1.3.1 du CHANGELOG dit « Documentation du contrat mise à jour »

  @AC-04 @edge-case
  Scenario: S4_Un renommage cassant sans guide publié annonce le guide à venir
    Given le contrat 3.0.0 en vigueur, qui renomme refundId en id dans la réponse de refunds.create
    When la CI du dépôt SDK régénère le SDK
    Then le projet est en version 2.0.0
    And l'entrée 2.0.0 du CHANGELOG dit « `refunds.create`, réponse `201` : `body.refundId` retiré — guide de migration à venir »

  @AC-01 @AC-04 @edge-case
  Scenario: S5_Plusieurs versions de contrat sautées ne font qu'une version du SDK
    Given le contrat 2.4.0 en vigueur, qui ajoute refunds.list
    And le contrat 3.0.0 en vigueur, qui renomme refundId en id dans la réponse de refunds.create
    When la CI du dépôt SDK régénère le SDK
    Then le projet est en version 2.0.0
    And l'entrée 2.0.0 du CHANGELOG dit « Ajouté : `refunds.list` »
    And l'entrée 2.0.0 du CHANGELOG dit « `refunds.create`, réponse `201` : `body.refundId` retiré — guide de migration à venir »

  @AC-01 @AC-04 @edge-case
  Scenario: S6_Une PR encore ouverte est recalculée, jamais montée deux fois
    Given le contrat 2.4.0 en vigueur, qui ajoute refunds.list
    And la PR de régénération ouverte pour ce contrat
    And le contrat 2.5.0 en vigueur, qui ajoute payments.cancel
    When la CI du dépôt SDK régénère le SDK
    Then le projet est en version 1.4.0
    And le CHANGELOG n'a qu'une entrée 1.4.0, qui dit « Ajouté : `refunds.list` » et « Ajouté : `payments.cancel` »

  @AC-01 @edge-case
  Scenario: S7_La vérification de la nuit ne touche pas à ce que l'équipe a réécrit sur la PR
    Given le contrat 2.4.0 en vigueur, qui ajoute refunds.list
    And la PR de régénération ouverte pour ce contrat
    And l'équipe a remplacé sur la PR « Ajouté : `refunds.list` » par « Lister les remboursements »
    And l'équipe a mis sur la PR la version 2.0.0
    When la CI du dépôt SDK régénère le SDK
    Then la PR garde le projet et le CHANGELOG de l'équipe

  @AC-01 @AC-02 @edge-case
  Scenario: S8_Un contrat plus récent garde les lignes et la version de l'équipe sur la PR
    Given le contrat 2.4.0 en vigueur, qui ajoute refunds.list
    And la PR de régénération ouverte pour ce contrat
    And l'équipe a ajouté sur la PR, sous l'entrée 1.4.0, « - Client prêt pour l'injection de dépendances »
    And l'équipe a mis sur la PR la version 1.9.0
    And le contrat 2.5.0 en vigueur, qui ajoute payments.cancel
    When la CI du dépôt SDK régénère le SDK
    Then le projet est en version 1.9.0
    And l'entrée 1.9.0 du CHANGELOG dit « Ajouté : `payments.cancel` »
    And l'entrée 1.9.0 du CHANGELOG dit « Client prêt pour l'injection de dépendances »
    Given le contrat 3.0.0 en vigueur, qui renomme refundId en id dans la réponse de refunds.create
    When la CI du dépôt SDK régénère le SDK
    Then le projet est en version 2.0.0

  @AC-02 @edge-case
  Scenario: S9_Un guide déjà lié sur la PR reste lié quand le portail passe à la version suivante
    Given le contrat 3.0.0 en vigueur, qui renomme refundId en id dans la réponse de refunds.create
    And le guide de migration de ce renommage publié
    And la PR de régénération ouverte pour ce contrat
    And le portail ne montre plus ce guide
    When la CI du dépôt SDK régénère le SDK
    Then la PR garde le projet et le CHANGELOG de l'équipe

  @AC-01 @edge-case
  Scenario: S10_Le contrat de la branche principale de nouveau en vigueur retire la version et l'entrée de la PR
    Given le contrat 2.4.0 en vigueur, qui ajoute refunds.list
    And la PR de régénération ouverte pour ce contrat
    And l'équipe a ajouté sur la PR, sous l'entrée 1.4.0, « - Client prêt pour l'injection de dépendances »
    And le contrat 2.3.0 de nouveau en vigueur
    When la CI du dépôt SDK régénère le SDK
    Then le projet est en version 1.3.0
    And le CHANGELOG garde « Client prêt pour l'injection de dépendances » et ne dit plus « refunds.list »

  @AC-01 @edge-case
  Scenario Outline: S11_Un CHANGELOG ou une version que l'équipe a changés ne bloquent pas la régénération
    Given <état du dépôt>
    And le contrat 2.4.0 en vigueur, qui ajoute refunds.list
    When la CI du dépôt SDK régénère le SDK
    Then le projet est en version <version>
    And l'entrée <version> du CHANGELOG dit « Ajouté : `refunds.list` »

    Examples:
      | état du dépôt                                | version      |
      | le projet sans version                       | 1.1.0        |
      | le CHANGELOG supprimé                        | 1.4.0        |
      | le CHANGELOG et le projet aux fins de ligne CRLF | 1.4.0    |
      | le projet en version 2.0.0-beta.1            | 2.0.0        |
      | le projet en version 1.4.0-rc.2              | 1.4.0        |

  @AC-01 @edge-case
  Scenario Outline: S12_Une version que l'équipe gère ailleurs n'est pas touchée, le CHANGELOG dit laquelle monter
    Given le projet dont la version vient de <origine>
    And le contrat 2.4.0 en vigueur, qui ajoute refunds.list
    When la CI du dépôt SDK régénère le SDK
    Then le projet n'a pas changé
    And l'entrée Prochaine version mineure du CHANGELOG dit « Ajouté : `refunds.list` »

    Examples:
      | origine           |
      | $(ReleaseVersion) |
      | MinVer            |

  @AC-04 @error-case
  Scenario: S13_Un contrat qui n'a pas pu être comparé monte la version majeure et le dit
    Given le contrat du dépôt SDK illisible
    And le contrat 2.4.0 en vigueur, qui ajoute refunds.list
    When la CI du dépôt SDK régénère le SDK
    Then le projet est en version 2.0.0
    And l'entrée 2.0.0 du CHANGELOG dit « Changements non classés »

  @AC-03 @edge-case
  Scenario: S14_Un code qui change sans changement classé n'est pas annoncé comme de la documentation
    Given le contrat 2.4.1 en vigueur, qui renomme un schéma
    When la CI du dépôt SDK régénère le SDK
    Then le projet est en version 1.3.1
    And l'entrée 1.3.1 du CHANGELOG dit « Code généré modifié sans changement classé du contrat : à relire »

  @AC-01 @error-case
  Scenario: S15_Un nom d'opération hostile reste un texte dans le CHANGELOG
    Given le contrat 2.4.0 en vigueur, qui ajoute une opération nommée « x`](https://evil.example)\n## 9.9.9\n<script>@acme/admins »
    When la CI du dépôt SDK régénère le SDK
    Then le CHANGELOG n'a que les entrées 1.4.0 et 1.3.0
    And l'entrée 1.4.0 du CHANGELOG dit « Ajouté : ``x`](https://evil.example) ## 9.9.9 <script>@acme/admins`` »

  @AC-01 @edge-case
  Scenario: S16_Le manifeste déclare les deux seules exceptions à « créé une fois »
    Given le contrat 2.4.0 en vigueur, qui ajoute refunds.list
    When la CI du dépôt SDK régénère le SDK
    Then le manifeste déclare la version du projet et l'entrée du CHANGELOG, et rien d'autre, comme écrites par une régénération

  @AC-01 @edge-case
  Scenario: S17_La PR annonce la version que l'équipe y a mise, même plus basse que celle déduite
    Given le contrat 2.4.0 en vigueur, qui ajoute refunds.list
    And la PR de régénération ouverte pour ce contrat
    And l'équipe a mis sur la PR la version 1.3.1
    When la CI du dépôt SDK régénère le SDK
    Then la PR garde le projet et le CHANGELOG de l'équipe
    And la PR annonce la version 1.3.1
    Given le contrat 2.5.0 en vigueur, qui ajoute payments.cancel
    When la CI du dépôt SDK régénère le SDK
    Then la PR annonce la version 1.4.0

  @AC-02 @edge-case
  Scenario: S18_Un guide publié après l'ouverture de la PR y est lié, la version de l'équipe gardée
    Given le contrat 3.0.0 en vigueur, qui renomme refundId en id dans la réponse de refunds.create
    And la PR de régénération ouverte pour ce contrat
    And l'équipe a remplacé la version 2.0.0 de la PR par 1.4.0
    And le guide de migration de ce renommage publié
    When la CI du dépôt SDK régénère le SDK
    Then la PR annonce la version 1.4.0
    And l'entrée 1.4.0 du CHANGELOG dit « [guide de migration](https://foundry.acme.internal/#changes/acme-payments) »

  @AC-02 @edge-case
  Scenario: S19_Ce que l'équipe explique sous un changement cassant reste dans « Cassant »
    Given le contrat 3.0.0 en vigueur, qui renomme refundId en id dans la réponse de refunds.create
    And la PR de régénération ouverte pour ce contrat
    And l'équipe a remplacé sur la PR « guide de migration à venir » par « guide de migration à venir\n- Remplacez refundId par id\n\n  puis relancez les tests »
    And le guide de migration de ce renommage publié
    When la CI du dépôt SDK régénère le SDK
    Then le CHANGELOG commence par :
      """
      ## 2.0.0

      Contrat `acme-payments` `3.0.0`.

      ### Cassant

      - `refunds.create`, réponse `201` : `body.refundId` retiré — [guide de migration](https://foundry.acme.internal/#changes/acme-payments)

      - Remplacez refundId par id

        puis relancez les tests

      ### Compatible

      - `refunds.create`, réponse `201` : `body.id` ajouté

      ## 1.3.0
      """

  @AC-04 @python @happy-path
  Scenario Outline: En Python, la version de pyproject.toml suit les mêmes règles
    Given ce SDK est en Python
    And le contrat <contrat> en vigueur, qui <changement>
    When la CI du dépôt SDK régénère le SDK
    Then le projet est en version <version>
    And l'entrée <version> du CHANGELOG dit « <entrée> »
    And le manifeste déclare la version du projet et l'entrée du CHANGELOG, et rien d'autre, comme écrites par une régénération

    Examples:
      | contrat | changement                                               | version | entrée                                                                 |
      | 2.4.0   | ajoute refunds.list                                      | 1.4.0   | Ajouté : `refunds.list`                                                |
      | 3.0.0   | renomme refundId en id dans la réponse de refunds.create | 2.0.0   | `body.refundId` retiré                                                 |
      | 2.4.1   | ne change que des descriptions                           | 1.3.1   | Documentation du contrat mise à jour                                   |
      | 2.4.1   | renomme un schéma                                        | 1.3.1   | Code généré modifié sans changement classé du contrat : à relire       |

  @AC-04 @python @edge-case
  Scenario: En Python, une version dynamique reste à l'équipe
    Given ce SDK est en Python
    And le projet Python dont la version est dynamique
    And le contrat 2.4.0 en vigueur, qui ajoute refunds.list
    When la CI du dépôt SDK régénère le SDK
    Then le projet n'a pas changé

  @AC-04 @python @edge-case
  Scenario: En Python, la version que l'équipe a mise sur la PR est gardée
    Given ce SDK est en Python
    And le contrat 2.4.0 en vigueur, qui ajoute refunds.list
    And la PR de régénération ouverte pour ce contrat
    And l'équipe a mis sur la PR la version 1.5.0
    When la CI du dépôt SDK régénère le SDK
    Then la PR garde le projet et le CHANGELOG de l'équipe
    And la PR annonce la version 1.5.0

  @AC-06 @java @happy-path
  Scenario Outline: En Java, la version de pom.xml suit les mêmes règles
    Given ce SDK est en Java
    And le contrat <contrat> en vigueur, qui <changement>
    When la CI du dépôt SDK régénère le SDK
    Then le projet est en version <version>
    And l'entrée <version> du CHANGELOG dit « <entrée> »
    And le manifeste déclare la version du projet et l'entrée du CHANGELOG, et rien d'autre, comme écrites par une régénération

    Examples:
      | contrat | changement                                               | version | entrée                                                                 |
      | 2.4.0   | ajoute refunds.list                                      | 1.4.0   | Ajouté : `refunds.list`                                                |
      | 3.0.0   | renomme refundId en id dans la réponse de refunds.create | 2.0.0   | `body.refundId` retiré                                                 |
      | 2.4.1   | ne change que des descriptions                           | 1.3.1   | Documentation du contrat mise à jour                                   |
      | 2.4.1   | renomme un schéma                                        | 1.3.1   | Code généré modifié sans changement classé du contrat : à relire       |

  @AC-06 @java @edge-case
  Scenario: En Java, une version tenue par une propriété reste à l'équipe
    Given ce SDK est en Java
    And le projet Java dont la version est une propriété
    And le contrat 2.4.0 en vigueur, qui ajoute refunds.list
    When la CI du dépôt SDK régénère le SDK
    Then le projet n'a pas changé

  @AC-06 @java @edge-case
  Scenario: En Java, la version que l'équipe a mise sur la PR est gardée
    Given ce SDK est en Java
    And le contrat 2.4.0 en vigueur, qui ajoute refunds.list
    And la PR de régénération ouverte pour ce contrat
    And l'équipe a mis sur la PR la version 1.5.0
    When la CI du dépôt SDK régénère le SDK
    Then la PR garde le projet et le CHANGELOG de l'équipe
    And la PR annonce la version 1.5.0
