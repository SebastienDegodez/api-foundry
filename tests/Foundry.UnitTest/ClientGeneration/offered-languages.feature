@offered-languages
Feature: Choisir par configuration les langages proposés pour les clients typés

  Nadia administre l'instance d'Acme. Toutes les entreprises n'acceptent pas tous les langages : la liste qu'elle donne dans la
  configuration remplace celle de Foundry, pour toute l'instance (FR-410, FR-411). L'onglet « SDK » et la commande de Karim,
  reliée à cette instance, suivent la même liste. Un client déjà généré dans un langage retiré n'est pas touché, et un dépôt SDK
  .NET déjà initialisé continue de se régénérer.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Sans réglage, tous les langages de Kiota sont proposés
    Given Nadia ne règle pas la liste des langages
    When Karim ouvre l'onglet « SDK » d'acme-payments
    Then les langages proposés sont « csharp, java, python, typescript, go, php, ruby, dart »

  @AC-02 @happy-path
  Scenario Outline: S2_La liste de l'entreprise remplace celle de Foundry, dans son ordre
    Given Nadia règle la liste des langages sur « <liste> »
    When Karim ouvre l'onglet « SDK » d'acme-payments
    Then les langages proposés sont « <proposés> »

    Examples:
      | liste                      | proposés           |
      | csharp, typescript         | csharp, typescript |
      | typescript,csharp          | typescript, csharp |
      | TypeScript, csharp, csharp | typescript, csharp |
      | go,                        | go                 |

  @AC-03 @happy-path
  Scenario: S3_La commande écrit dans un langage de la liste
    Given Nadia règle la liste des langages sur « csharp, typescript »
    When Karim demande un client d'acme-payments en « typescript »
    Then le client est préparé en « typescript »

  @AC-03 @error-path
  Scenario Outline: S4_La commande refuse un langage hors de la liste, sans rien demander du contrat
    Given Nadia règle la liste des langages sur « csharp, typescript »
    When Karim <demande> d'acme-payments en « php »
    Then il lit « php n'est pas proposé ici. Langages proposés : csharp, typescript »
    And aucun contrat n'a été lu

    Examples:
      | demande                  |
      | demande un client        |
      | met à jour son client    |

  @AC-04 @error-path
  Scenario: S5_Un langage inconnu arrête le démarrage
    Given Nadia règle la liste des langages sur « csharp, cobol »
    When Nadia démarre Foundry
    Then Foundry ne démarre pas
    And le message nomme « foundry.clients.languages », « cobol » et « csharp, java, python, typescript, go, php, ruby, dart »

  @AC-04 @Q2 @error-path
  Scenario Outline: S6_Une liste vide arrête le démarrage
    Given Nadia règle la liste des langages sur « <liste> »
    When Nadia démarre Foundry
    Then Foundry ne démarre pas
    And le message nomme « foundry.clients.languages », « names no language » et « csharp, java, python, typescript, go, php, ruby, dart »

    Examples:
      | liste |
      |       |
      | ,     |

  @Q3 @error-path
  Scenario Outline: S7_Sans son langage dans la liste, aucun nouveau dépôt SDK
    Given Nadia règle la liste des langages sur « typescript »
    When <personne> <geste> le dépôt SDK <langage> d'acme-payments
    Then Foundry refuse : « <nommé> n'est pas proposé ici. Langages proposés : typescript »

    Examples:
      | personne | geste       | langage | nommé  |
      | Nadia    | donne       | .NET    | csharp |
      | Lina     | initialise  | .NET    | csharp |
      | Nadia    | donne       | Python  | python |
      | Lina     | initialise  | Python  | python |
      | Nadia    | donne       | Java    | java   |
      | Lina     | initialise  | Java    | java   |

  @Q3 @edge-case
  Scenario Outline: S8_L'onglet ne propose d'initialiser le dépôt que si son langage est dans la liste
    Given Nadia règle la liste des langages sur « <liste> »
    And le dépôt SDK <langage> d'acme-payments est donné à Foundry
    When Lina de payments-team ouvre l'onglet « SDK » d'acme-payments
    Then l'onglet montre le dépôt, <bouton>

    Examples:
      | liste              | langage | bouton                        |
      | typescript, csharp | .NET    | avec de quoi l'initialiser    |
      | typescript         | .NET    | sans de quoi l'initialiser    |
      | csharp, python     | Python  | avec de quoi l'initialiser    |
      | csharp             | Python  | sans de quoi l'initialiser    |
      | csharp, java       | Java    | avec de quoi l'initialiser    |
      | csharp, python     | Java    | sans de quoi l'initialiser    |

  @Q3 @happy-path
  Scenario: S9_Sans csharp dans la liste, un dépôt déjà donné dont le pipeline fut retiré reprend sa confiance
    Given Nadia règle la liste des langages sur « typescript »
    And le dépôt SDK .NET d'acme-payments est donné à Foundry
    And la confiance de son pipeline a été retirée
    When Nadia donne le dépôt SDK .NET d'acme-payments
    Then le dépôt est de nouveau donné
