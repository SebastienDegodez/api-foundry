@first-launch
Feature: Démarrer Foundry autonome par un premier lancement

  Nadia, ingénieure plateforme, met en route Foundry autonome pas à pas, même sans Microcks (E5.6). Le premier
  lancement de son espace « payments-team » lui demande ses contrats et sa livraison, obligatoires, puis Microcks, le
  trafic et l'IA, facultatifs ; Foundry enregistre ces choix dans le dossier .foundry de l'espace. Les scénarios
  entrent par les cas d'usage de Team context et de Test design, avec un dossier d'équipe et un dépôt en mémoire ; la
  connexion OIDC, l'écriture réelle du dossier et la génération sans IA sont prouvées dans le navigateur par les tests
  d'intégration de foundry-app, contre un Keycloak en conteneur et GitHub simulé par Microcks (§11 Tests). Les
  dépôts qu'un espace peut nommer sont fixés par l'administrateur de l'instance (§11 Isolation) ; les refus hors de ce
  périmètre sont prouvés par les tests unitaires et d'intégration.

  Background:
    Given l'administrateur a ouvert à l'espace « payments-team » les dépôts GitHub « payments/* »

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Nadia renseigne espace, contrats et livraison et l'espace payments-team est opérationnel
    Given l'espace « payments-team » à son premier lancement
    And la branche « main » du dépôt GitHub « payments/order-api » contient « orders/openapi.yaml », « refunds/openapi.json », « openapi.yaml » et « README.md »
    When Nadia renseigne les contrats « **/openapi.{yaml,json} » du dépôt « payments/order-api » et la livraison « pull-requests »
    Then 3 contrats sont trouvés dans « payments/order-api »
    And l'espace « payments-team » est opérationnel, sans premier lancement à refaire

  @AC-02 @happy-path
  Scenario: S2_Nadia ignore l'étape Microcks et un bandeau indique le fonctionnement sans Microcks
    Given l'espace « payments-team » à son premier lancement
    When Nadia termine le premier lancement en ignorant l'étape Microcks
    Then le bandeau « Working without Microcks » est indiqué pour l'espace « payments-team »

  @AC-03 @happy-path
  Scenario: S3_Nadia choisit ZIP seulement sans IA et aucune application GitHub n'est demandée
    Given l'espace « payments-team » à son premier lancement
    When Nadia termine le premier lancement avec la livraison « zip » et l'IA « aucune »
    Then aucune installation d'application GitHub n'est demandée pour l'espace « payments-team »
    And l'espace « payments-team » génère sans IA

  @AC-02 @edge-case
  Scenario: S4_Avant tout choix, l'accueil n'annonce ni fonctionnement sans Microcks ni application GitHub
    Given l'espace « payments-team » à son premier lancement
    Then l'accueil de l'espace « payments-team » n'annonce ni le bandeau « Working without Microcks » ni d'application GitHub à installer
    And l'espace « payments-team » génère sans IA
