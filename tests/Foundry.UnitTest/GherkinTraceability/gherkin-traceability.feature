@gherkin-traceability
Feature: Scénarios Gherkin reliés aux exemples qu'ils produisent

  Claire, QA de l'équipe paiements, relie ses scénarios Gherkin aux opérations du contrat sans toucher aux fichiers
  .feature : par le tag @operation du scénario, par une référence de scénario ou par un motif de pas de la section
  gherkin de .foundry/mappings.yaml. Les tableaux Examples donnent les valeurs de rang 2 (§9), et chaque exemple
  produit cite son scénario (story #18, EP-001-S07, E1.3).

  Background:
    Given l'équipe de Claire a la graine 4211
    And le contrat Pastry Orders 1.0 avec « lire une pâtisserie » et « commander une pâtisserie », dont la taille suit « ^(S|M|L)$ »

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Claire relie « Commander un millefeuille » par une référence, sans toucher au .feature
    Given le fichier « features/pastry.feature » avec le scénario « Commander un millefeuille »
    And .foundry/mappings.yaml relie la référence « features/pastry.feature#commander-un-millefeuille » à « lire une pâtisserie »
    When Claire génère depuis le Gherkin
    Then l'exemple produit pour « lire une pâtisserie » référence « features/pastry.feature#commander-un-millefeuille »
    And le fichier « features/pastry.feature » n'est pas modifié

  @AC-02 @happy-path
  Scenario: S2_Claire déclare une fois un pas que 7 scénarios emploient
    Given le fichier « features/order-flow.feature » avec 7 scénarios dont le pas est « Claire commande un <pâtisserie> taille S »
    And .foundry/mappings.yaml relie le motif « Claire commande un {name} taille {size} » à « commander une pâtisserie »
    When Claire génère depuis le Gherkin
    Then les 7 scénarios sont reliés à « commander une pâtisserie » par « pattern »
    And chaque exemple reprend « name » et « size » du pas, avec l'origine « gherkin » de son scénario

  @AC-03 @happy-path
  Scenario: S3_Le tag de Claire prime sur le motif et l'origine du lien est affichée
    Given le fichier « features/order-flow.feature » avec le scénario « Consulter un millefeuille » tagué « @operation:GET_/pastry/{name} » dont le pas est « Claire commande un Millefeuille taille L »
    And .foundry/mappings.yaml relie le motif « Claire commande un {name} taille {size} » à « commander une pâtisserie »
    When Claire génère depuis le Gherkin
    Then « features/order-flow.feature#consulter-un-millefeuille » est relié à « lire une pâtisserie » par « tag »
    And l'exemple produit pour « lire une pâtisserie » affiche le lien « tag »

  @AC-04 @happy-path @error-path
  Scenario: S4_Chaque ligne d'Examples donne un exemple, la ligne hors contrat est marquée invalide
    Given le fichier « features/pastry.feature » avec le Scenario Outline « Commander une pâtisserie » et ses lignes :
      | name         | size |
      | Millefeuille | L    |
      | Eclair       | M    |
      | Paris-Brest  | XL   |
    And .foundry/mappings.yaml relie la référence « features/pastry.feature#commander-une-patisserie » à « commander une pâtisserie »
    When Claire génère depuis ce scénario
    Then 2 exemples d'origine « gherkin » sont valides, pour « Millefeuille, L » et « Eclair, M »
    And la ligne « Paris-Brest, XL » donne un exemple marqué invalide sur « request.body.size », jamais nominal
    And seuls les exemples valides sont écrits dans le fichier

  @AC-05 @error-path
  Scenario: S5_Une référence orpheline et un scénario non couvert sont signalés, aucun exemple inventé
    Given le fichier « features/order.feature » avec les scénarios « Annuler la commande » et « Suivre une livraison »
    And .foundry/mappings.yaml relie la référence « features/order.feature#annuler-une-commande » à « commander une pâtisserie »
    When Claire génère depuis le Gherkin
    Then aucun exemple n'est produit
    And le rapport liste la référence orpheline « features/order.feature#annuler-une-commande »
    And le rapport liste les scénarios non couverts « features/order.feature#annuler-la-commande » et « features/order.feature#suivre-une-livraison »
    And la proposition signale les scénarios non couverts « features/order.feature#annuler-la-commande » et « features/order.feature#suivre-une-livraison »

  @AC-03 @edge-case
  Scenario: S6_Une référence de Claire prime sur un motif qui couvre le même scénario
    Given le fichier « features/order-flow.feature » avec le scénario « Commander un millefeuille » dont le pas est « Claire commande un Millefeuille taille L »
    And .foundry/mappings.yaml relie la référence « features/order-flow.feature#commander-un-millefeuille » à « lire une pâtisserie »
    And .foundry/mappings.yaml relie le motif « Claire commande un {name} taille {size} » à « commander une pâtisserie »
    When Claire génère depuis le Gherkin
    Then « features/order-flow.feature#commander-un-millefeuille » est relié à « lire une pâtisserie » par « reference »
    And l'exemple produit pour « lire une pâtisserie » affiche le lien « reference »

  @edge-case
  Scenario: S7_Une taille dont le motif commence par « { » n'est jamais tirée de ce motif
    Given le contrat Pastry Orders 1.0 avec « lire une pâtisserie » et « commander une pâtisserie », dont la taille suit « {M} »
    And le fichier « features/order-flow.feature » avec le scénario « Commander un millefeuille » dont le pas est « Claire commande un Millefeuille »
    And .foundry/mappings.yaml relie le motif « Claire commande un {name} » à « commander une pâtisserie »
    When Claire génère depuis le Gherkin
    Then l'exemple « commander-un-millefeuille » n'écrit aucune taille : le motif « {M} » n'est pas lu

  @AC-05 @error-path
  Scenario: S8_La proposition signale à la fois un scénario non couvert et un scénario relié qui ne donne aucun exemple
    Given Pastry Orders 1.0 déclare aussi « retirer une pâtisserie », qui ne répond qu'une erreur 404
    And le fichier « features/order.feature » avec les scénarios « Retirer un millefeuille » et « Suivre une livraison »
    And .foundry/mappings.yaml relie la référence « features/order.feature#retirer-un-millefeuille » à « retirer une pâtisserie »
    When Claire génère depuis le Gherkin
    Then la proposition signale le scénario non couvert « features/order.feature#suivre-une-livraison » puis le scénario sans exemple « features/order.feature#retirer-un-millefeuille »

  @error-path
  Scenario: S9_Claire ne génère pas depuis plus de 20 fichiers .feature
    Given 21 fichiers .feature d'un scénario chacun
    When Claire tente de générer depuis le Gherkin
    Then la génération est refusée : au plus 20 fichiers .feature
    And aucune proposition n'est faite pour Claire

  @error-path
  Scenario: S10_Claire ne génère pas depuis un fichier .feature de plus de 262144 caractères
    Given le fichier « features/long.feature » avec le scénario « Commander un millefeuille », long de 262145 caractères
    When Claire tente de générer depuis le Gherkin
    Then la génération est refusée : « features/long.feature » dépasse 262144 caractères
    And aucune proposition n'est faite pour Claire
