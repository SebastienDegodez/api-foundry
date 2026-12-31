@imported-grpc-examples
Feature: Partir d'un service gRPC importé dans Microcks

  Inès n'a pas toujours les fichiers .proto sous la main : elle choisit « RefundService » parmi les API que Microcks a importées,
  comme une API REST, sous les mêmes règles de propriété. Microcks tient le fichier du service et ceux qu'il importe
  (PRD E1.1, E1.11).

  Background:
    Given « RefundService » v1, service gRPC de paiements dont le montant vient d'un fichier importé, et « api-paiement » 2.0.0, son API REST, importés dans Microcks

  @AC-04 @happy-path
  Scenario: S1_Inès retrouve le service gRPC parmi les API de Microcks quand elle génère des exemples
    When Inès, de paiements, cherche dans Microcks une API dont générer les exemples
    Then elle voit « RefundService » parmi elles, dit gRPC

  @AC-01 @happy-path
  Scenario: S2_Les types d'un fichier importé sont lus
    When Inès, de paiements, génère les exemples de « RefundService » v1 depuis Microcks
    Then « CreateRefund » a un exemple par devise du fichier importé, et un nominal

  @AC-02 @error-case
  Scenario: S3_Une autre équipe ne génère pas les exemples d'un service gRPC qui n'est pas le sien
    When Karim, de checkout, génère les exemples de « RefundService » v1 depuis Microcks
    Then la génération est refusée car « RefundService » appartient à paiements

  @AC-01 @edge-case
  Scenario: S4_Les autres listes d'API de Microcks restent ce qu'elles étaient
    When Inès, de paiements, liste les API REST, d'événements et GraphQL de Microcks
    Then elle n'y voit pas « RefundService »

  @AC-01 @edge-case
  Scenario: S5_Aucune IA n'est interrogée pour un service gRPC
    When Inès, de paiements, veut faire combler par l'IA les manques de « RefundService » v1
    Then l'IA n'est pas interrogée pour ce service
