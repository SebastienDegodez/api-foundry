@pipeline-generation @examples-merge
Feature: Fusionner la génération dans le fichier d'exemples de l'API et écrire un rapport JSON

  Karim lance foundry generate dans la CI d'un dépôt de contrats rangé apis/<api>/<api>.examples.yaml. Foundry ajoute
  ses exemples au fichier existant sans rien écraser et lui donne un rapport lisible par une machine, afin de ne plus
  maintenir de script autour de la CLI et de laisser un agent partir de ce rapport (story #624). Un exemple est identifié
  par son opération et son nom ; son contenu n'entre pas dans la comparaison.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim fusionne la génération sans écraser le nominal corrigé à la main
    Given le fichier « apis/customer-accounts/customer-accounts.examples.yaml » contient un « nominal » corrigé à la main pour « GET /customers/by-siren/{siren} »
    And Foundry propose « nominal » et « declared-error-404 » pour « GET /customers/by-siren/{siren} »
    When le pipeline de Karim fusionne la génération dans « apis/customer-accounts/customer-accounts.examples.yaml »
    Then seul « declared-error-404 » est ajouté à « GET /customers/by-siren/{siren} »
    And le fichier fusionné garde au caractère près le fichier de la personne, commentaires et première ligne compris

  @AC-02 @edge-case
  Scenario: S2_Un exemple qu'un autre fichier d'exemples de l'API nomme déjà n'est pas ajouté
    Given le fichier « apis/customer-accounts/customer-accounts.examples.yaml » contient un « nominal » corrigé à la main pour « GET /customers/by-siren/{siren} »
    And le fichier « apis/customer-accounts/examples.yaml » de la même API a déjà un exemple « declared-error-404 » pour « GET /customers/by-siren/{siren} »
    And Foundry propose « nominal » et « declared-error-404 » pour « GET /customers/by-siren/{siren} »
    When le pipeline de Karim fusionne la génération dans « apis/customer-accounts/customer-accounts.examples.yaml »
    Then aucun exemple n'est ajouté à « GET /customers/by-siren/{siren} »
    And le rapport dit que « declared-error-404 » de « GET /customers/by-siren/{siren} » est déjà nommé dans « apis/customer-accounts/examples.yaml »

  @AC-03 @edge-case
  Scenario: S3_Rien de nouveau, le fichier d'exemples n'est pas réécrit
    Given le fichier « apis/customer-accounts/customer-accounts.examples.yaml » contient déjà « nominal » et « declared-error-404 » pour « GET /customers/by-siren/{siren} »
    And Foundry propose « nominal » et « declared-error-404 » pour « GET /customers/by-siren/{siren} »
    When le pipeline de Karim fusionne la génération dans « apis/customer-accounts/customer-accounts.examples.yaml »
    Then la fusion n'a rien de nouveau à écrire

  @AC-04 @happy-path
  Scenario: S4_Le fichier d'exemples absent est créé avec la ligne d'en-tête du toolkit et les métadonnées APIExamples du contrat
    Given aucun fichier « apis/customer-accounts/customer-accounts.examples.yaml »
    And Foundry propose « nominal » et « declared-error-404 » pour « GET /customers/by-siren/{siren} »
    When le pipeline de Karim fusionne la génération dans « apis/customer-accounts/customer-accounts.examples.yaml »
    Then le fichier créé commence par la ligne « # Proposed by API Foundry (level 1), review needed. »
    And le fichier créé porte, sous cette ligne, les métadonnées APIExamples « Customer accounts » « 1.0.0 »
    And le fichier créé contient « nominal » et « declared-error-404 » pour « GET /customers/by-siren/{siren} »

  @AC-05 @happy-path
  Scenario: S5_Le rapport pour la machine donne par opération les statuts déclarés, les exemples existants et les nouveaux
    Given le fichier « apis/customer-accounts/customer-accounts.examples.yaml » contient un « nominal » corrigé à la main pour « GET /customers/by-siren/{siren} »
    And Foundry propose « nominal » et « declared-error-404 » pour « GET /customers/by-siren/{siren} »
    When le pipeline de Karim fusionne la génération dans « apis/customer-accounts/customer-accounts.examples.yaml »
    Then le rapport donne pour « GET /customers/by-siren/{siren} » les statuts déclarés « 200, 404 », les exemples existants « nominal » et les nouveaux « declared-error-404 »

  @AC-06 @happy-path
  Scenario Outline: S6_Foundry fusionne la génération des API du POC comme le toolkit
    Given le dépôt de contrats du POC dans l'état « <état> » pour l'API « <api> »
    When le pipeline de Karim fusionne la génération dans « apis/<api>/<api>.examples.yaml »
    Then le fichier d'exemples est au caractère près celui que donne merge-examples.py du toolkit, ligne d'en-tête d'un fichier neuf comprise

    Examples:
      | état                                      | api                  |
      | claims-and-contracts-new-file             | claims-and-contracts |
      | claims-and-contracts-other-file           | claims-and-contracts |
      | customer-accounts-person-file             | customer-accounts    |
      | pastry-person-file                        | pastry               |

  @AC-02 @error-path
  Scenario Outline: S7_Un fichier d'exemples qui nomme une autre API ou une autre version que le contrat est refusé, rien n'y est fusionné
    Given le fichier « apis/customer-accounts/customer-accounts.examples.yaml » contient un « nominal » pour « GET /customers/by-siren/{siren} » mais nomme l'API « <api> » « <version> »
    And Foundry propose « nominal » et « declared-error-404 » pour « GET /customers/by-siren/{siren} »
    When le pipeline de Karim fusionne la génération dans « apis/customer-accounts/customer-accounts.examples.yaml »
    Then la fusion est refusée : le fichier d'exemples n'est pas celui de l'API et de la version du contrat

    Examples:
      | api               | version |
      | Customer accounts | 2.0.0   |
      | Supplier accounts | 1.0.0   |
