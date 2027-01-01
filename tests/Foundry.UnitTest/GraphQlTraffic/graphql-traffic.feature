@graphql-traffic
Feature: Tirer les exemples d'une API GraphQL de son trafic

  Karim, développeur de claims-team, ouvre les exemples que le trafic donne à « claims-graph » : la requête appelée, ses
  variables et sa réponse, pour que son mock réponde comme le vrai service, sans rien écrire à la main (PRD E2.3, E2.4, E1.11).

  Background:
    Given l'API GraphQL « claims-graph 1.0.0 » de claims-team, importée dans Microcks

  @AC-01 @AC-02 @AC-03 @walking-skeleton @happy-path
  Scenario: S1_Karim obtient l'exemple d'une requête appelée avec sa variable
    When le service « claims-graph » reçoit cet appel :
      | requête                                                       | variables               | data                                                      |
      | query($n: String) { claim(number: $n) { number status } }     | {"n":"CLM-2026-0001"}   | {"claim":{"number":"CLM-2026-0001","status":"DECIDED"}}   |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then ces candidats sont proposés :
      | opération   | candidat  | technique | appels |
      | QUERY claim | traffic-1 | traffic   | 1      |
    And l'exemple « traffic-1 » de « claim » envoie « query claim($number: String) { claim(number: $number) { number status } } » avec {"number":"CLM-2026-0001"}
    And il répond 200 et {"data":{"claim":{"number":"CLM-2026-0001","status":"DECIDED"}}}
    And chaque valeur vient du trafic :
      | valeur                             |
      | request.body.variables.number      |
      | response.body.data.claim.number    |
      | response.body.data.claim.status    |
    And la revue annonce les exemples d'une API GraphQL

  @AC-01 @happy-path
  Scenario Outline: S2_Un service est rattaché à l'API GraphQL par les règles de REST
    Given <rattachement>
    When le service « <service> » reçoit un appel de « claim »
    Then le flux « <service> » est rattaché à « claims-graph 1.0.0 » par « <règle> », avec 1 échange
    And « claims-graph 1.0.0 » a 1 candidat

    Examples:
      | rattachement                                                     | service       | règle           |
      | aucune correspondance de plus                                    | Claims Graph  | service-name    |
      | le label « foundry-service-name=claims-svc » sur l'API GraphQL   | claims-svc    | microcks-label  |
      | la ligne de mappings.yaml « claims-gw » vers « claims-graph 1.0.0 » | claims-gw     | team-mapping    |

  @AC-01 @edge-case
  Scenario: S3_Une API REST du même nom garde son flux, et chacune a ses candidats
    Given l'API REST « claims-graph 2.0.0 » de claims-team, importée dans Microcks
    When le service « claims-graph » reçoit un appel de « claim »
    And le service « claims-graph » reçoit une lecture « GET /claims/CLM-2026-0001 »
    Then le flux « claims-graph » est rattaché à « claims-graph 2.0.0 » par « service-name », avec 2 échanges
    And les API qui ont des candidats sont « claims-graph 2.0.0, claims-graph 1.0.0 »

  @AC-01 @edge-case
  Scenario: S4_Un service que deux lignes rattachent à deux API GraphQL attend un choix, sans dire d'API inconnue
    Given l'API GraphQL « policies-graph 1.0.0 » de claims-team, importée dans Microcks
    And la ligne de mappings.yaml « claims-gw » vers « claims-graph 1.0.0 »
    And la ligne de mappings.yaml « claims-gw » vers « policies-graph 1.0.0 »
    When le service « claims-gw » reçoit un appel de « claim »
    Then le flux « claims-gw » n'est rattaché à aucune API, et aucune n'est dite inconnue

  @AC-01 @edge-case
  Scenario: S5_Le schéma du dépôt est lu avant celui de Microcks, pour une seule API
    Given le même schéma dans le dépôt de claims-team
    When le service « claims-graph » reçoit un appel de « claim »
    Then les API qui ont des candidats sont « claims-graph 1.0.0 »
    And ils viennent de « git », selon « graph/claims-graph.graphql »

  @AC-01 @error-path
  Scenario: S6_Microcks ne répond plus, et le schéma du dépôt suffit
    Given le même schéma dans le dépôt de claims-team
    And Microcks ne répond plus
    When le service « claims-graph » reçoit un appel de « claim »
    Then les API qui ont des candidats sont « claims-graph 1.0.0 »
    And la source « microcks » est dite non jointe

  @AC-01 @error-path
  Scenario: S7_Un schéma illisible est laissé de côté, les autres sont lus
    Given l'API GraphQL « broken-graph 1.0.0 » de claims-team, importée dans Microcks avec un schéma illisible
    And l'API GraphQL « lost-graph 1.0.0 » de claims-team, dont Microcks n'a plus le schéma
    And l'API GraphQL « free-graph 1.0.0 », qui n'est à aucune équipe
    When le service « claims-graph » reçoit un appel de « claim »
    And le service « free-graph » reçoit un appel de « claim »
    Then les API qui ont des candidats sont « claims-graph 1.0.0 »

  @AC-03 @happy-path
  Scenario: S8_Une modification est rangée sous son nom dans le fichier
    When le service « claims-graph » reçoit cet appel :
      | requête                                                                    | variables                                       | data                                                                        |
      | mutation Declare($c: ClaimInput!) { declareClaim(claim: $c) { number status } } | {"c":{"policyNumber":"POL-1","amount":120.5}} | {"declareClaim":{"number":"CLM-2026-0002","status":"DECLARED"}} |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then ces candidats sont proposés :
      | opération             | candidat  | technique | appels |
      | MUTATION declareClaim | traffic-1 | traffic   | 1      |
    And l'exemple « traffic-1 » de « declareClaim » envoie « mutation declareClaim($claim: ClaimInput!) { declareClaim(claim: $claim) { number status } } » avec {"claim":{"policyNumber":"POL-1","amount":120.5}}
    And il répond 200 et {"data":{"declareClaim":{"number":"CLM-2026-0002","status":"DECLARED"}}}

  @AC-03 @edge-case
  Scenario: S9_Une requête et une modification du même nom ne prennent pas la place l'une de l'autre
    When le service « claims-graph » reçoit ces appels :
      | requête                                                       | variables               | data                                 |
      | query($n: String) { claim(number: $n) { number } }            | {"n":"CLM-2026-0001"}   | {"claim":{"number":"CLM-2026-0001"}} |
      | mutation($n: String) { claim(number: $n) { number } }         | {"n":"CLM-2026-0001"}   | {"claim":{"number":"CLM-2026-0001"}} |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then ces candidats sont proposés :
      | opération      | candidat  | technique | appels |
      | QUERY claim    | traffic-1 | traffic   | 1      |
      | MUTATION claim | traffic-2 | traffic   | 1      |
    And l'exemple « traffic-1 » de « claim » envoie « query claim($number: String) { claim(number: $number) { number } } » avec {"number":"CLM-2026-0001"}
    And l'exemple « traffic-2 » de « claim » envoie « mutation claim($number: String) { claim(number: $number) { number } } » avec {"number":"CLM-2026-0001"}

  @AC-02 @edge-case
  Scenario: S10_Les appels d'une même sorte ne donnent qu'un exemple, les champs demandés comptent
    When le service « claims-graph » reçoit ces appels :
      | requête                                                       | variables               | data                                                      |
      | query($n: String) { claim(number: $n) { number status } }     | {"n":"CLM-2026-0001"}   | {"claim":{"number":"CLM-2026-0001","status":"DECIDED"}}   |
      | query($n: String) { claim(number: $n) { number status } }     | {"n":"CLM-2026-0001"}   | {"claim":{"number":"CLM-2026-0001","status":"DECIDED"}}   |
      | query($n: String) { claim(number: $n) { number amount } }     | {"n":"CLM-2026-0001"}   | {"claim":{"number":"CLM-2026-0001","amount":120.5}}       |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then ces candidats sont proposés :
      | opération   | candidat  | technique | appels |
      | QUERY claim | traffic-1 | traffic   | 2      |
      | QUERY claim | traffic-2 | traffic   | 1      |

  @AC-03 @edge-case
  Scenario Outline: S11_L'exemple garde ce que la requête demande, sous la forme de la réponse
    When le service « claims-graph » reçoit cet appel :
      | requête   | variables   | data      |
      | <requête> | <variables> | <reçu>    |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then l'exemple « traffic-1 » de « <nom> » envoie « <envoyé> » avec <arguments>
    And il répond 200 et {"data":<gardé>}
    And aucune valeur n'est dite hors du contrat

    Examples:
      | nom        | requête                                                            | variables | reçu                                                                                                  | envoyé                                                                                                          | arguments | gardé                                                                       |
      | claim      | query($n: String) { claim(number: $n) { policy { holder } } }      | {"n":"1"} | {"claim":{"number":"1","policy":{"number":"P","holder":"Ana"},"extra":"x"},"other":1}                 | query claim($number: String) { claim(number: $number) { policy { holder } } }                                   | {"number":"1"} | {"claim":{"policy":{"holder":"Ana"}}}                                  |
      | claims     | query($s: ClaimStatus) { claims(status: $s) { number } }           | {"s":"DECIDED"} | {"claims":[{"number":"1","amount":2},{"number":"2"}]}                                           | query claims($status: ClaimStatus) { claims(status: $status) { number } }                                       | {"status":"DECIDED"} | {"claims":[{"number":"1"},{"number":"2"}]}                       |
      | claim      | query($n: String) { claim(number: $n) { number } }                 | {"n":"9"} | {"claim":null}                                                                                        | query claim($number: String) { claim(number: $number) { number } }                                              | {"number":"9"} | {"claim":null}                                                         |
      | claim      | query($n: String) { claim(number: $n) { number policy { holder } } } | {"n":"1"} | {"claim":{"number":"1","policy":null}} | query claim($number: String) { claim(number: $number) { number policy { holder } } } | {"number":"1"} | {"claim":{"number":"1","policy":null}} |
      | openClaims | { openClaims }                                                     | {}        | {"openClaims":3}                                                                                      | query openClaims { openClaims }                                                                                 | aucune variable | {"openClaims":3}                                                      |
      | claim      | query($n: String) { claim(number: $n) { number } }                 | {}        | {"claim":{"number":"1"}}                                                                              | query claim { claim { number } }                                                                                | aucune variable | {"claim":{"number":"1"}}                                              |
      | motto      | query($t: String) {\n  motto(text: $t)\n}                          | {"t":"a \"b\" é"} | {"motto":"a \"b\" é"}                                                                         | query motto($text: String) { motto(text: $text) }                                                               | {"text":"a \"b\" é"} | {"motto":"a \"b\" é"}                                            |

  @AC-02 @error-path
  Scenario Outline: S12_Un appel que Foundry ne sait pas encore lire ne donne rien, et n'empêche pas les autres
    When le service « claims-graph » reçoit le corps <envoyé> et répond <statut> et <reçu>
    And le service « claims-graph » reçoit un appel de « claim »
    Then « claims-graph 1.0.0 » a 1 candidat, pour 1 appel

    Examples:
      | envoyé                                                                                                             | statut | reçu                                                        |
      | aucun                                                                                                              | 200    | {"data":{"claim":{"number":"1"}}}                           |
      | {"query":"query($n: String) { claim(number: $n) { number } }","variables":{"n":"1"}}                              | 200    | aucun                                                       |
      | { claim { number } }                                                                                               | 200    | {"data":{"claim":{"number":"1"}}}                           |
      | {"query":"query($n: String) { claim(number: $n) { number } }","variables":{"n":"1"}}                              | 200    | <html>                                                      |
      | {"query":"{ claim { number } }"                                                                                    | 200    | {"data":{"claim":{"number":"1"}}}                           |
      | {"query":"{ claim { number } }"}                                                                                   | 200    | {"data":{"claim":{"number":"1                               |
      | {"query":[[[[[[[[[[[[[[[[[[\uzzzz]]]]]]]]]]]]]]]]]]} | 200 | {"data":{"claim":{"number":"1"}}} |
      | {"query":"{ claim { number } }"} | 200 | {"data":{"claim":{"number":[[[[[[[[[[[[[[[[[[x]]]]]]]]]]]]]]]]]]}}} |
      | {"operationName":"claim"}                                                                                          | 200    | {"data":{"claim":{"number":"1"}}}                           |
      | {"query":12}                                                                                                       | 200    | {"data":{"claim":{"number":"1"}}}                           |
      | {"query":"{ claim { number }"}                                                                                     | 200    | {"data":{"claim":{"number":"1"}}}                           |
      | {"query":"{ claim { number } }"}                                                                                   | 500    | {"data":{"claim":{"number":"1"}}}                           |
      | {"query":"{ claim { number } }"}                                                                                   | 200    | {"data":{"claim":{"number":"1"}},"errors":[{"message":"no"}]} |
      | {"query":"{ claim { number } }"}                                                                                   | 200    | {"extensions":{}}                                           |
      | {"query":"{ claim { number } }"}                                                                                   | 200    | {"data":{"other":1}}                                        |
      | {"query":"{ unknown { number } }"}                                                                                 | 200    | {"data":{"unknown":{"number":"1"}}}                         |
      | {"query":"query($n: String) { claim(unknown: $n) { number } }","variables":{"n":"1"}}                             | 200    | {"data":{"claim":{"number":"1"}}}                           |
      | {"query":"{ claim }"}                                                                                              | 200    | {"data":{"claim":{"number":"1"}}}                           |
      | {"query":"{ openClaims { number } }"}                                                                              | 200    | {"data":{"openClaims":3}}                                   |

  @AC-01 @AC-02 @edge-case
  Scenario: S13_Un échange d'un fichier HAR ne reçoit aucun candidat de l'API GraphQL
    When Karim importe un fichier HAR qui contient un appel de « claim »
    Then « claims-graph 1.0.0 » n'a aucun candidat

  @AC-05 @error-path
  Scenario: S14_Nadia, d'une autre équipe, n'ouvre pas les candidats de l'API
    When le service « claims-graph » de payments-team reçoit un appel de « claim »
    And Nadia, de payments-team, ouvre les candidats de « claims-graph 1.0.0 »
    Then l'ouverture est refusée : aucun candidat du trafic pour « claims-graph 1.0.0 »
    And le flux « claims-graph » de payments-team n'est rattaché à aucune API

  @AC-06 @guard
  Scenario: S15_L'audit lit les mêmes contrats qu'avant
    Given l'API REST « claims-graph 2.0.0 » de claims-team, importée dans Microcks
    When Karim demande les contrats que l'audit lit
    Then l'audit lit seulement « claims-graph.yaml »

  @AC-05 @error-path
  Scenario: S16_Une API donnée à une autre équipe ne prend plus le trafic, même si le dépôt a son schéma
    Given le même schéma dans le dépôt de claims-team
    And l'administrateur a donné « claims-graph » à payments-team
    When le service « claims-graph » reçoit un appel de « claim »
    Then « claims-graph 1.0.0 » n'a aucun candidat

  @AC-03 @edge-case
  Scenario Outline: S17_La revue dit la valeur que le schéma n'autorise pas, ou qui manque
    When le service « claims-graph » reçoit cet appel :
      | requête                                                   | variables             | data            |
      | query($n: String) { claim(number: $n) { number status } } | {"n":"CLM-2026-0001"} | {"claim":<reçu>} |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then la revue dit « response.body.data.claim.status » hors du contrat, et rien d'autre

    Examples:
      | reçu                                       |
      | {"number":"CLM-2026-0001","status":"LOST"} |
      | {"number":"CLM-2026-0001"}                 |

  @AC-03 @edge-case
  Scenario: S18_La revue dit l'argument que le schéma exige et que l'appel ne donne pas
    When le service « claims-graph » reçoit cet appel :
      | requête                                                      | variables            | data                                         |
      | mutation($c: ClaimInput!) { declareClaim(claim: $c) { number } } | {"c":{"amount":1}} | {"declareClaim":{"number":"CLM-2026-0002"}} |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then la revue dit « request.body.variables.claim.policyNumber » hors du contrat, et rien d'autre

  @AC-03 @edge-case
  Scenario: S19_Une valeur masquée laisse la requête et la réponse sous la forme de GraphQL
    When le service « claims-graph » reçoit cet appel :
      | requête                                                             | variables | data                                                 |
      | query($n: String) { claim(number: $n) { number policy { holder } } } | {"n":"1"} | {"claim":{"number":"1","policy":{"holder":"***"}}} |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then la revue demande de compléter « response.body.data.claim.policy.holder »
    And l'exemple « traffic-1 » de « claim » envoie « query claim($number: String) { claim(number: $number) { number policy { holder } } } » avec {"number":"1"}
    And il répond 200 et {"data":{"claim":{"number":"1","policy":{"holder":"***"}}}}
