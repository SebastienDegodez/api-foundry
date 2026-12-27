@request-headers
Feature: Envoyer les en-têtes que le contrat demande

  Nadia lance « foundry generate » sur le contrat « Payments 1.0 », dont les paiements exigent un en-tête
  « Idempotency-Key ». Une implémentation qui l'exige refuserait un exemple nominal qui ne l'envoie pas. Chaque en-tête
  obligatoire est donc envoyé sous « request.headers », avec une valeur résolue comme celle d'un paramètre de requête et
  son origine ; quand l'opération déclare une erreur de validation, un exemple l'omet, et la règle du
  mock y mène quand l'en-tête manque. Microcks refuse pourtant lui-même, en 400, l'appel sans un en-tête que l'opération
  déclare ; il ne sert l'exemple que pour un en-tête déclaré sur le chemin. Rien n'est inventé : sans valeur l'en-tête est signalé à compléter, sans erreur déclarée il n'y a pas
  de négatif. Le test d'intégration MicrocksRequiredHeadersTests appelle un vrai Microcks (story #965).

  Background:
    Given l'équipe de Nadia a la graine 4211
    And le contrat « Payments 1.0 » de Nadia

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_L'exemple nominal de Nadia envoie chaque en-tête obligatoire, son origine tracée
    When Nadia génère les exemples
    Then « nominal » de « POST /payments » envoie l'en-tête « Idempotency-Key » avec un UUID d'origine « generators.format v1 »
    And « nominal » de « GET /payments/{paymentId} » envoie l'en-tête « X-Tenant » avec « acme-bank » d'origine « contract »

  @AC-01 @happy-path
  Scenario: S2_Un dictionnaire de l'équipe de Nadia donne la valeur de l'en-tête
    Given le dictionnaire « correlations.yaml » de Nadia donne « corr-7 » au champ « X-Correlation »
    When Nadia génère les exemples
    Then « nominal » de « GET /refunds » envoie l'en-tête « X-Correlation » avec « corr-7 » d'origine « dictionary correlations.yaml »
    And aucun dictionnaire n'est signalé inutilisé

  @AC-01 @happy-path
  Scenario Outline: S3_L'en-tête facultatif n'est envoyé que par l'exemple complet
    Given l'équipe de Nadia génère des exemples « <mode> »
    When Nadia génère les exemples
    Then « nominal » de « POST /payments » <envoi> l'en-tête « X-Channel »
    And « nominal » de « POST /payments » envoie l'en-tête « Idempotency-Key »

    Examples:
      | mode          | envoi          |
      | complete      | envoie         |
      | required-only | n'envoie pas   |

  @AC-02 @happy-path
  Scenario Outline: S4_Un exemple négatif omet chaque en-tête obligatoire quand l'opération déclare une erreur de validation
    When Nadia génère les exemples
    Then « <négatif> » de « <opération> » répond <statut> sans l'en-tête « <en-tête> »
    And « <négatif> » de « <opération> » ne trace aucune valeur pour l'en-tête « <en-tête> »

    Examples:
      | opération                 | négatif                           | statut | en-tête         |
      | POST /payments            | negative-required-Idempotency-Key | 400    | Idempotency-Key |
      | GET /payments/{paymentId} | negative-required-X-Tenant        | 422    | X-Tenant        |

  @AC-02 @edge-case
  Scenario: S5_Sans erreur de validation déclarée, rien n'est inventé pour Nadia
    When Nadia génère les exemples
    Then « GET /balances » a pour seul exemple « nominal »
    And « nominal » de « GET /balances » envoie l'en-tête « X-Tenant »

  @AC-02 @edge-case
  Scenario: S6_L'en-tête facultatif n'a pas d'exemple négatif
    When Nadia génère les exemples
    Then « POST /payments » n'a aucun exemple « negative-required-X-Channel »

  @AC-03 @error-case
  Scenario: S7_L'en-tête sans valeur est signalé à Nadia, jamais inventé
    When Nadia génère les exemples
    Then « nominal » de « GET /refunds » n'envoie pas l'en-tête « X-Correlation »
    And « nominal » de « GET /refunds » signale l'en-tête « X-Correlation » « RequiredValueToComplete »
    And « GET /refunds » n'a aucun exemple « negative-required-X-Correlation »

  @AC-04 @edge-case
  Scenario Outline: S8_L'en-tête que OpenAPI ou la sécurité du contrat gouverne n'est pas un paramètre
    When Nadia génère les exemples
    Then aucun exemple de « GET /accounts » n'envoie l'en-tête « <en-tête> »
    And « GET /accounts » n'a aucun exemple « negative-required-<en-tête> »

    Examples:
      | en-tête       |
      | accept        |
      | Content-Type  |
      | AUTHORIZATION |
      | x-api-key     |

  @AC-05 @edge-case
  Scenario: S9_Un en-tête et un paramètre de requête du même nom restent distincts
    When Nadia génère les exemples
    Then « nominal » de « GET /transfers » envoie l'en-tête « region » avec « eu-header » d'origine « contract »
    And « nominal » de « GET /transfers » envoie le paramètre « region » avec « eu-query »
    And « negative-required-region » de « GET /transfers » omet le paramètre « region » et envoie l'en-tête « region »
    And « negative-required-header-region » de « GET /transfers » omet l'en-tête « region » et envoie le paramètre « region »

  @AC-05 @edge-case
  Scenario: S10_L'en-tête de l'opération remplace celui du chemin, quelle que soit la casse
    When Nadia génère les exemples
    Then « nominal » de « GET /transfers » envoie le seul en-tête « Region-Code », en plus de « region », avec « FR »

  @AC-06 @happy-path
  Scenario: S11_La règle du mock de Nadia mène au négatif quand l'en-tête manque, avant toute autre règle
    When Nadia génère les exemples
    Then le dispatcher « JS » de « GET /payments/{paymentId} » suit la règle :
      """
      when header X-Tenant is missing → "negative-required-X-Tenant"
      when path paymentId is one of "paymentId-1" → "nominal"
      otherwise → "declared-error-404"
      """
    And aucun exemple n'est signalé hors d'atteinte de sa propre requête

  @AC-06 @edge-case
  Scenario: S12_La règle de l'en-tête se combine avec celles du jeton, de la requête et du corps
    When Nadia génère les exemples
    Then le dispatcher « JS » de « PUT /mandates » suit la règle :
      """
      when header Authorization is missing → "declared-error-401"
      when header Idempotency-Key is missing → "negative-required-Idempotency-Key"
      when query dryRun is missing → "negative-required-dryRun"
      when body is one of "not-an-object" → "negative-type"
      when body /reference is one of "12345" → "negative-type-reference"
      when body /reference is missing → "negative-required-reference"
      otherwise → "nominal"
      """
    And aucun exemple n'est signalé hors d'atteinte de sa propre requête

  @AC-06 @edge-case
  Scenario: S13_L'exemple livré avant les en-têtes reste tel quel, et le négatif qu'il cache est signalé, pas livré
    Given le fichier d'exemples livré de Nadia tient déjà des exemples « nominal » sans en-tête
    When Nadia génère les exemples et les fusionne dans ce fichier
    Then « negative-required-Idempotency-Key » de « POST /transfers » est signalé hors d'atteinte, « nominal » répond à sa place
    And « POST /transfers » n'a aucun exemple « negative-required-Idempotency-Key »
    And aucun dispatcher n'est écrit pour « POST /transfers »

  @AC-06 @edge-case
  Scenario: S14_Avec un paramètre de chemin, le négatif n'est servi sur aucun identifiant
    Given le fichier d'exemples livré de Nadia tient déjà des exemples « nominal » sans en-tête
    When Nadia génère les exemples et les fusionne dans ce fichier
    Then « negative-required-X-Tenant » de « GET /payments/{paymentId} » est signalé hors d'atteinte, « declared-error-404 » répond à sa place
    And « GET /payments/{paymentId} » n'a aucun exemple « negative-required-X-Tenant »
    And le dispatcher « FALLBACK » de « GET /payments/{paymentId} » suit la règle :
      """
      when path paymentId is one of "paymentId-1" → "nominal"
      otherwise → "declared-error-404"
      """

  @AC-06 @edge-case
  Scenario: S15_L'opération livrée sans en-tête garde le dispatcher de son corps
    Given le fichier d'exemples livré de Nadia tient déjà des exemples « nominal » sans en-tête
    When Nadia génère les exemples et les fusionne dans ce fichier
    Then « negative-required-Idempotency-Key » de « PUT /mandates » est signalé hors d'atteinte, « nominal » répond à sa place
    And le dispatcher « JS » de « PUT /mandates » suit la règle :
      """
      when header Authorization is missing → "declared-error-401"
      when query dryRun is missing → "negative-required-dryRun"
      when body is one of "not-an-object" → "negative-type"
      when body /reference is one of "12345" → "negative-type-reference"
      when body /reference is missing → "negative-required-reference"
      otherwise → "nominal"
      """
