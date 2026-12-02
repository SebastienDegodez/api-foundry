@azure-devops-repositories
Feature: Lire son contrat dans Azure DevOps et y ouvrir la PR

  Karim, développeur de l'Order API, lit son contrat dans un dépôt Azure DevOps et y ouvre une branche et une PR après
  validation, afin d'utiliser Foundry quand ses dépôts sont dans Azure DevOps et non dans GitHub (E1.1, E1.5). Un dépôt
  Azure DevOps se nomme « organisation/projet/dépôt » : le dépôt « order-api » du projet « Payments » de l'organisation
  « contoso » est « contoso/Payments/order-api ». Rien ne sort sans validation humaine : ouvrir la PR valide la
  proposition, et les contrôles avant livraison passent d'abord. Les scénarios entrent par les cas d'usage avec un dépôt
  et un port de livraison en mémoire ; l'adaptateur Azure DevOps est prouvé contre l'API Azure DevOps simulée par
  Microcks en conteneur par les tests d'intégration de foundry-app (§11 Tests). L'équipe de Karim, « payments-team », a
  autorisé le dépôt « contoso/Payments/order-api » dans ses réglages ; une équipe n'atteint que les dépôts que ses
  réglages autorisent (§11 Isolation).

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim déclare le contrat openapi.yaml du dépôt Azure DevOps order-api comme source et Foundry affiche ses opérations
    Given le contrat OpenAPI « openapi.yaml » d'Order API 1.3 avec 6 opérations sur la branche « main » du dépôt Azure DevOps « contoso/Payments/order-api »
    When Karim déclare comme source le fichier « openapi.yaml » de la branche « main » du dépôt Azure DevOps « contoso/Payments/order-api »
    Then Foundry affiche les 6 opérations d'Order API 1.3 lues dans le dépôt Azure DevOps
    And la génération part du contrat lu dans le dépôt Azure DevOps

  @AC-02 @happy-path
  Scenario: S2_Karim ouvre la PR Azure DevOps d'une proposition relue et une branche dédiée la porte avec le titre et la description relus
    Given une proposition relue d'« Order API 1.3 » à livrer dans Azure DevOps, dont les contrôles sont au vert
    And la description de PR relue pour Azure DevOps « foundry: examples for Order API 1.3 » avec le texte « Exemples relus par Karim. »
    When Karim ouvre la PR Azure DevOps sur la branche « main » du dépôt « contoso/Payments/order-api »
    Then la branche « foundry/order-api-1.3-7f3a9c2e », propre à la proposition, est poussée dans Azure DevOps depuis « main » avec le fichier « examples/order-api-1.3.examples.yaml »
    And la PR Azure DevOps « foundry: examples for Order API 1.3 » est ouverte avec la description « Exemples relus par Karim. »

  @AC-03 @error-case
  Scenario: S3_Karim ne peut pas ouvrir la PR Azure DevOps quand le fichier APIExamples est invalide
    Given une proposition relue d'« Order API 1.3 » à livrer dans Azure DevOps, dont le fichier APIExamples « examples/order-api-1.3.examples.yaml » contient la propriété inconnue « comment » à sa racine
    When Karim tente d'ouvrir la PR Azure DevOps sur la branche « main » du dépôt « contoso/Payments/order-api »
    Then la PR Azure DevOps n'est pas ouverte
    And Foundry nomme le contrôle en échec « APIExamples valides » et sa cause « comment »

  @AC-04 @error-case
  Scenario: S4_Karim apprend que le jeton Azure DevOps n'a pas le droit d'écrire sur le code
    Given une proposition relue d'« Order API 1.3 » à livrer dans Azure DevOps, dont les contrôles sont au vert
    And un jeton Azure DevOps sans le droit « Code (Read & Write) » sur le dépôt « contoso/Payments/order-api »
    When Karim ouvre la PR Azure DevOps sur la branche « main » du dépôt « contoso/Payments/order-api »
    Then l'erreur nomme le droit Azure DevOps manquant « Code (Read & Write) »
    And aucune branche n'est poussée dans Azure DevOps

  @isolation @error-case
  Scenario: S5_Claire, d'une autre équipe, ne lit pas le contrat du dépôt Azure DevOps de l'équipe de Karim
    Given le contrat OpenAPI « openapi.yaml » d'Order API 1.3 avec 6 opérations sur la branche « main » du dépôt Azure DevOps « contoso/Payments/order-api »
    When Claire, de l'équipe « claims-team », déclare comme source le fichier « openapi.yaml » de la branche « main » du dépôt Azure DevOps « contoso/Payments/order-api »
    Then le contrat Azure DevOps n'est pas trouvé, comme un fichier absent
    And le dépôt Azure DevOps n'est pas lu
