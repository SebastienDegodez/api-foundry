@graphql-traffic
Feature: Garder les erreurs GraphQL observées comme exemples

  Une API GraphQL répond souvent 200 avec un bloc « errors », et le mock sait le rejouer.
  Karim teste son client quand le service refuse ou échoue à moitié (PRD E2.3, E2.16, E1.11).

  Background:
    Given l'API GraphQL « claims-graph 1.0.0 » de claims-team, importée dans Microcks

  @AC-01 @happy-path
  Scenario: S50_Chaque code d'erreur est un cas, les erreurs sans code en forment un seul
    When le service « claims-graph » répond à ces appels :
      | requête                                          | statut | réponse                                                                                                                         |
      | { claim(number: "1") { number } }                | 200    | {"data":{"claim":{"number":"1"}}}                                                                                               |
      | { claim(number: "2") { number } }                | 200    | {"data":{"claim":null}}                                                                                                         |
      | { claim(number: "3") { number } }                | 200    | {"data":{"claim":null},"errors":[{"message":"Accès refusé","path":["claim"],"extensions":{"code":"FORBIDDEN"}}]}                |
      | { claim(number: "4") { number status } }         | 200    | {"data":{"claim":{"number":"4","status":"DECIDED"}},"errors":[{"message":"Non","path":["claim"],"extensions":{"code":"FORBIDDEN"}}]} |
      | { claim(number: "5") { number } }                | 200    | {"data":null,"errors":[{"message":"Panne","path":["claim"],"extensions":{"code":"TIMEOUT"}}]}                                   |
      | { claim(number: "6") { number } }                | 200    | {"data":{"claim":null},"errors":[{"message":"Oups"}]}                                                                           |
      | { claim(number: "7") { number } }                | 200    | {"data":{"claim":null},"errors":[{"message":"Aïe","extensions":{"code":12}}]}                                                   |
      | { claim(number: "8") { number } }                | 200    | {"data":{"claim":null},"errors":[{"message":"a","extensions":{"code":"TIMEOUT"}},{"message":"b","extensions":{"code":"FORBIDDEN"}}]} |
      | { claim(number: "9") { number } }                | 200    | {"data":{"claim":null},"errors":[{"message":"c","extensions":{"code":"FORBIDDEN"}},{"message":"d","extensions":{"code":"TIMEOUT"}},{"message":"e","extensions":{"code":"TIMEOUT"}}]} |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then ces candidats sont proposés :
      | opération   | candidat  | technique | appels |
      | QUERY claim | traffic-1 | traffic   | 2      |
      | QUERY claim | traffic-2 | traffic   | 1      |
      | QUERY claim | traffic-3 | traffic   | 1      |
      | QUERY claim | traffic-4 | traffic   | 1      |
      | QUERY claim | traffic-5 | traffic   | 2      |
      | QUERY claim | traffic-6 | traffic   | 2      |

  @AC-02 @happy-path
  Scenario Outline: S51_L'exemple garde le message, le chemin et le code, et rien d'autre
    When le service « claims-graph » répond à ces appels :
      | requête   | statut | réponse |
      | <requête> | 200    | <reçu>  |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then l'exemple « traffic-1 » répond 200 et <gardé>

    Examples:
      | requête                                   | reçu                                                                                                                                              | gardé                                                                                                              |
      | { claim { number } }                      | {"data":{"claim":null},"errors":[{"message":"Accès \\"refusé\\"","locations":[{"line":1}],"path":["claim"],"extensions":{"code":"FORBIDDEN","stacktrace":["at x"]},"host":"h"}],"extensions":{"trace":1}} | {"data":{"claim":null},"errors":[{"message":"Accès \\"refusé\\"","path":["claim"],"extensions":{"code":"FORBIDDEN"}}]} |
      | { claim { number } }                      | {"data":null,"errors":[{"message":"Panne"}]}                                                                                                      | {"data":null,"errors":[{"message":"Panne"}]}                                                                       |
      | { claim { number } }                      | {"errors":[{"message":"Panne","extensions":{"trace":"x"}}]}                                                                                       | {"errors":[{"message":"Panne"}]}                                                                                   |
      | { claim { number } }                      | {"data":{},"errors":[{"message":"Panne"}]}                                                                                                        | {"data":{"claim":null},"errors":[{"message":"Panne"}]}                                                             |
      | { claim { number status } }               | {"data":{"claim":{"number":"1","status":null}},"errors":[{"message":"Panne","path":["claim","status"]}]}                                          | {"data":{"claim":{"number":"1","status":null}},"errors":[{"message":"Panne","path":["claim","status"]}]}           |
      | { c: claim { p: policy { h: holder } } }  | {"data":{"c":{"p":{"h":null}}},"errors":[{"message":"Panne","path":["c","p","h"]}]}                                                               | {"data":{"claim":{"policy":{"holder":null}}},"errors":[{"message":"Panne","path":["claim","policy","holder"]}]}    |
      | { cs: claims { n: number ...F } } fragment F on Claim { h: amount } | {"data":{"cs":[{"n":"1","h":null}]},"errors":[{"message":"Panne","path":["cs",0,"h"]}]}                                 | {"data":{"claims":[{"number":"1","amount":null}]},"errors":[{"message":"Panne","path":["claims",0,"amount"]}]}     |
      | { claim { number } }                      | {"data":{"claim":null},"errors":[{"message":"Panne","path":["claim","secret",{"a":1}]}]}                                                          | {"data":{"claim":null},"errors":[{"message":"Panne","path":["claim"]}]}                                            |
      | { openClaims }                            | {"data":null,"errors":[{"message":"Panne","path":["openClaims"]}]}                                                                                | {"data":null,"errors":[{"message":"Panne","path":["openClaims"]}]}                                                 |
      | { claim { number } }                      | {"data":{"claim":null},"errors":[{"path":["claim"]}]}                                                                                             | {"data":{"claim":null}} |
      | { claim { number } }                      | {"data":{"claim":{"number":"1"}},"errors":[]}                                                                                                     | {"data":{"claim":{"number":"1"}}}                                                                                  |
      | { claim { number } }                      | {"data":{"claim":{"number":"1"}},"errors":["x",null]}                                                                                             | {"data":{"claim":{"number":"1"}}}                                                                                  |
      | { claim { number } }                      | {"data":{"claim":{"number":"1"}},"errors":null}                                                                                                   | {"data":{"claim":{"number":"1"}}}                                                                                  |
      | { claim { number } } | {"data":null,"errors":[{"message":"Panne","extensions":{"code":"auth\\/refus\\u00e9"}}]} | {"data":null,"errors":[{"message":"Panne","extensions":{"code":"auth/refusé"}}]} |
      | { claim { policy { number } ... on Claim { policy { h: holder } } } } | {"data":{"claim":{"policy":{"number":"P","h":null}}},"errors":[{"message":"Panne","path":["claim","policy","h"]}]} | {"data":{"claim":{"policy":{"number":"P","holder":null}}},"errors":[{"message":"Panne","path":["claim","policy","holder"]}]} |
      | { claim { owner { __typename ... on Person { x: birthYear } ... on Company { x: siret } } } } | {"data":{"claim":{"owner":null}},"errors":[{"message":"Panne","path":["claim","owner","x"]}]} | {"data":{"claim":{"owner":null}},"errors":[{"message":"Panne","path":["claim","owner"]}]} |
      | { claim { ul: number } } | {"data":{"claim":null},"errors":[{"message":"Panne","path":["claim",null]}]} | {"data":{"claim":null},"errors":[{"message":"Panne","path":["claim"]}]} |
      | { claim { number } } | {"data":{"claim":null},"errors":[{"message":"Panne","path":[1]}]} | {"data":{"claim":null},"errors":[{"message":"Panne"}]} |

  @AC-03 @happy-path
  Scenario Outline: S52_L'erreur va à l'exemple de son opération, et à tous sans chemin
    When le service « claims-graph » répond à ces appels :
      | requête                                                                  | statut | réponse                                                              |
      | { a: claim(number: "1") { number } b: byAmount(amount: 2) { number } }   | 200    | {"data":<données>,"errors":[{"message":"Panne"<chemin>}]} |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then les exemples répondent <réponses>

    Examples:
      | données                         | chemin               | réponses                                                                                                                                                                          |
      | {"a":{"number":"1"},"b":null}   | ,"path":["b"]        | {"data":{"claim":{"number":"1"}}} puis {"data":{"byAmount":null},"errors":[{"message":"Panne","path":["byAmount"]}]}                                                                |
      | {"a":null,"b":null}             |                      | {"data":{"claim":null},"errors":[{"message":"Panne"}]} puis {"data":{"byAmount":null},"errors":[{"message":"Panne"}]}                                                              |
      | {"a":null,"b":null}             | ,"path":[]           | {"data":{"claim":null},"errors":[{"message":"Panne"}]} puis {"data":{"byAmount":null},"errors":[{"message":"Panne"}]}                                                              |
      | {"a":null,"b":null}             | ,"path":["inconnu"]  | {"data":{"claim":null},"errors":[{"message":"Panne"}]} puis {"data":{"byAmount":null},"errors":[{"message":"Panne"}]}                                                              |
      | null                            | ,"path":["b"]        | {"data":null,"errors":[{"message":"Panne","path":["byAmount"]}]}                                                                                                                  |

  @AC-03 @edge-case
  Scenario: S57_Un champ garde ses erreurs, puis celles qui valent pour tous
    When le service « claims-graph » répond à ces appels :
      | requête                                                                | statut | réponse |
      | { a: claim(number: "1") { number } b: byAmount(amount: 2) { number } } | 200    | {"data":null,"errors":[{"message":"Tous"},{"message":"A","path":["a"]},{"message":"B","path":["b"]}]} |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then les exemples répondent {"data":null,"errors":[{"message":"A","path":["claim"]},{"message":"Tous"}]} puis {"data":null,"errors":[{"message":"B","path":["byAmount"]},{"message":"Tous"}]}

  @AC-04 @happy-path
  Scenario Outline: S53_Le mock répond 200 : un autre statut observé est dit à la revue
    When le service « claims-graph » répond à ces appels :
      | requête              | statut   | réponse                                                                |
      | { claim { number } } | <statut> | {"data":{"claim":null},"errors":[{"message":"Panne","path":["claim"]}]} |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then l'exemple « traffic-1 » répond 200 et {"data":{"claim":null},"errors":[{"message":"Panne","path":["claim"]}]}
    And la revue note seulement : <notes>
    And les contrôles de la livraison ne trouvent rien

    Examples:
      | statut | notes                            |
      | 200    | rien                             |
      | 403    | response.status StatusNotServed  |
      | 500    | response.status StatusNotServed  |

  @AC-02 @edge-case
  Scenario: S54_Chaque texte gardé d'une erreur vient du trafic, un message masqué est à compléter
    When le service « claims-graph » répond à ces appels :
      | requête              | statut | réponse                                                                                                    |
      | { claim { number } } | 200    | {"data":{"claim":null},"errors":[{"message":"[REDACTED]","extensions":{"code":"FORBIDDEN"}},{"message":"Non"}]} |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then la revue note seulement : response.body.errors[0].message MaskedValueToComplete
    And ces valeurs ont une origine :
      | valeur                                  | origine        |
      | response.body.errors[0].message         | traffic masked |
      | response.body.errors[0].extensions.code | traffic        |
      | response.body.errors[1].message         | traffic        |

  @AC-04 @edge-case
  Scenario Outline: S55_Les contrôles lisent un exemple en erreur comme le mock
    When le service « claims-graph » répond à ces appels :
      | requête   | statut | réponse |
      | <requête> | 200    | <reçu>  |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then les contrôles de la livraison trouvent seulement : <places>

    Examples:
      | requête                             | reçu                                                                                                  | places            |
      | { claim { number } }                | {"errors":[{"message":"Panne"}]}                                                                      | rien              |
      | { claims { number } }               | {"data":null,"errors":[{"message":"Panne","path":["claims"]}]}                                        | rien              |
      | { claim { number status } }         | {"data":{"claim":{"number":"1","status":"LOST"}},"errors":[{"message":"Panne","path":["claim"]}]}     | data.claim.status |
      | { claim { number } }                | {"data":{"claim":null},"errors":[{"message":"{{ now() }}"}]}                                         | response          |

  @AC-01 @edge-case
  Scenario: S56_Un appel qui échoue sans dire d'erreur ne donne pas d'exemple
    When le service « claims-graph » répond à ces appels :
      | requête                           | statut | réponse                            |
      | { claim(number: "1") { number } } | 500    | {"data":{"claim":{"number":"1"}}}  |
      | { claim(number: "2") { number } } | 502    | {"data":null,"errors":[]}          |
    Then « claims-graph 1.0.0 » n'a aucun candidat
