@microcks-contracts
Feature: Lire les contrats déjà importés dans Microcks

  Karim, développeur de l'Order API, choisit comme contrat d'entrée une API déjà importée dans Microcks, afin de
  partir des API que Microcks connaît déjà, sans réimporter leurs contrats. Foundry ne fait que lire Microcks, avec un
  compte de service en lecture seule (E1.1). Le connecteur est prouvé contre un vrai Microcks en conteneur par les
  tests d'intégration de foundry-app (§11 Tests) : le contrat lu est celui importé et rien n'est écrit dans Microcks.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim choisit Order API 1.3 importée dans Microcks et Foundry affiche ses 6 opérations
    Given Order API 1.3 importée dans Microcks avec 6 opérations
    When Karim choisit « Order API 1.3 » parmi les API de Microcks comme contrat d'entrée
    Then Foundry affiche les 6 opérations d'Order API 1.3
    And la génération part du contrat d'Order API 1.3

  @AC-02 @error-case
  Scenario: S2_Karim apprend que Microcks est indisponible et garde ses autres contrats
    Given Microcks arrêté
    When Karim liste les contrats
    Then Foundry signale Microcks indisponible
    And le contrat d'Order API 1.3 chargé depuis un fichier reste utilisable
