@agent-search
Feature: L'agent de Karim cherche une API du catalogue par besoin, champ ou équipe, avec ses droits

  Karim, développeur du service checkout qui code avec un agent IA, connecte son agent au serveur MCP du portail et le
  laisse chercher une API du catalogue avec ses droits, afin que son agent trouve l'API dont il a besoin, avec son
  équipe, sa version et ses écarts datés, au lieu de deviner (FR-203, FR-205). L'outil search_apis d'API Foundry MCP
  appelle la recherche du catalogue du portail (FR-106) au nom de Karim : l'agent voit ce que Karim voit dans la barre
  de recherche, 50 résultats au plus avec leur total (Q3). La recherche trouve un nom d'API, d'opération ou de champ,
  le groupe d'une opération et l'équipe propriétaire d'une API ; chaque résultat donne l'équipe, la version et les
  écarts contrat / trafic de son API avec leur date de vérification, un fait daté, jamais un verdict (FR-102). Elle ne
  connaît rien de privé d'une équipe (NFR-02). Le refus d'un jeton d'agent expiré ou destiné à un autre service
  (AC-04) et l'absence de tout secret dans les réponses du serveur sont prouvés par le test d'intégration d'API Foundry
  MCP : ils ne passent par aucun cas d'usage de Foundry.

  Background:
    Given le catalogue liste acme-payments, de payments-team, en version 2.3.0, dont l'opération refunds.create est du groupe « remboursements » et porte le champ merchantReference
    And ses écarts contrat / trafic ont été vérifiés le 2026-12-08 sans aucun écart

  @AC-02 @walking-skeleton @happy-path
  Scenario: S1_L'agent de Karim trouve acme-payments par le besoin « remboursement », avec son équipe, sa version et ses écarts datés
    When l'agent de Karim, connecté par Karim pour checkout-team en lecture, cherche « remboursement »
    Then acme-payments est renvoyée avec l'équipe « payments-team » et la version 2.3.0
    And ses écarts « 0 écart contrat / trafic » sont renvoyés avec leur date de vérification, le 2026-12-08
    And l'opération refunds.create est citée

  @AC-03 @happy-path
  Scenario Outline: S2_L'agent de Karim trouve acme-payments par un champ comme par une équipe, comme la barre de recherche du portail pour Karim
    When l'agent de Karim, connecté par Karim pour checkout-team en lecture, cherche « <terme> »
    Then la recherche renvoie acme-payments
    And la réponse est celle de la barre de recherche du portail pour Karim cherchant « <terme> »

    Examples:
      | terme             |
      | merchantReference |
      | payments-team     |

  @AC-05 @error-case
  Scenario: S3_L'agent de Karim ne trouve ni un terme absent du catalogue ni un terme privé de payments-team
    Given le terme « fraude » n'existe que dans les données privées de payments-team
    When l'agent de Karim, connecté par Karim pour checkout-team en lecture, cherche « carte-cadeau », puis « fraude »
    Then les deux recherches renvoient une liste vide
    And les deux réponses sont identiques, sans rien qui trahisse l'existence du terme « fraude »
