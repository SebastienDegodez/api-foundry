@traffic-deduplication
Feature: Dédoublonner le trafic par classe d'équivalence

  Claire, QA de l'équipe paiements, relit une poignée d'exemples représentatifs au lieu de centaines d'appels
  identiques : traffic.dedup v1 regroupe les appels d'une opération qui relèvent du même cas, la même partition
  d'équivalence, et n'en garde qu'un comme exemple candidat, qui dit combien d'appels il représente (E2.16, PRD §8).
  Deux appels sont du même cas quand ils ont le même statut, le même type de réponse et, pour chaque champ que le
  contrat déclare, la même partition : absent, la valeur énumérée elle-même, une valeur permise ou une valeur hors
  contrat. Le décodage OTLP et la session enregistrée pastry-session.otlp.json sont prouvés par les tests de
  foundry-infrastructure et de foundry-app.

  Background:
    Given API Pastry 2.0, commune, dont « GET /pastry/{name} » répond 200 une pâtisserie de taille S, M ou L, ou 404, et « POST /order » crée une commande, 201 ou 400

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Claire obtient 3 candidats pour 120 lectures de pâtisserie réparties en 3 cas, chacun avec ses appels
    Given payments-team a observé ces appels :
      | appels | requête                  | statut | corps de requête | corps de réponse                                |
      | 50     | GET /pastry/Millefeuille | 200    |                  | {"name":"Millefeuille","size":"L","price":4.5}  |
      | 30     | GET /pastry/Eclair       | 200    |                  | {"name":"Eclair","size":"L","price":3.2}        |
      | 30     | GET /pastry/Chou         | 200    |                  | {"name":"Chou","size":"S","price":2.1}          |
      | 10     | GET /pastry/Inconnue     | 404    |                  | {"error":"unknown pastry"}                      |
    When Claire demande les exemples d'API Pastry 2.0 depuis le trafic
    Then 3 candidats sont proposés :
      | opération          | candidat  | appels | statut | hors contrat |
      | GET /pastry/{name} | traffic-1 | 80     | 200    |              |
      | GET /pastry/{name} | traffic-2 | 30     | 200    |              |
      | GET /pastry/{name} | traffic-3 | 10     | 404    |              |
    And chaque candidat cite l'algorithme « traffic.dedup v1 »

  @AC-02 @happy-path
  Scenario: S2_Claire obtient un candidat par statut pour 40 créations de commande identiques au statut près
    Given payments-team a observé ces appels :
      | appels | requête     | statut | corps de requête                        | corps de réponse                        |
      | 28     | POST /order | 201    | {"pastry":"Millefeuille","quantity":2} | {"pastry":"Millefeuille","quantity":2} |
      | 12     | POST /order | 400    | {"pastry":"Millefeuille","quantity":2} | {"pastry":"Millefeuille","quantity":2} |
    When Claire demande les exemples d'API Pastry 2.0 depuis le trafic
    Then 2 candidats sont proposés :
      | opération   | candidat  | appels | statut | hors contrat |
      | POST /order | traffic-1 | 28     | 201    |              |
      | POST /order | traffic-2 | 12     | 400    |              |

  @AC-03 @edge-case
  Scenario: S3_Claire garde la lecture unique d'un Eclair de taille XL comme candidat distinct signalé hors contrat
    Given payments-team a observé ces appels :
      | appels | requête                  | statut | corps de requête | corps de réponse                               |
      | 20     | GET /pastry/Millefeuille | 200    |                  | {"name":"Millefeuille","size":"L","price":4.5} |
      | 1      | GET /pastry/Eclair       | 200    |                  | {"name":"Eclair","size":"XL","price":3.2}      |
    When Claire demande les exemples d'API Pastry 2.0 depuis le trafic
    Then 2 candidats sont proposés :
      | opération          | candidat  | appels | statut | hors contrat       |
      | GET /pastry/{name} | traffic-1 | 20     | 200    |                    |
      | GET /pastry/{name} | traffic-2 | 1      | 200    | response.body.size |
