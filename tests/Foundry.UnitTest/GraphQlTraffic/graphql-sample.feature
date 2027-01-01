@graphql-traffic
Feature: Montrer le trafic GraphQL dans la démo du sample

  Le sample envoie une session enregistrée de « Claims graph ». Elle casse ici avant de casser la démo.

  @AC-01 @happy-path
  Scenario: S77_La session du sample donne un cas normal, un « null » et une erreur
    Given l'API GraphQL « Claims graph » du sample
    When le sample envoie sa session enregistrée
    And Karim ouvre les candidats de « Claims graph 1.0.0 »
    Then ces candidats sont proposés :
      | opération             | candidat  | technique | appels |
      | QUERY claim           | traffic-1 | traffic   | 1      |
      | QUERY claim           | traffic-2 | traffic   | 1      |
      | QUERY claim           | traffic-3 | traffic   | 1      |
      | QUERY claim           | traffic-4 | traffic   | 1      |
      | MUTATION declareClaim | traffic-1 | traffic   | 2      |
    And les exemples répondent {"data":{"claim":{"number":"CLM-2026-0011","status":"DECIDED","amount":1840.5,"decision":{"accepted":true,"by":"Karim","reason":null}}}} puis {"data":{"claim":{"number":"CLM-2026-0012","status":"DECLARED","amount":320}}} puis {"data":{"claim":null}} puis {"data":{"claim":null},"errors":[{"message":"Another team reads this claim","path":["claim"],"extensions":{"code":"FORBIDDEN"}}]} puis {"data":{"declareClaim":{"number":"CLM-2026-0013","status":"DECLARED","occurredOn":"2026-11-12"}}}
    And « Claims graph 1.0.0 » a 5 candidats et ces appels non lus :
      | raison          | appels |
      | no-request-body | 1      |
