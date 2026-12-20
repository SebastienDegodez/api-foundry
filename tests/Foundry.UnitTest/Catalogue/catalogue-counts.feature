@catalogue-counts
Feature: Karim voit combien d'API chaque filtre du catalogue garde et trie les API

  Karim, développeur du service checkout, voit d'un coup d'œil ce que le catalogue couvre (FR-101, NFR-03) : l'en-tête
  compte les API listées et leurs équipes, chaque pastille de portée (« Mes API », « Communes », « Toutes ») porte le
  nombre d'API qu'elle garderait sous les autres filtres choisis, et il trie les API par dernière vérification ou par nom.
  Foundry compte et trie ; la page ne recompte rien. Une API commune ou de propriétaire inconnu n'est d'aucune équipe ;
  une API de deux équipes compte pour chacune. La dernière vérification d'une API est celle de ses écarts contrat /
  trafic ; une API sans trafic observé n'a jamais été vérifiée et vient après les autres.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Lucas voit que le catalogue tient 24 API de 6 équipes
    Given le catalogue vérifié compte ces API :
      | propriétaire   | protocole | API |
      | checkout-team  | REST      | 7   |
      | payments-team  | REST      | 5   |
      | orders-team    | REST      | 3   |
      | customer-team  | REST      | 2   |
      | logistics-team | REST      | 1   |
      | loyalty-team   | REST      | 1   |
      | API commune    | REST      | 5   |
    And Lucas est membre de checkout-team et de payments-team
    When Lucas choisit « Toutes » et tous les protocoles
    Then l'en-tête compte 24 API et 6 équipes

  @AC-02 @edge-case
  Scenario Outline: S2_Lucas voit le compte de chaque pastille de portée suivre le filtre protocole
    Given le catalogue vérifié compte ces API :
      | propriétaire   | protocole  | API |
      | checkout-team  | REST       | 6   |
      | checkout-team  | Événements | 1   |
      | payments-team  | REST       | 5   |
      | orders-team    | REST       | 3   |
      | customer-team  | REST       | 2   |
      | logistics-team | Événements | 1   |
      | loyalty-team   | REST       | 1   |
      | API commune    | REST       | 4   |
      | API commune    | GraphQL    | 1   |
    And Lucas est membre de checkout-team et de payments-team
    When Lucas choisit « <portée> » et <protocole>
    Then les pastilles portent « Mes API · <mes> », « Communes · <communes> » et « Toutes · <toutes> »
    And l'en-tête compte <API> API et <équipes> équipes

    Examples:
      | portée  | protocole           | mes | communes | toutes | API | équipes |
      | Toutes  | tous les protocoles | 12  | 5        | 24     | 24  | 6       |
      | Toutes  | REST                | 11  | 4        | 21     | 21  | 5       |
      | Mes API | REST                | 11  | 4        | 21     | 11  | 2       |

  @AC-01 @edge-case
  Scenario: S4_Une API de deux équipes compte pour chacune, une API de propriétaire inconnu pour aucune
    Given le catalogue vérifié compte ces API :
      | propriétaire                    | protocole | API |
      | checkout-team et payments-team  | REST      | 1   |
      | checkout-team                   | REST      | 2   |
      | propriétaire inconnu            | REST      | 1   |
      | API commune                     | REST      | 1   |
    And Lucas est membre de checkout-team et de payments-team
    When Lucas choisit « Toutes » et tous les protocoles
    Then l'en-tête compte 5 API et 2 équipes
    And les pastilles portent « Mes API · 3 », « Communes · 1 » et « Toutes · 5 »

  @AC-03 @happy-path
  Scenario Outline: S3_Karim trie le catalogue par dernière vérification ou par nom
    Given le catalogue vérifié compte ces API, vérifiées par leur trafic :
      | API            | dernière vérification |
      | acme-payments  | il y a 2 h            |
      | acme-customers | il y a 40 min         |
      | acme-geo       | jamais                |
      | acme-orders    | il y a 1 h            |
      | acme-billing   | il y a 1 h            |
      | acme-audit     | jamais                |
    When Karim trie le catalogue par « <tri> »
    Then le catalogue liste <ordre>

    Examples:
      | tri                   | ordre                                                                         |
      | dernière vérification | acme-customers, acme-billing, acme-orders, acme-payments, acme-audit, acme-geo |
      | nom                   | acme-audit, acme-billing, acme-customers, acme-geo, acme-orders, acme-payments |
