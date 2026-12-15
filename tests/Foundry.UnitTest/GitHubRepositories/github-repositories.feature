@github-repositories
Feature: Lire son contrat dans GitHub et y ouvrir la PR

  Karim, développeur de l'Order API, lit son contrat dans un dépôt GitHub et y ouvre une branche et une PR après
  validation, afin de faire entrer les exemples dans le dépôt de son API par le circuit de revue habituel (E1.1,
  E1.5). Rien ne sort sans validation humaine : ouvrir la PR valide la proposition, et les contrôles avant livraison
  passent d'abord. Les scénarios entrent par les cas d'usage avec un dépôt et un port de livraison en mémoire ;
  l'adaptateur GitHub est prouvé contre l'API GitHub simulée par Microcks en conteneur par les tests d'intégration
  de foundry-app (§11 Tests). L'équipe de Karim, « payments-team », a autorisé le dépôt « payments/order-api » dans ses
  réglages ; une équipe n'atteint que les dépôts que ses réglages autorisent (§11 Isolation).

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim déclare le contrat openapi.yaml de payments/order-api comme source et Foundry affiche ses opérations
    Given le contrat OpenAPI « openapi.yaml » d'Order API 1.3 avec 6 opérations sur la branche « main » du dépôt GitHub « payments/order-api »
    When Karim déclare le fichier « openapi.yaml » de la branche « main » du dépôt « payments/order-api » comme source
    Then Foundry affiche les 6 opérations d'Order API 1.3 lues dans le dépôt
    And la génération part du contrat lu dans le dépôt

  @AC-02 @happy-path
  Scenario: S2_Karim ouvre la PR d'une proposition relue et une branche dédiée la porte avec le titre et la description relus
    Given une proposition relue d'« Order API 1.3 » dont les contrôles sont au vert
    And la description de PR relue « foundry: examples for Order API 1.3 » avec le texte « Exemples relus par Karim. »
    When Karim ouvre la PR sur la branche « main » du dépôt « payments/order-api »
    Then la branche « foundry/order-api-1.3-7f3a9c2e », propre à la proposition, est créée depuis « main » avec le fichier « examples/order-api-1.3.examples.yaml »
    And la PR « foundry: examples for Order API 1.3 » est ouverte avec la description « Exemples relus par Karim. »

  @AC-03 @error-case
  Scenario: S3_Karim ne peut pas ouvrir la PR quand le fichier APIExamples est invalide
    Given une proposition relue d'« Order API 1.3 » dont le fichier APIExamples « examples/order-api-1.3.examples.yaml » contient la propriété inconnue « comment » à sa racine
    When Karim tente d'ouvrir la PR sur la branche « main » du dépôt « payments/order-api »
    Then la PR n'est pas ouverte
    And le contrôle en échec « APIExamples valides contre v1alpha1 » est nommé avec sa cause « comment »

  @AC-04 @error-case
  Scenario: S4_Karim apprend que la GitHub App n'a pas le droit d'écrire sur le dépôt
    Given une proposition relue d'« Order API 1.3 » dont les contrôles sont au vert
    And une GitHub App sans la permission « contents:write » sur le dépôt « payments/order-api »
    When Karim ouvre la PR sur la branche « main » du dépôt « payments/order-api »
    Then l'erreur nomme la permission manquante « contents:write »
    And aucune branche n'est créée

  @isolation @error-case
  Scenario: S5_Claire, d'une autre équipe, ne lit pas le contrat du dépôt de l'équipe de Karim
    Given le contrat OpenAPI « openapi.yaml » d'Order API 1.3 avec 6 opérations sur la branche « main » du dépôt GitHub « payments/order-api »
    When Claire, de l'équipe « claims-team », déclare le fichier « openapi.yaml » de la branche « main » du dépôt « payments/order-api » comme source
    Then le contrat n'est pas trouvé, comme un fichier absent
    And le dépôt n'est pas lu

  @isolation @error-case
  Scenario: S6_Karim n'ouvre pas de PR dans un dépôt que son équipe n'a pas autorisé
    Given une proposition relue d'« Order API 1.3 » dont les contrôles sont au vert
    When Karim ouvre la PR sur la branche « main » du dépôt « claims/claims-api »
    Then le dépôt n'est pas atteint, comme un dépôt où la GitHub App n'est pas installée
    And aucune branche n'est créée
    And la proposition n'est pas validée

  @api-ownership @error-case
  Scenario: S7_Karim n'ouvre pas de PR dans un dépôt que l'administrateur a lié à une autre équipe
    Given une proposition relue d'« Order API 1.3 » dont les contrôles sont au vert
    And l'administrateur lie le dépôt « payments/order-api » à « orders-team »
    When Karim ouvre la PR sur la branche « main » du dépôt « payments/order-api »
    Then la demande est refusée : le dépôt « payments/order-api » appartient à « orders-team »
    And aucune branche n'est créée
    And la proposition n'est pas validée

  @api-ownership @error-case
  Scenario: S8_Karim ne propose pas les exemples du contrat d'un dépôt que l'administrateur a lié à une autre équipe
    Given le contrat OpenAPI « openapi.yaml » d'Order API 1.3 avec 6 opérations sur la branche « main » du dépôt GitHub « payments/order-api »
    And l'administrateur lie le dépôt « Payments/Order-API » à « orders-team »
    When Karim propose les exemples du fichier « openapi.yaml » de la branche « main » du dépôt « payments/order-api »
    Then la demande est refusée : le dépôt « payments/order-api » appartient à « orders-team »
    And aucune proposition n'est créée pour Karim

  @api-ownership @happy-path
  Scenario: S9_Karim propose les exemples du contrat d'un dépôt que l'administrateur a lié à son équipe
    Given le contrat OpenAPI « openapi.yaml » d'Order API 1.3 avec 6 opérations sur la branche « main » du dépôt GitHub « payments/order-api »
    And l'administrateur lie le dépôt « payments/* » à « payments-team »
    When Karim propose les exemples du fichier « openapi.yaml » de la branche « main » du dépôt « payments/order-api »
    Then Karim a une proposition d'Order API 1.3

  @api-ownership @error-case
  Scenario: S10_Karim ne propose pas les exemples d'un contrat dont l'API importée dans Microcks appartient à une autre équipe
    Given le contrat OpenAPI « openapi.yaml » d'Order API 1.3 avec 6 opérations sur la branche « main » du dépôt GitHub « payments/order-api »
    And l'administrateur lie le dépôt « payments/* » à « payments-team »
    And l'administrateur lie le dépôt « orders/* » à « orders-team »
    And Microcks importe Order API 1.3 depuis le dépôt « orders/order-api »
    When Karim propose les exemples du fichier « openapi.yaml » de la branche « main » du dépôt « payments/order-api »
    Then la demande est refusée : l'API « Order API 1.3 » appartient à « orders-team »
    And aucune proposition n'est créée pour Karim

  @isolation @error-case
  Scenario: S11_Claire, d'une autre équipe, ne propose pas les exemples du contrat du dépôt de l'équipe de Karim
    Given le contrat OpenAPI « openapi.yaml » d'Order API 1.3 avec 6 opérations sur la branche « main » du dépôt GitHub « payments/order-api »
    When Claire, de l'équipe « claims-team », propose les exemples du fichier « openapi.yaml » de la branche « main » du dépôt « payments/order-api »
    Then le contrat n'est pas trouvé, comme un fichier absent
    And le dépôt n'est pas lu
    And aucune proposition n'est créée pour « claims-team »
