@catalogue-breaking-changes
Feature: Karim repère dès le catalogue les API qui vont casser leurs consommateurs

  Karim, développeur du service checkout, voit dès le catalogue quelles API vont casser, afin de s'en occuper avant que
  son service ne casse (FR-301). Une carte porte la pastille « changement cassant » tant qu'une version proposée de
  l'API a au moins un changement cassant : ouverte, ou fusionnée et gardée jusqu'à la comparaison suivante. Chaque ligne
  du panneau « Changements récents » dit en une phrase ce qui change : Foundry la tient du premier changement cassant
  que diff.classifier v1 a classé, sinon du premier changement, et compte les autres (« et 2 autres changements »),
  sans IA ; la page l'écrit avec les mots de la page « Changements ».

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim voit la pastille « changement cassant » sur la seule carte d'une API qui va casser
    Given acme-orders v2.4.1, d'orders-team, dont la v3.0.0 est proposée avec 1 changement cassant
    And acme-payments v2.3.0, de payments-team, dont la v2.4.0 est proposée sans changement cassant
    And acme-customers v1.0.0, de customer-team, sans version proposée
    When Karim ouvre le catalogue
    Then seule la carte d'acme-orders porte « changement cassant »

  @AC-01 @edge-case
  Scenario: S2_Karim voit encore la pastille d'une version cassante fusionnée tant qu'aucune version ne la suit
    Given acme-orders v2.4.1, d'orders-team, dont la v3.0.0 proposée avec 1 changement cassant a été fusionnée
    When Karim ouvre le catalogue
    Then seule la carte d'acme-orders porte « changement cassant »

  @AC-02 @happy-path
  Scenario Outline: S3_Karim lit en une phrase ce que change une version proposée
    Given acme-orders v2.4.1, d'orders-team, dont la v3.0.0 est proposée avec ces changements :
      | opération        | partie   | champ  | genre      | valeur  | sens    | verdict      |
      | POST /orders     | request  | note   | property   |         | added   | <premier>    |
      | GET /orders/{id} | response | status | enum-value | PENDING | removed | <deuxième>   |
      | GET /orders/{id} | response | eta    | property   |         | added   | compatible   |
    When Karim ouvre le catalogue
    Then la ligne d'acme-orders du panneau « Changements récents » dit le <rang> changement, et 2 autres changements

    Examples:
      | premier    | deuxième   | rang |
      | compatible | breaking   | 2e   |
      | compatible | compatible | 1er  |
      | breaking   | breaking   | 1er  |

  @AC-02 @edge-case
  Scenario: S4_Karim lit le seul changement d'une version proposée, sans autre changement
    Given acme-orders v2.4.1, d'orders-team, dont la v3.0.0 est proposée avec ces changements :
      | opération        | partie   | champ  | genre      | valeur  | sens    | verdict  |
      | GET /orders/{id} | response | status | enum-value | PENDING | removed | breaking |
    When Karim ouvre le catalogue
    Then la ligne d'acme-orders du panneau « Changements récents » dit le 1er changement, et 0 autres changements
