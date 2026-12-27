@resource-identifiers
Feature: Servir chaque état d'une ressource sur un identifiant à lui

  Microcks choisit l'exemple d'une ressource à l'identifiant que le chemin demande : deux exemples du même identifiant, et
  le mock ne sert que le premier. Karim obtient donc un identifiant par état, même quand le contrat en impose la forme et
  donne un exemple de réponse, tant que cette forme admet une autre valeur que Foundry sait écrire. Quand la génération
  est fusionnée dans un fichier d'exemples déjà livré, ce fichier n'est jamais corrigé : le rapport et les dispatchers
  disent ce que le mock contiendra. Le vrai Microcks est appelé par MicrocksDispatchersTests.

  @AC-01 @edge-case
  Scenario Outline: S1_Chaque état garde un identifiant à lui tant que la forme imposée en admet un autre
    Given un contrat dont l'identifiant de commande est déclaré « <déclaration> » et dont la réponse a un exemple « {"id":"ORD-104233","status":"PENDING","label":"Deux éclairs"} »
    When Karim génère un exemple par état de la commande
    Then les 3 états sont servis sur <commandes> identifiant(s) de la forme « <forme> »
    And chaque état répond la commande qu'il demande et garde « "label":"Deux éclairs" » de l'exemple du contrat

    Examples:
      | déclaration                                        | commandes | forme                                       |
      | pattern: '^ORD-[0-9]{6}$'                          | 3         | ORD-[0-9]{6}                                |
      | format: uuid                                       | 3         | [0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}   |
      | pattern: '^ORD-104233$'                            | 1         | ORD-104233                                  |
      | pattern: '^ORD-104233(?=$)$', example: ORD-104233  | 1         | ORD-104233                                  |

  @AC-01 @error-case
  Scenario: S2_Les états déjà livrés sur un seul identifiant restent signalés, sans règle qui les cite
    Given le fichier d'exemples de Claims API déjà livré, où chaque exemple de « GET /claims/{claimId} » demande « CL-40365 »
    When Karim fusionne une nouvelle génération dans ce fichier
    Then le rapport signale que « nominal » est servi à la place de ces exemples de « GET /claims/{claimId} » :
      | exemple                           |
      | state.transitions status declared |
      | state.transitions status paid     |
      | state.transitions status refused  |
    And aucune règle n'est écrite pour « GET /claims/{claimId} »

  @AC-01 @edge-case
  Scenario: S3_La règle cite l'identifiant qu'une personne a corrigé dans le fichier livré
    Given le fichier d'exemples de Claims API déjà livré, où l'exemple nominal de « GET /claims/{claimId} » demande « CL-555 »
    When Karim fusionne une nouvelle génération dans ce fichier
    Then chaque exemple est servi à sa propre requête
    And la règle de « GET /claims/{claimId} » contient « when path claimId is one of "CL-555" → "nominal" »
