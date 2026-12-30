@imported-event-examples
Feature: Partir d'une API d'événements importée dans Microcks

  Inès n'a pas toujours le fichier du contrat sous la main : elle choisit « orders-events » parmi les API que Microcks a
  importées, comme une API REST, sous les mêmes règles de propriété (EP-001-S24, E1.1, E1.11).

  Background:
    Given « orders-events » 1.0.0, API d'événements de paiements, et « api-paiement » 2.0.0, son API REST, importées dans Microcks

  @AC-01 @happy-path
  Scenario: S1_Inès retrouve l'API d'événements parmi celles de Microcks quand elle génère des exemples
    When Inès, de paiements, cherche dans Microcks une API dont générer les exemples
    Then elle voit « api-paiement », décrite par des appels, et « orders-events », décrite par des messages

  @AC-01 @edge-case
  Scenario: S2_Les autres listes d'API de Microcks restent celles des API REST
    When Inès, de paiements, liste les API REST de Microcks
    Then elle voit « api-paiement » seule

  @AC-01 @AC-04 @happy-path
  Scenario: S3_Les exemples sont ceux du même contrat chargé depuis un fichier
    When Inès, de paiements, génère les exemples de « orders-events » 1.0.0 depuis Microcks
    Then ils sont ceux du même contrat chargé depuis un fichier

  @AC-02 @error-case
  Scenario: S4_Une autre équipe ne génère pas les exemples d'une API d'événements qui n'est pas la sienne
    When Karim, de checkout, génère les exemples de « orders-events » 1.0.0 depuis Microcks
    Then la génération est refusée car « orders-events » appartient à paiements

  @AC-05 @error-case
  Scenario: S5_Aucun manque des messages n'est demandé à l'IA
    When Inès, de paiements, veut faire combler par l'IA les manques de « orders-events » 1.0.0
    Then l'IA n'est pas interrogée
