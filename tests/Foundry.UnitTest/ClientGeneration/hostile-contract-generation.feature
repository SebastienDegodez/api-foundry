@hostile-contract-generation
Feature: Un contrat ne choisit ni les noms ni l'emplacement du code généré

  Karim, développeur du service checkout, génère dans son dépôt le client d'une API qu'il n'a pas écrite (FR-408, FR-401).
  Le contrat hostile impose par son extension x-ms-kiota-info un nom de classe et un espace de noms : Foundry passe
  toujours à Kiota les siens, tirés du nom de l'API, et le dossier src/Generated/<Api>/. Foundry relève l'empreinte de
  chaque fichier du dépôt avant que Kiota ne s'exécute et après : un fichier créé, modifié ou supprimé hors du dossier
  du client refuse la génération en le nommant. De .git/, Foundry ne surveille que ce que git exécute ou suit : un éditeur
  réécrit son index à tout moment. Un lien parmi les dossiers qui mènent au client est refusé avant Kiota. Kiota échappe les textes du contrat ; Foundry ne retouche jamais le code.

  Background:
    Given le catalogue tient hostile-api en version 1.0.0, dont x-ms-kiota-info impose la classe « ../../evil » et un espace de noms qui contient du code
    And Kiota est installé à la version épinglée par Foundry
    And le dépôt checkout tient « README.md », « src/Checkout/appsettings.json » et « .git/hooks/pre-commit »

  @AC-03 @walking-skeleton @happy-path
  Scenario: S1_Le client est écrit sous src/Generated/HostileApi/ avec les noms passés par Foundry
    When Karim génère le client « hostile-api » en « csharp »
    Then Kiota reçoit la classe « HostileApiClient », l'espace de noms « HostileApi » et le dossier « src/Generated/HostileApi »
    And le client est écrit dans « src/Generated/HostileApi/HostileApiClient.cs »
    And aucun fichier du dépôt n'est créé, modifié ni supprimé hors de « src/Generated/HostileApi/ »

  @AC-03 @error-path
  Scenario Outline: S2_Un fichier touché hors du dossier du client refuse la génération en le nommant
    Given Kiota <touche> « <fichier> » en écrivant le client
    When Karim génère le client « hostile-api » en « csharp »
    Then la génération est refusée en nommant « <fichier> », hors de « src/Generated/HostileApi/ »

    Examples:
      | touche   | fichier               |
      | crée     | src/evil.cs           |
      | modifie  | .git/hooks/pre-commit |
      | crée     | .git/config           |
      | crée     | .git/info/attributes  |
      | supprime | README.md             |

  @AC-03 @happy-path
  Scenario: S3_L'index de git réécrit pendant la génération ne la refuse pas
    Given Kiota crée « .git/index » en écrivant le client
    When Karim génère le client « hostile-api » en « csharp »
    Then le client est écrit dans « src/Generated/HostileApi/HostileApiClient.cs »

  @AC-03 @error-path
  Scenario Outline: S4_Un lien parmi les dossiers du client refuse la génération avant Kiota
    Given « <dossier> » est un lien vers un dossier hors du dépôt
    When Karim génère le client « hostile-api » en « csharp »
    Then la génération est refusée car « <dossier> » est un lien
    And Kiota ne s'exécute pas et rien n'est écrit hors du dépôt

    Examples:
      | dossier                  |
      | src                      |
      | src/Generated            |
      | src/Generated/HostileApi |
