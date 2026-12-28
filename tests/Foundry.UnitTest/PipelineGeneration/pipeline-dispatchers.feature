@pipeline-dispatchers
Feature: Rendre atteignable chaque exemple généré dans le mock Microcks

  Karim lance « foundry generate » dans son pipeline. En plus du fichier d'exemples, la génération écrit
  « <api>.metadata.yaml » (APIMetadata) avec le dispatcher de chaque opération dont elle a fait varier les exemples :
  une 404 pour tout identifiant inconnu, une 401 sans jeton, un exemple par valeur du corps (story #626). La règle est
  déduite de ce que la génération a fait varier, toujours vers le nom exact d'un exemple généré, et donnée en clair dans
  le rapport. Le test d'intégration MicrocksDispatchersTests importe contrat, exemples et metadata dans un vrai Microcks
  et l'appelle (AC-08). Un exemple d'erreur déclarée qu'aucune requête définie par le contrat ne distingue de la requête
  nominale n'est pas généré : il serait inatteignable dans le mock, et une requête inventée pour l'atteindre ne dirait
  rien de vrai sur l'API. Le rapport le signale, avec la raison déduite, à relire.

  Background:
    Given l'équipe de Karim a la graine 4211
    And le contrat « Contract Quotes 1.0 » de Karim
    And les techniques « nominal », « declared-error » et « boundary-values »

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim obtient le fichier APIMetadata du contrat à côté de ses exemples
    When le pipeline de Karim lance la génération
    Then le fichier « examples/contract-quotes-1.0.metadata.yaml » est produit pour l'API « Contract Quotes » en version « 1.0 »
    And il fixe le dispatcher de « GET /contracts/{contractId} », « GET /holders/{holderId} », « POST /contracts/quotes » et « GET /contracts », et d'aucune autre opération
    And aucun dispatcher n'est fixé pour « GET /ranks/{rank} », dont Microcks infère le dispatcher

  @AC-02 @happy-path
  Scenario Outline: S2_La règle déduite pour Karim suit ce que la génération a fait varier
    When le pipeline de Karim lance la génération
    Then la règle déduite pour « <opération> » a pour <rang> ligne « <ligne> »

    Examples:
      | opération                   | rang      | ligne                                                          |
      | GET /contracts/{contractId} | dernière  | otherwise → "declared-error-404"                               |
      | GET /holders/{holderId}     | première  | when header Authorization is missing → "declared-error-401"    |
      | POST /contracts/quotes      | première  | when body /amount is one of "0" → "boundary.values amount 0"   |
      | GET /contracts              | première  | when query holderId is missing → "negative-required-holderId"  |

  @AC-03 @happy-path
  Scenario Outline: S3_Karim obtient un dispatcher déclaratif pour un seul critère et un dispatcher JS pour plusieurs
    When le pipeline de Karim lance la génération
    Then le dispatcher de « <opération> » est « <dispatcher> »

    Examples:
      | opération                   | dispatcher |
      | GET /contracts/{contractId} | FALLBACK   |
      | POST /contracts/quotes      | JSON_BODY  |
      | GET /holders/{holderId}     | JS         |
      | GET /contracts              | JS         |

  @AC-04 @edge-case
  Scenario: S4_Le dispatcher JS de Karim écrit chaque valeur comme une chaîne JSON et finit par le repli
    Given le contrat donne « H"1\2 » comme exemple de l'identifiant de « GET /holders/{holderId} »
    When le pipeline de Karim lance la génération
    Then le dispatcher JS de « GET /holders/{holderId} » compare l'identifiant à « ["H\"1\\2"] »
    And il finit par « return "declared-error-404"; »

  @AC-05 @error-case
  Scenario Outline: S5_Karim n'obtient pas l'exemple d'erreur qu'aucune requête du contrat ne distingue
    When le pipeline de Karim lance la génération
    Then « <opération> » n'a aucun exemple « declared-error-<statut> »
    And le rapport signale la réponse <statut> de « <opération> » non générée, inatteignable dans un mock : <raison>

    Examples:
      | opération                   | statut | raison                     |
      | POST /contracts/renewals    | 404    | NoPathParameter            |
      | GET /holders/{holderId}     | 403    | CredentialValueUndefined   |
      | GET /contracts/{contractId} | 401    | NoCredentialRequired       |
      | GET /contracts/{contractId} | 429    | NotTiedToRequest           |

  @AC-05 @happy-path
  Scenario: S8_Chaque exemple que Karim obtient est atteint par sa propre requête
    When le pipeline de Karim lance la génération
    Then le rapport ne signale aucun exemple qu'aucune requête n'atteint
    And aucun dispatcher n'est fixé pour « POST /contracts/renewals »

  @AC-06 @happy-path
  Scenario: S6_Le rapport de Karim donne en clair la règle déduite
    When le pipeline de Karim lance la génération
    Then le rapport donne la règle déduite de « GET /holders/{holderId} », à relire :
      """
      when header Authorization is missing → "declared-error-401"
      when path holderId is one of "holderId-1" → "nominal"
      otherwise → "declared-error-404"
      """

  @AC-07 @edge-case
  Scenario: S7_Le dispatcher que Karim a déjà fixé n'est jamais remplacé
    Given le fichier « contract-quotes-overrides.metadata.yaml » du dossier de l'API fixe déjà le dispatcher de « GET /contracts/{contractId} »
    When le pipeline de Karim lance la génération
    Then aucun dispatcher n'est fixé pour « GET /contracts/{contractId} »
    And le rapport signale le dispatcher de « GET /contracts/{contractId} » déjà fixé dans « contract-quotes-overrides.metadata.yaml »

  @AC-06 @happy-path
  Scenario: S9_Le rapport pour la machine de Karim donne par opération la règle déduite et les réponses non générées, à relire
    When le pipeline de Karim lance la génération
    Then le rapport pour la machine donne pour « GET /holders/{holderId} » le dispatcher « JS » déduit, à relire, de règle :
      """
      when header Authorization is missing → "declared-error-401"
      when path holderId is one of "holderId-1" → "nominal"
      otherwise → "declared-error-404"
      """
    And le rapport pour la machine donne pour « POST /contracts/renewals » la réponse 404 non générée, inatteignable dans un mock : NoPathParameter, déduit, à relire

  @AC-07 @happy-path
  Scenario: S10_Karim ajoute les dispatchers nouveaux au fichier APIMetadata de l'API sans en changer un caractère
    Given le fichier « apis/contract-quotes/contract-quotes.metadata.yaml » de Karim fixe à la main le dispatcher de « GET /contracts/{contractId} »
    When le pipeline de Karim lance la génération et la fusionne dans « apis/contract-quotes/contract-quotes.examples.yaml »
    Then seuls les dispatchers de « GET /holders/{holderId} », « POST /contracts/quotes » et « GET /contracts » sont ajoutés à « apis/contract-quotes/contract-quotes.metadata.yaml »
    And le fichier APIMetadata fusionné garde au caractère près celui de Karim, commentaire compris
    And le rapport signale le dispatcher de « GET /contracts/{contractId} » déjà fixé dans « contract-quotes.metadata.yaml »

  @AC-07 @happy-path
  Scenario: S11_Le fichier APIMetadata absent de l'API de Karim est créé à côté de son fichier d'exemples
    Given le dossier « apis/contract-quotes » de Karim n'a pas encore de fichier APIMetadata
    When le pipeline de Karim lance la génération et la fusionne dans « apis/contract-quotes/contract-quotes.examples.yaml »
    Then le fichier « apis/contract-quotes/contract-quotes.metadata.yaml » est créé avec les dispatchers de « GET /contracts/{contractId} », « GET /holders/{holderId} », « POST /contracts/quotes » et « GET /contracts »

  @AC-07 @edge-case
  Scenario: S12_Le dispatcher qu'un autre fichier APIMetadata de l'API de Karim fixe n'est pas ajouté au sien
    Given le fichier « apis/contract-quotes/contract-quotes.metadata.yaml » de Karim fixe à la main le dispatcher de « GET /contracts/{contractId} »
    And le fichier « apis/contract-quotes/overrides.metadata.yaml » de Karim fixe à la main le dispatcher de « GET /holders/{holderId} »
    When le pipeline de Karim lance la génération et la fusionne dans « apis/contract-quotes/contract-quotes.examples.yaml »
    Then seuls les dispatchers de « POST /contracts/quotes » et « GET /contracts » sont ajoutés à « apis/contract-quotes/contract-quotes.metadata.yaml »
    And le rapport signale le dispatcher de « GET /holders/{holderId} » déjà fixé dans « overrides.metadata.yaml »

  @AC-07 @edge-case
  Scenario: S13_Rien de nouveau pour Karim, le fichier APIMetadata n'est pas réécrit
    Given le fichier « apis/contract-quotes/contract-quotes.metadata.yaml » de Karim fixe à la main le dispatcher de « GET /contracts/{contractId} », « GET /holders/{holderId} », « POST /contracts/quotes » et « GET /contracts »
    When le pipeline de Karim lance la génération et la fusionne dans « apis/contract-quotes/contract-quotes.examples.yaml »
    Then la fusion n'a aucun dispatcher nouveau à écrire dans « apis/contract-quotes/contract-quotes.metadata.yaml »

  @AC-05 @edge-case
  Scenario Outline: S14_L'exemple nominal de Karim ne prend pas une valeur limite
    Given le contrat de Karim déclare quarante listes dont le paramètre « size » va de <minimum> à <maximum>, sans exemple
    When le pipeline de Karim lance la génération
    Then le rapport ne signale aucun exemple qu'aucune requête n'atteint
    And chaque liste a les exemples « nominal », « boundary.values size <minimum> » et « boundary.values size <maximum> »

    Examples:
      | minimum | maximum |
      | 1       | 30      |
      | 1       | 3       |

  @AC-05 @edge-case
  Scenario Outline: S15_Karim n'obtient pas deux fois l'exemple d'une plage trop petite pour les distinguer
    Given le contrat de Karim déclare quarante listes dont le paramètre « size » va de <minimum> à <maximum>, sans exemple
    When le pipeline de Karim lance la génération
    Then le rapport ne signale aucun exemple qu'aucune requête n'atteint
    And chaque liste a <exemples> exemples, un par valeur de « size »

    Examples:
      | minimum | maximum | exemples |
      | 1       | 2       | 2        |
      | 1       | 1       | 1        |
