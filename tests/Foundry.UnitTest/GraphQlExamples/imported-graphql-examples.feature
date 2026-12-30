@imported-graphql-examples
Feature: Partir d'une API GraphQL importée dans Microcks

  Inès n'a pas toujours le schéma sous la main : elle choisit « films-graph » parmi les API que Microcks a importées, comme une
  API REST, sous les mêmes règles de propriété (PRD E1.1, E1.11).

  Background:
    Given « films-graph » 1.0.0, API GraphQL de paiements, et « api-paiement » 2.0.0, son API REST, importées dans Microcks

  @AC-01 @happy-path
  Scenario: S1_Inès retrouve l'API GraphQL parmi celles de Microcks quand elle génère des exemples
    When Inès, de paiements, cherche dans Microcks une API dont générer les exemples
    Then elle voit « films-graph » parmi elles, dite GraphQL

  @AC-01 @edge-case
  Scenario: S2_Les autres listes d'API de Microcks restent ce qu'elles étaient
    When Inès, de paiements, liste les API REST et d'événements de Microcks
    Then elle n'y voit pas « films-graph »

  @AC-01 @AC-04 @happy-path
  Scenario: S3_Les exemples sont ceux du même schéma chargé depuis un fichier
    When Inès, de paiements, génère les exemples de « films-graph » 1.0.0 depuis Microcks
    Then ils sont ceux du même schéma chargé depuis un fichier

  @AC-02 @error-case
  Scenario: S4_Une autre équipe ne génère pas les exemples d'une API GraphQL qui n'est pas la sienne
    When Karim, de checkout, génère les exemples de « films-graph » 1.0.0 depuis Microcks
    Then la génération est refusée car « films-graph » appartient à paiements

  @AC-01 @error-case
  Scenario: S5_Aucun manque d'un schéma GraphQL n'est demandé à l'IA
    When Inès, de paiements, veut faire combler par l'IA les manques de « films-graph » 1.0.0
    Then l'IA n'est pas interrogée pour ce schéma
