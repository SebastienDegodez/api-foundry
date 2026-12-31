@sdk-repository
Feature: Donner à Foundry le dépôt SDK d'une API, créé par l'administrateur

  Thomas, administrateur d'API Foundry, crée lui-même sur sa forge le dépôt qui accueillera le SDK d'une API, y installe
  l'application GitHub de Foundry, puis le donne à Foundry pour cette API et ce langage. Foundry ne crée jamais de dépôt :
  il vérifie que son application y est installée avec contents, pull_requests et workflows en écriture, et que le dépôt ne
  contient rien d'autre qu'un README, une LICENSE et un .gitignore, et le refuse sinon en nommant ce qui manque ou ce qui
  est en trop. Un dépôt ne sert qu'à une API et un langage. Sur Azure DevOps, Foundry ne tient que des dépôts SDK .NET.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Thomas donne un dépôt vide qu'il a créé, Foundry l'enregistre pour acme-payments et .NET
    Given le dépôt vide payments-team/acme-payments-sdk-dotnet, où l'application de Foundry est installée avec contents, pull_requests et workflows en écriture
    And l'API acme-payments sans dépôt SDK
    When Thomas donne payments-team/acme-payments-sdk-dotnet comme dépôt SDK .NET d'acme-payments
    Then le dépôt payments-team/acme-payments-sdk-dotnet est enregistré pour acme-payments et .NET
    And l'onglet « SDK » d'acme-payments montre .NET à initialiser dans payments-team/acme-payments-sdk-dotnet
    And les pipelines de confiance montrent payments-team/acme-payments-sdk-dotnet pour acme-payments, ajouté par Thomas à l'instant
    And aucun dépôt n'a été créé par Foundry

  @AC-02 @error-case
  Scenario: S2_Un dépôt où l'application n'a pas workflows en écriture est refusé en nommant le droit manquant
    Given le dépôt payments-team/acme-payments-sdk-java, où l'application de Foundry est installée avec contents et pull_requests en écriture
    When Thomas donne payments-team/acme-payments-sdk-java comme dépôt SDK .NET d'acme-payments
    Then Foundry refuse avec le message « Droit manquant pour l'application Foundry : workflows: write »
    And rien n'est enregistré

  @AC-03 @error-case
  Scenario: S3_Un dépôt déjà donné pour une API ne sert pas une autre API
    Given le dépôt vide payments-team/acme-payments-sdk-dotnet, où l'application de Foundry est installée avec contents, pull_requests et workflows en écriture
    And payments-team/acme-payments-sdk-dotnet enregistré comme dépôt SDK .NET d'acme-payments
    When Thomas donne payments-team/acme-payments-sdk-dotnet comme dépôt SDK .NET d'acme-orders
    Then Foundry refuse en indiquant que ce dépôt est déjà le dépôt SDK .NET d'acme-payments
    And rien n'est enregistré pour acme-orders

  @AC-04 @error-case
  Scenario: S4_Inès, qui n'est pas administratrice, ne donne pas de dépôt SDK
    Given le dépôt vide payments-team/acme-payments-sdk-dotnet, où l'application de Foundry est installée avec contents, pull_requests et workflows en écriture
    When Inès, membre de payments-team sans rôle d'administrateur, donne payments-team/acme-payments-sdk-dotnet comme dépôt SDK .NET d'acme-payments
    Then Foundry la refuse : seul un administrateur de l'instance peut le faire
    And rien n'est enregistré
    And elle ne lit pas les dépôts SDK de l'administration

  @Q1 @edge-case
  Scenario Outline: S5_Un dépôt est accepté s'il ne contient qu'un README, une LICENSE et un .gitignore
    Given le dépôt payments-team/acme-payments-sdk-dotnet contenant <contenu>, où l'application de Foundry est installée avec contents, pull_requests et workflows en écriture
    When Thomas donne payments-team/acme-payments-sdk-dotnet comme dépôt SDK .NET d'acme-payments
    Then <verdict>

    Examples:
      | contenu                                        | verdict                                                                                                              |
      | README.md, LICENSE, .gitignore                 | le dépôt payments-team/acme-payments-sdk-dotnet est enregistré pour acme-payments et .NET                              |
      | README.md, LICENSE, .gitignore, Program.cs, src/ | Foundry refuse avec le message « le dépôt contient plus que README, LICENSE et .gitignore : Program.cs, src »         |

  @edge-case
  Scenario: S6_Un dépôt où l'application n'est pas installée est refusé, Foundry ne le crée pas
    Given le dépôt payments-team/acme-payments-sdk-absent, où l'application de Foundry n'est pas installée
    When Thomas donne payments-team/acme-payments-sdk-absent comme dépôt SDK .NET d'acme-payments
    Then Foundry refuse avec le message « l'application Foundry n'est pas installée sur payments-team/acme-payments-sdk-absent, ou ce dépôt n'existe pas : créez-le, puis installez-y l'application »
    And aucun dépôt n'a été créé par Foundry

  @edge-case
  Scenario: S7_Le même dépôt donné deux fois pour la même API et le même langage n'est enregistré qu'une fois
    Given le dépôt vide payments-team/acme-payments-sdk-dotnet, où l'application de Foundry est installée avec contents, pull_requests et workflows en écriture
    And payments-team/acme-payments-sdk-dotnet enregistré comme dépôt SDK .NET d'acme-payments
    When Thomas donne payments-team/acme-payments-sdk-dotnet comme dépôt SDK .NET d'acme-payments
    Then le dépôt payments-team/acme-payments-sdk-dotnet est enregistré pour acme-payments et .NET, une seule fois

  @AC-01 @azure-devops @happy-path
  Scenario: S8_Thomas donne un dépôt Azure Repos qu'il a créé, Foundry l'enregistre pour acme-payments et .NET
    Given le dépôt Azure Repos vide contoso/payments/acme-payments-sdk-dotnet, où l'identité de Foundry a tous les droits
    And l'API acme-payments sans dépôt SDK
    When Thomas donne le dépôt Azure Repos contoso/payments/acme-payments-sdk-dotnet comme dépôt SDK .NET d'acme-payments
    Then le dépôt Azure Repos contoso/payments/acme-payments-sdk-dotnet est enregistré pour acme-payments et .NET, à initialiser
    And les pipelines de confiance montrent le dépôt Azure Repos contoso/payments/acme-payments-sdk-dotnet pour acme-payments, ajouté par Thomas à l'instant
    And aucun dépôt n'a été créé par Foundry

  @AC-03 @azure-devops @error-case
  Scenario Outline: S9_Chaque droit qui manque à l'identité Azure DevOps de Foundry est nommé et rien n'est enregistré
    Given le dépôt Azure Repos vide contoso/payments/acme-payments-sdk-dotnet, où il manque à l'identité de Foundry <manque>
    When Thomas donne le dépôt Azure Repos contoso/payments/acme-payments-sdk-dotnet comme dépôt SDK .NET d'acme-payments
    Then Foundry refuse avec le message « Droit manquant pour l'application Foundry : <nommé> »
    And rien n'est enregistré

    Examples:
      | manque                       | nommé                                                                                       |
      | code.write                   | écrire le code (Contribute et Create branch)                                                 |
      | code.read                    | lire le code (Read)                                                                         |
      | pullRequests.contribute      | contribuer aux PR (Contribute to pull requests)                                             |
      | pipelines.create, builds.run | créer un pipeline (Create build pipeline), lancer un build (Queue builds)                   |

  @azure-devops @error-case
  Scenario: S10_Un dépôt Azure Repos que l'identité de Foundry ne voit pas est refusé sans parler d'application à installer
    Given aucun dépôt Azure Repos visible de l'identité de Foundry
    When Thomas donne le dépôt Azure Repos contoso/payments/acme-payments-sdk-absent comme dépôt SDK .NET d'acme-payments
    Then Foundry refuse avec le message « le dépôt contoso/payments/acme-payments-sdk-absent n'existe pas sur Azure DevOps, ou l'identité de Foundry ne peut pas y lire le code (Read) : créez-le, puis donnez-lui ce droit »
    And rien n'est enregistré

  @azure-devops @error-case
  Scenario Outline: S11_Le même dépôt Azure Repos, écrit dans une autre casse ou par son identifiant, ne sert pas une seconde API
    Given le dépôt Azure Repos vide contoso/Payments/acme-sdk, où l'identité de Foundry a tous les droits
    And Azure DevOps répond aussi à <écrit> pour contoso/Payments/acme-sdk
    And le dépôt Azure Repos contoso/Payments/acme-sdk enregistré comme dépôt SDK .NET d'acme-payments
    When Thomas donne le dépôt Azure Repos <écrit> comme dépôt SDK .NET d'acme-orders
    Then Foundry refuse en indiquant que ce dépôt est déjà le dépôt SDK .NET d'acme-payments
    And rien n'est enregistré pour acme-orders

    Examples:
      | écrit                                                   |
      | Contoso/payments/ACME-sdk                               |
      | contoso/Payments/79500000-0000-4000-8000-000000000001   |

  @azure-devops @edge-case
  Scenario: S12_Un dépôt Azure Repos est enregistré sous le nom qu'Azure DevOps lui donne
    Given le dépôt Azure Repos vide contoso/Payments/acme-sdk, où l'identité de Foundry a tous les droits
    And Azure DevOps répond aussi à contoso/payments/ACME-sdk pour contoso/Payments/acme-sdk
    When Thomas donne le dépôt Azure Repos contoso/payments/ACME-sdk comme dépôt SDK .NET d'acme-payments
    Then le dépôt Azure Repos contoso/Payments/acme-sdk est enregistré pour acme-payments et .NET, à initialiser

  @Q3 @edge-case
  Scenario: S13_Un dépôt SDK révoqué, que l'équipe a rempli depuis, est de confiance dès que Thomas le donne de nouveau
    Given le dépôt vide payments-team/acme-payments-sdk-dotnet, où l'application de Foundry est installée avec contents, pull_requests et workflows en écriture
    And payments-team/acme-payments-sdk-dotnet enregistré comme dépôt SDK .NET d'acme-payments
    And payments-team/acme-payments-sdk-dotnet a reçu depuis le code du SDK
    When Inès révoque le pipeline de payments-team/acme-payments-sdk-dotnet pour acme-payments une heure plus tard
    Then la CI de payments-team/acme-payments-sdk-dotnet n'est pas de confiance
    When Thomas donne payments-team/acme-payments-sdk-dotnet comme dépôt SDK .NET d'acme-payments une heure plus tard
    Then le dépôt payments-team/acme-payments-sdk-dotnet est enregistré pour acme-payments et .NET, une seule fois
    And les pipelines de confiance montrent payments-team/acme-payments-sdk-dotnet pour acme-payments, ajouté par Thomas à l'instant
    And la CI de payments-team/acme-payments-sdk-dotnet est de confiance

  @Q3 @edge-case
  Scenario: S14_Un dépôt SDK de confiance donné de nouveau garde qui l'a donné, et quand
    Given le dépôt vide payments-team/acme-payments-sdk-dotnet, où l'application de Foundry est installée avec contents, pull_requests et workflows en écriture
    And payments-team/acme-payments-sdk-dotnet enregistré comme dépôt SDK .NET d'acme-payments
    When Thomas donne payments-team/acme-payments-sdk-dotnet comme dépôt SDK .NET d'acme-payments une heure plus tard
    Then les pipelines de confiance montrent payments-team/acme-payments-sdk-dotnet pour acme-payments, ajouté par Thomas une heure plus tôt

  @AC-01 @python @java @happy-path
  Scenario Outline: Thomas donne un second dépôt, pour <langage>, à côté de celui de .NET
    Given le dépôt vide payments-team/acme-payments-sdk-dotnet, où l'application de Foundry est installée avec contents, pull_requests et workflows en écriture
    And payments-team/acme-payments-sdk-dotnet enregistré comme dépôt SDK .NET d'acme-payments
    And le dépôt vide payments-team/acme-payments-sdk-<suffixe>, où l'application de Foundry est installée avec contents, pull_requests et workflows en écriture
    When Thomas donne payments-team/acme-payments-sdk-<suffixe> comme dépôt SDK <langage> d'acme-payments
    Then l'onglet « SDK » d'acme-payments montre aussi <langage> à initialiser dans payments-team/acme-payments-sdk-<suffixe>

    Examples:
      | langage | suffixe |
      | Python  | python  |
      | Java    | java    |

  @AC-01 @python @java @azure-devops @error-case
  Scenario Outline: Un dépôt Azure Repos est refusé pour <langage>, avant toute question à Azure DevOps
    When Thomas donne le dépôt Azure Repos contoso/payments/acme-payments-sdk-<suffixe> comme dépôt SDK <langage> d'acme-payments
    Then Foundry refuse : pas encore de dépôt SDK <langage> sur Azure DevOps
    And rien n'est enregistré

    Examples:
      | langage | suffixe |
      | Python  | python  |
      | Java    | java    |

  @error-case
  Scenario: Un dépôt donné pour une API que le catalogue ne connaît pas est refusé, sans rien demander à la forge
    Given le dépôt vide payments-team/acme-payments-sdk-dotnet, où l'application de Foundry est installée avec contents, pull_requests et workflows en écriture
    When Thomas donne payments-team/acme-payments-sdk-dotnet comme dépôt SDK .NET d'acme-inexistante
    Then Foundry refuse avec le message « aucune API de ce nom dans le catalogue »
    And rien n'est enregistré
    And la forge n'a pas été interrogée

  @AC-04 @error-case
  Scenario: Inès, qui n'est pas administratrice, n'apprend pas si une API existe
    When Inès, membre de payments-team sans rôle d'administrateur, donne payments-team/acme-payments-sdk-dotnet comme dépôt SDK .NET d'acme-inexistante
    Then Foundry la refuse : seul un administrateur de l'instance peut le faire
