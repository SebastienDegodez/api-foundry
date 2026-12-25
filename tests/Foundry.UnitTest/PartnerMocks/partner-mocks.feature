@partner-mocks
Feature: Chaque entreprise partenaire a un mock qui ne montre que ce qui lui est ouvert, tenu à jour

  Foundry écrit la partie ouverte d'une API sous le nom <api>--<entreprise>, la propose par une PR au dépôt bac à sable que
  l'administrateur a déclaré, et la fusionne dès que son contrôle est vert ; la CI de ce dépôt l'importe dans Microcks, ou l'y
  supprime (FR-604, FR-602). Foundry n'écrit jamais dans Microcks. L'onglet « Partenaires » dit où en est chaque mock (Q2), au
  plus tard 15 minutes après chaque ouverture, masque, nouvelle version ou fermeture (Q4).

  Background:
    Given Lumen Bank et Norda Bank sont des entreprises partenaires de la plateforme
    And acme-payments v2.3.0 de payments-team a 14 opérations en 3 groupes et 12 exemples vérifiés
    And Inès, de payments-team, masque le champ « internalRiskScore » de la réponse 200 de « GET /payments/{id} » le 2026-12-08 à 09:00

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Ouvrir l'API donne au partenaire un mock tiré de la seule partie ouverte, sans autre geste d'Inès
    Given le dépôt bac à sable est déclaré et Thomas y a fusionné le workflow
    When Inès, de payments-team, ouvre acme-payments à Lumen Bank le 2026-12-09 à 14:00
    Then l'onglet montre « mock Lumen Bank en préparation · demandé le 2026-12-09 14:00 » jusqu'à l'import
    And au plus tard 15 minutes après, l'onglet montre « mock Lumen Bank importé · v2.3.0 · 2026-12-09 · 14 opérations · 12 exemples vérifiés »
    And le dépôt bac à sable ne contient que le mock « acme-payments--lumen-bank »
    And le mock « acme-payments--lumen-bank » ne cite ni « internalRiskScore » ni « payments-team » ni « acme.example »

  @AC-03 @happy-path
  Scenario: S3_Une opération masquée après l'ouverture quitte le mock avec ses exemples
    Given le mock de Lumen Bank est importé
    When Inès, de payments-team, masque l'opération « DELETE /methods/{id} » le 2026-12-11 à 09:00
    Then l'onglet montre « mock Lumen Bank en préparation · demandé le 2026-12-11 09:00 » jusqu'à l'import
    And au plus tard 15 minutes après, l'onglet montre « mock Lumen Bank importé · v2.3.0 · 2026-12-11 · 13 opérations · 11 exemples vérifiés »
    And le mock « acme-payments--lumen-bank » ne cite ni « methods.delete » ni « "delete" » ni « internalRiskScore »

  @AC-04 @happy-path
  Scenario: S4_Une nouvelle version met à jour le mock, masques gardés, et retire l'ancienne
    Given le mock de Lumen Bank est importé
    And Inès, de payments-team, masque l'opération « DELETE /methods/{id} » le 2026-12-11 à 09:00
    When payments-team publie acme-payments v2.4.0 le 2026-12-14 à 10:00
    Then au plus tard 15 minutes après, l'onglet montre « mock Lumen Bank importé · v2.4.0 · 2026-12-14 · 13 opérations · 11 exemples vérifiés »
    And le mock « acme-payments--lumen-bank » ne cite ni « methods.delete » ni « "delete" » ni « internalRiskScore »
    And Microcks ne sert plus la version 2.3.0 de « acme-payments--lumen-bank »

  @AC-05 @happy-path
  Scenario: S5_Refermer l'API retire le mock de ce partenaire, et de lui seul
    Given le mock de Lumen Bank est importé
    And le mock de Norda Bank est importé
    When Inès, de payments-team, referme acme-payments à Lumen Bank le 2026-12-16 à 11:00
    Then l'onglet montre « mock Lumen Bank en cours de retrait · demandé le 2026-12-16 11:00 » jusqu'à la suppression
    And au plus tard 15 minutes après, l'onglet n'a plus de ligne « mock Lumen Bank »
    And Microcks sert « acme-payments--norda-bank » et ne sert plus « acme-payments--lumen-bank »

  @imported @edge-case
  Scenario: S6_Un seul champ masqué, sans autre version ni autre nombre : en préparation tant que l'ancien contrat est servi
    Given le mock de Lumen Bank est importé
    When Inès, de payments-team, masque le champ « last4 » de la réponse 200 de « GET /methods/{id} » le 2026-12-10 à 09:00
    Then l'onglet montre « mock Lumen Bank en préparation · demandé le 2026-12-10 09:00 » jusqu'à l'import
    And au plus tard 15 minutes après, l'onglet montre « mock Lumen Bank importé · v2.3.0 · 2026-12-10 · 14 opérations · 12 exemples vérifiés »

  @declaration @happy-path
  Scenario: S7_Sans dépôt déclaré l'ouverture reste possible, puis la déclaration sert les ouvertures déjà faites
    When Inès, de payments-team, ouvre acme-payments à Lumen Bank le 2026-12-09 à 14:00
    Then l'onglet montre « mock Lumen Bank en attente · aucun dépôt bac à sable déclaré »
    When Thomas, administrateur, déclare le dépôt « acme-org/sandbox »
    Then l'onglet montre « mock Lumen Bank en attente · workflow du dépôt bac à sable à fusionner »
    And une seule PR est ouverte, celle du workflow, que Foundry ne fusionne pas
    When Thomas fusionne la PR du workflow
    Then l'onglet montre « mock Lumen Bank en préparation · demandé le 2026-12-09 14:00 »
    And au plus tard 15 minutes après, l'onglet montre « mock Lumen Bank importé · v2.3.0 · 2026-12-09 · 14 opérations · 12 exemples vérifiés »

  @declaration @error-case
  Scenario Outline: S8_Un dépôt que Foundry ne peut pas servir est refusé en disant pourquoi
    Given <cause>
    When Thomas, administrateur, déclare le dépôt « <dépôt> »
    Then la déclaration est refusée avec « <raison> »
    And aucun dépôt bac à sable n'est déclaré

    Examples:
      | cause                                               | dépôt            | raison                                                                              |
      | l'application n'a pas le droit « workflows: write » | acme-org/sandbox | Droit manquant pour l'application Foundry sur le dépôt bac à sable : workflows: write |
      | le dépôt contient « src/main.py »                   | acme-org/sandbox | ce dépôt contient autre chose que les mocks : src                                   |
      | le dépôt est sur Azure DevOps                       | acme/pay/sandbox | Foundry ne sert pas de dépôt bac à sable sur Azure DevOps                           |

  @private @error-case
  Scenario: S9_Une API devenue privée n'a plus de mock partenaire
    Given le mock de Lumen Bank est importé
    When Inès, de payments-team, rend acme-payments privée le 2026-12-12 à 09:00
    Then l'onglet montre « mock Lumen Bank en cours de retrait · demandé le 2026-12-12 09:00 »
    And au plus tard 15 minutes après, l'onglet n'a plus de ligne « mock Lumen Bank »

  @unreadable @error-case
  Scenario: S10_Le journal des décisions illisible : rien n'est proposé, et la passe suivante reprend
    Given le mock de Lumen Bank est importé
    When le journal des décisions n'est plus lisible pendant 3 minutes
    Then aucune PR n'est ouverte ni fusionnée, et Microcks sert toujours « acme-payments--lumen-bank »

  @unreadable @error-case
  Scenario: S11_Les noms internes illisibles après un masque : l'ancien mock est retiré plutôt que servi
    Given le mock de Lumen Bank est importé
    And les noms des espaces d'équipe ne sont plus lisibles
    When Inès, de payments-team, masque l'opération « DELETE /methods/{id} » le 2026-12-11 à 09:00
    Then au plus tard 15 minutes après, Microcks ne sert plus « acme-payments--lumen-bank »
    And l'onglet montre « mock Lumen Bank en préparation · demandé le 2026-12-11 09:00 »

  @unreadable @error-case
  Scenario: S12_Microcks illisible : aucun mock n'est dit importé
    Given le mock de Lumen Bank est importé
    When Microcks ne répond plus
    Then l'onglet dit que Microcks ne répond pas et ne montre aucun mock importé

  @forge @error-case
  Scenario: S13_La forge ne répond plus pendant une fermeture : le retrait est repris dès qu'elle répond
    Given le mock de Lumen Bank est importé
    And la forge ne répond plus
    When Inès, de payments-team, referme acme-payments à Lumen Bank le 2026-12-16 à 11:00
    Then l'onglet montre « mock Lumen Bank en cours de retrait · demandé le 2026-12-16 11:00 »
    When la forge répond de nouveau
    Then au plus tard 15 minutes après, l'onglet n'a plus de ligne « mock Lumen Bank »

  @merge @error-case
  Scenario: S14_Une PR dont le contrôle est rouge n'est pas fusionnée
    Given le dépôt bac à sable est déclaré et Thomas y a fusionné le workflow
    And le contrôle des PR échoue
    When Inès, de payments-team, ouvre acme-payments à Lumen Bank le 2026-12-09 à 14:00
    Then 15 minutes après, l'onglet montre encore « mock Lumen Bank en préparation · demandé le 2026-12-09 14:00 »
    And une seule PR est ouverte, celle des mocks, et rien n'est fusionné

  @merge @error-case
  Scenario: S15_Un commit poussé par une autre personne sur la PR est remplacé, jamais fusionné
    Given le dépôt bac à sable est déclaré et Thomas y a fusionné le workflow
    And Inès, de payments-team, ouvre acme-payments à Lumen Bank le 2026-12-09 à 14:00
    When une autre personne pousse « mocks/acme-payments--lumen-bank/openapi.json » sur la PR des mocks
    Then au plus tard 15 minutes après, l'onglet montre « mock Lumen Bank importé · v2.3.0 · 2026-12-09 · 14 opérations · 12 exemples vérifiés »
    And le contenu poussé par cette personne n'a jamais été fusionné

  @replicas @edge-case
  Scenario: S16_Deux répliques qui passent au même instant n'ouvrent qu'une PR
    Given le dépôt bac à sable est déclaré et Thomas y a fusionné le workflow
    When Inès, de payments-team, ouvre acme-payments à Lumen Bank le 2026-12-09 à 14:00, deux répliques passant ensemble
    Then une seule PR est ouverte, celle des mocks, et rien n'est fusionné
