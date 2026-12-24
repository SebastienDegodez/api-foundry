@har-import
Feature: Importer un fichier HAR comme trafic

  Claire, QA de l'équipe paiements, dépose sur l'écran Sources un fichier HAR enregistré dans son navigateur, pour
  fournir du trafic même quand son application n'est pas instrumentée (E2.17). Les requêtes vers les hôtes où sont
  servis les contrats de son espace deviennent des échanges du même modèle que l'OTLP, gardés dans le même journal,
  si bien que les candidats et leur proposition fonctionnent sans changement ; les autres sont ignorées et comptées.
  Un en-tête d'authentification, ou une clé d'API dans l'URL, que son auteur n'a pas masqué refuse tout le fichier
  (§11 Données). La lecture du format HAR et ses bornes sont prouvées par les tests de foundry-infrastructure et de
  foundry-app, avec le HAR de référence pastry-session.har.

  Background:
    Given API Pastry 2.0, avec « GET /pastry/{name} », servie sur « http://api-pastry.preprod.local:8080/ » et importée dans Microcks
    And le HAR « pastry-session.har » de 24 requêtes : 18 « GET /pastry/Millefeuille » vers « api-pastry.preprod.local », statut 200, corps de réponse « {"name":"Millefeuille","price":4.5} », et 6 « GET /assets/app.js » vers « cdn.preprod.local »

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Les 18 requêtes vers l'hôte d'API Pastry deviennent 18 échanges de payments-team, au même modèle que l'OTLP
    When Claire importe « pastry-session.har » dans l'espace de payments-team
    Then le rapport d'import compte 18 échanges ajoutés
    And payments-team voit 18 échanges importés « GET /pastry/Millefeuille », statut 200, corps de réponse « {"name":"Millefeuille","price":4.5} »
    And claims-team ne voit aucun échange importé

  @AC-02 @edge-case
  Scenario: S2_Les 6 requêtes vers un autre hôte sont ignorées et comptées dans le rapport d'import
    When Claire importe « pastry-session.har » dans l'espace de payments-team
    Then le rapport d'import compte 18 échanges ajoutés et 6 requêtes ignorées
    And payments-team ne voit aucun échange importé « GET /assets/app.js »

  @AC-03 @error-case
  Scenario: S3_Un HAR portant 2 en-têtes Authorization non masqués est refusé et le message nomme l'en-tête à masquer
    Given 2 requêtes de « pastry-session.har » portent l'en-tête « Authorization: Bearer eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJjbGFpcmUifQ.c2VjcmV0 »
    When Claire importe « pastry-session.har » dans l'espace de payments-team
    Then l'import est refusé : l'en-tête « authorization » est à masquer
    And payments-team ne voit aucun échange importé

  @AC-03 @edge-case
  Scenario Outline: S4_Un en-tête d'authentification masqué est accepté, puis retiré de l'échange gardé
    Given 2 requêtes de « pastry-session.har » portent l'en-tête « <en-tête>: <valeur> »
    When Claire importe « pastry-session.har » dans l'espace de payments-team
    Then le rapport d'import compte 18 échanges ajoutés
    And aucun échange importé de payments-team ne porte l'en-tête « <nom> »

    Examples:
      | en-tête       | valeur          | nom           |
      | Authorization | Bearer ******** | authorization |
      | Cookie        | [REDACTED]      | cookie        |
      | X-Api-Key     |                 | x-api-key     |

  @AC-03 @error-case
  Scenario: S5_Un cookie de session non masqué dans une réponse refuse aussi l'import
    Given 1 réponse de « pastry-session.har » porte l'en-tête « Set-Cookie: SESSION=8f14e45fceea167a5a36dedd4bea2543; HttpOnly »
    When Claire importe « pastry-session.har » dans l'espace de payments-team
    Then l'import est refusé : l'en-tête « set-cookie » est à masquer

  @AC-01 @happy-path
  Scenario: S6_Les échanges importés deviennent des candidats d'API Pastry 2.0, comme ceux de l'OTLP
    When Claire importe « pastry-session.har » dans l'espace de payments-team
    Then les candidats de la technique traffic d'API Pastry 2.0 pour « GET /pastry/{name} » représentent 18 appels

  @edge-case
  Scenario: S7_Un HAR dont aucune requête ne vise un hôte des contrats n'ajoute rien
    Given API Pastry 2.0 n'est servie sur aucun hôte
    When Claire importe « pastry-session.har » dans l'espace de payments-team
    Then le rapport d'import compte 0 échanges ajoutés et 24 requêtes ignorées
    And payments-team ne voit aucun échange importé

  @AC-03 @error-case
  Scenario: S8_Une clé d'API non masquée dans l'URL refuse l'import et le message nomme le paramètre à masquer
    Given 2 requêtes de « pastry-session.har » visent « /pastry/Millefeuille?api_key=9f86d081884c7d65 »
    When Claire importe « pastry-session.har » dans l'espace de payments-team
    Then l'import est refusé : le paramètre d'URL « api_key » est à masquer
    And payments-team ne voit aucun échange importé

  @AC-03 @edge-case
  Scenario: S9_Une clé d'API masquée dans l'URL est acceptée, puis retirée de l'échange gardé
    Given 2 requêtes de « pastry-session.har » visent « /pastry/Millefeuille?lang=fr&api_key=REDACTED »
    When Claire importe « pastry-session.har » dans l'espace de payments-team
    Then le rapport d'import compte 18 échanges ajoutés
    And aucun échange importé de payments-team ne porte le paramètre d'URL « api_key », les autres paramètres restent

  @AC-03 @edge-case
  Scenario: S12_Un paramètre d'URL au nom courant, comme code ou token, n'est pas pris pour une clé et l'import passe
    Given 2 requêtes de « pastry-session.har » visent « /pastry/Millefeuille?code=FR&token=page-2&key=size »
    When Claire importe « pastry-session.har » dans l'espace de payments-team
    Then le rapport d'import compte 18 échanges ajoutés
    And les échanges importés de payments-team gardent la requête « code=FR&token=page-2&key=size »

  @AC-03 @error-case
  Scenario: S13_La clé d'API qu'un contrat déclare dans l'URL refuse l'import quand elle n'est pas masquée
    Given API Pastry 2.0 déclare la clé d'API « subscription-key » dans l'URL
    And 2 requêtes de « pastry-session.har » visent « /pastry/Millefeuille?subscription-key=9f86d081884c7d65 »
    When Claire importe « pastry-session.har » dans l'espace de payments-team
    Then l'import est refusé : le paramètre d'URL « subscription-key » est à masquer
    And payments-team ne voit aucun échange importé

  @error-case
  Scenario: S10_Quand Microcks ne répond plus, l'import est refusé plutôt que de tout ignorer, et rien n'est gardé
    Given Microcks ne répond plus à Foundry
    When Claire importe « pastry-session.har » dans l'espace de payments-team
    Then l'import est refusé : les contrats de « microcks » n'ont pas pu être lus
    And payments-team ne voit aucun échange importé

  @AC-01 @edge-case
  Scenario: S11_Le HAR d'une API d'une autre équipe donne des candidats, mais leur proposition est refusée
    Given API Pastry 2.0 est importée dans Microcks depuis le dépôt « bakery/api-pastry », que l'administrateur lie à bakery-team
    When Claire importe « pastry-session.har » dans l'espace de payments-team
    Then les candidats de la technique traffic d'API Pastry 2.0 pour « GET /pastry/{name} » représentent 18 appels
    And proposer les exemples d'API Pastry 2.0 depuis payments-team est refusé : elle appartient à bakery-team

  @A2.2 @error-case
  Scenario: Un Lecteur n'importe pas de trafic
    When Karim, Lecteur de payments-team, importe « pastry-session.har »
    Then il est refusé car il lui manque « Trafic : Modifier » dans payments-team
    And payments-team ne voit aucun échange importé
