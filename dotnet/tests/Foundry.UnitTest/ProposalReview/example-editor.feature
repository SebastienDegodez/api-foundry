@proposal-review
Feature: Éditer un exemple avec validation du schéma en direct

  Claire, QA de l'équipe paiements, édite un exemple d'une proposition : chaque valeur qu'elle saisit est tenue contre
  le schéma du contrat à chaque frappe, par la même requête que l'éditeur de l'écran Revue, afin de corriger un exemple
  sans risquer de livrer un artefact invalide (E5.5).

  Background:
    Given l'éditeur ouvre « Price at minimum » de « API Pastry 2.0 », en attente, avec « request.body.price » à « 0.01 », « request.body.size » à « "S" » et « request.body.name » à « "Eclair" »
    And le contrat de l'éditeur exige « request.body.name » et limite « request.body.size » à « S, M, L »

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Le prix passé de 0.01 à 0.10 passe la validation et l'exemple corrigé s'accepte
    When Claire saisit « 0.10 » dans « request.body.price » de l'éditeur
    Then l'éditeur dit la saisie conforme au contrat
    And Claire accepte « Price at minimum » corrigé avec « request.body.price » à « 0.10 »

  @AC-02 @error-path
  Scenario: S2_La taille XL est refusée en direct, hors de l'enum S, M, L
    When Claire saisit « XL » dans « request.body.size » de l'éditeur
    Then l'éditeur refuse la saisie : hors de l'enum « S, M, L »
    And la correction de « request.body.size » à « XL » est refusée hors contrat : « Price at minimum » reste en attente sans décision au journal

  @AC-03 @error-path
  Scenario: S3_Le nom vidé est refusé : champ obligatoire
    When Claire vide « request.body.name » dans l'éditeur
    Then l'éditeur refuse la saisie : champ obligatoire
