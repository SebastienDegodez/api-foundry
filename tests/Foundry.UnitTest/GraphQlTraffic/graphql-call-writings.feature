@graphql-traffic
Feature: Reconnaître un appel GraphQL quelle que soit son écriture

  Deux clients demandent la même chose avec des textes différents. Karim obtient le même exemple de l'un et de l'autre,
  écrit avec les noms du schéma (PRD E2.3, E1.11).

  Background:
    Given l'API GraphQL « claims-graph 1.0.0 » de claims-team, importée dans Microcks

  @AC-01 @happy-path
  Scenario Outline: S20_Un argument écrit, en variable ou par défaut donne le même exemple
    When le service « claims-graph » reçoit cet appel :
      | requête   | variables   | data                           |
      | <requête> | <variables> | {"claim":{"number":"CLM-1"}}   |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then l'exemple « traffic-1 » de « claim » envoie « query claim($number: String) { claim(number: $number) { number } } » avec {"number":"CLM-1"}
    And il répond 200 et {"data":{"claim":{"number":"CLM-1"}}}

    Examples:
      | requête                                                       | variables           |
      | query($n: String) { claim(number: $n) { number } }            | {"n":"CLM-1"}       |
      | { claim(number: "CLM-1") { number } }                         | {}                  |
      | query($n: String = "CLM-1") { claim(number: $n) { number } }  | {}                  |
      | query($n: String = "CLM-9") { claim(number: $n) { number } }  | {"n":"CLM-1"}       |
      | { claim(number: """CLM-1""") { number } }                     | null                |

  @AC-01 @edge-case
  Scenario Outline: S21_Chaque sorte de valeur écrite est lue comme sa variable le serait
    When le service « claims-graph » reçoit cet appel :
      | requête   | variables   | data          |
      | <requête> | <variables> | {"tagged":3}  |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then l'exemple « traffic-1 » de « tagged » envoie « <envoyé> » avec <arguments>

    Examples:
      | requête                                                              | variables         | envoyé                                                                       | arguments                                        |
      | { tagged(status: DECIDED) }                                          | {}                | query tagged($status: ClaimStatus) { tagged(status: $status) }               | {"status":"DECIDED"}                             |
      | { tagged(tags: ["a \"é\"", "b"]) }                                   | {}                | query tagged($tags: [String!]) { tagged(tags: $tags) }                       | {"tags":["a \"é\"","b"]}                         |
      | { tagged(claim: {policyNumber: "P", amount: -1.5}) }                 | {}                | query tagged($claim: ClaimInput) { tagged(claim: $claim) }                   | {"claim":{"policyNumber":"P","amount":-1.5}}     |
      | { tagged(claim: null) }                                              | {}                | query tagged($claim: ClaimInput) { tagged(claim: $claim) }                   | {"claim":null}                                   |
      | query($p: String!, $a: Float) { tagged(claim: {policyNumber: $p, amount: $a}) } | {"p":"P"} | query tagged($claim: ClaimInput) { tagged(claim: $claim) }                | {"claim":{"policyNumber":"P"}}                   |
      | query($t: String) { tagged(tags: ["a", $t]) }                        | {}                | query tagged($tags: [String!]) { tagged(tags: $tags) }                       | {"tags":["a",null]}                              |
      | query($t: [String!]) { tagged(tags: $t, status: DECIDED) }           | {}                | query tagged($status: ClaimStatus) { tagged(status: $status) }               | {"status":"DECIDED"}                             |
      | { tagged(status: DECIDED, tags: ["a"]) }                             | {}                | query tagged($tags: [String!], $status: ClaimStatus) { tagged(tags: $tags, status: $status) } | {"tags":["a"],"status":"DECIDED"} |

  @AC-01 @edge-case
  Scenario Outline: S22_Un argument que l'appel ne donne pas prend la valeur par défaut du schéma
    When le service « claims-graph » reçoit cet appel :
      | requête   | variables | data                          |
      | <requête> | {}        | {"latest":[{"number":"1"}]}   |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then l'exemple « traffic-1 » de « latest » envoie « query latest($count: Int) { latest(count: $count) { number } } » avec {"count":<valeur>}

    Examples:
      | requête                                              | valeur |
      | { latest { number } }                                | 10     |
      | query($c: Int) { latest(count: $c) { number } }      | 10     |
      | { latest(count: 3) { number } }                      | 3      |

  @AC-02 @AC-03 @happy-path
  Scenario Outline: S23_L'exemple porte les noms du schéma, quels que soient les alias et les fragments
    When le service « claims-graph » reçoit cet appel :
      | requête   | variables | data   |
      | <requête> | {}        | <reçu> |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then l'exemple « traffic-1 » de « claim » envoie « query claim { claim { <demandé> } } » avec aucune variable
    And il répond 200 et {"data":{"claim":<gardé>}}
    And aucune valeur n'est dite hors du contrat

    Examples:
      | requête                                                                                             | reçu                                                         | demandé                   | gardé                                            |
      | { claim { ref: number } }                                                                           | {"claim":{"ref":"1"}}                                        | number                    | {"number":"1"}                                   |
      | { mine: claim { number } }                                                                          | {"mine":{"number":"1"}}                                      | number                    | {"number":"1"}                                   |
      | { claim { p: policy { h: holder } } }                                                               | {"claim":{"p":{"h":"Ana"}}}                                  | policy { holder }         | {"policy":{"holder":"Ana"}}                      |
      | { claim { number: amount amount: number } }                                                         | {"claim":{"number":2,"amount":"1"}}                          | amount number             | {"amount":2,"number":"1"}                        |
      | { claim { big: photo(size: 2) photo } }                                                             | {"claim":{"big":"p","photo":"q"}}                            | photo                     | {"photo":"q"}                                    |
      | { claim { number ... on Nope { x } } }                                                              | {"claim":{"number":"1"}}                                     | number                    | {"number":"1"}                                   |
      | { claim { a: number b: number } }                                                                   | {"claim":{"a":"1","b":"2"}}                                  | number                    | {"number":"1"}                                   |
      | { claim { policy { number } policy { holder } } }                                                   | {"claim":{"policy":{"number":"P","holder":"Ana"}}}           | policy { number holder }  | {"policy":{"number":"P","holder":"Ana"}}         |
      | { claim { policy { number } policy { ... on Policy { holder } } } } | {"claim":{"policy":{"number":"P","holder":"Ana"}}} | policy { number holder } | {"policy":{"number":"P","holder":"Ana"}} |
      | { claim { ...F } } fragment F on Claim { number }                                                   | {"claim":{"number":"1"}}                                     | number                    | {"number":"1"}                                   |
      | { claim { ...F } } fragment F on Claim { ...G } fragment G on Claim { policy { ...H } } fragment H on Policy { holder } | {"claim":{"policy":{"holder":"Ana"}}}    | policy { holder }         | {"policy":{"holder":"Ana"}}                      |
      | { claim { ... on Claim { number } ... { amount } } }                                                | {"claim":{"number":"1","amount":2}}                          | number amount             | {"number":"1","amount":2}                        |
      | { ...Q } fragment Q on Query { claim { number } }                                                   | {"claim":{"number":"1"}}                                     | number                    | {"number":"1"}                                   |
      | { claim { __typename number } }                                                                     | {"claim":{"__typename":"Claim","number":"1"}}                | __typename number         | {"__typename":"Claim","number":"1"}              |

  @AC-03 @happy-path
  Scenario Outline: S24_Chaque objet d'une union ou d'une interface garde son type et ses champs
    When le service « claims-graph » reçoit cet appel :
      | requête   | variables | data   |
      | <requête> | {}        | <reçu> |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then l'exemple « traffic-1 » de « <nom> » envoie « <envoyé> » avec aucune variable
    And il répond 200 et {"data":<gardé>}
    And aucune valeur n'est dite hors du contrat

    Examples:
      | nom    | requête                                                                                      | reçu                                                                                                  | envoyé                                                                                                                                   | gardé |
      | search | { search { __typename ... on Claim { ref: number } ... on Person { name } } }                 | {"search":[{"__typename":"Person","name":"Ana"},{"__typename":"Claim","ref":"1"},{"__typename":"Person","name":"Zoé"}]} | query search { search { __typename ...Person_1 ...Claim_2 } } fragment Person_1 on Person { name } fragment Claim_2 on Claim { number } | {"search":[{"__typename":"Person","name":"Ana"},{"__typename":"Claim","number":"1"},{"__typename":"Person","name":"Zoé"}]} |
      | party  | { party { kind: __typename name ... on Company { siret } } }                                 | {"party":{"kind":"Company","name":"ACME","siret":"S"}}                                                | query party { party { __typename ...Company_1 } } fragment Company_1 on Company { name siret }                                            | {"party":{"__typename":"Company","name":"ACME","siret":"S"}} |
      | party  | { party { ...P } } fragment P on Party { __typename name ... on Company { siret } }          | {"party":{"__typename":"Person","name":"Ana"}}                                                        | query party { party { __typename ...Person_1 } } fragment Person_1 on Person { name }                                                     | {"party":{"__typename":"Person","name":"Ana"}} |
      | party  | { party { ... on Person { p: __typename } ... on Company { c: __typename name } } } | {"party":{"c":"Company","name":"ACME"}} | query party { party { __typename ...Company_1 } } fragment Company_1 on Company { name } | {"party":{"__typename":"Company","name":"ACME"}} |
      | party  | { party { __typename } }                                                                     | {"party":{"__typename":"Person"}}                                                                     | query party { party { __typename } }                                                                                                    | {"party":{"__typename":"Person"}} |
      | party  | { party { __typename name } }                                                                | {"party":null}                                                                                        | query party { party { __typename } }                                                                                                    | {"party":null} |
      | claim  | { claim { number owner { __typename name } } }                                               | {"claim":{"number":"1","owner":{"__typename":"Company","name":"ACME"}}}                                | query claim { claim { number owner { __typename ...Company_1 } } } fragment Company_1 on Company { name }                                 | {"claim":{"number":"1","owner":{"__typename":"Company","name":"ACME"}}} |
      | claim  | { claim { ... on Person { name } number } }                                                  | {"claim":{"number":"1"}}                                                                              | query claim { claim { number } }                                                                                                        | {"claim":{"number":"1"}} |

  @AC-04 @happy-path
  Scenario: S25_Une requête qui appelle deux opérations compte pour un appel de chacune
    When le service « claims-graph » reçoit cet appel :
      | requête                                                                                               | variables | data                                                                                      |
      | { a: claim(number: "CLM-1") { number } b: claim(number: "CLM-2") { number } openClaims __typename }   | {}        | {"a":{"number":"CLM-1"},"b":{"number":"CLM-2"},"openClaims":2,"__typename":"Query"}       |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then ces candidats sont proposés :
      | opération        | candidat  | technique | appels |
      | QUERY claim      | traffic-1 | traffic   | 2      |
      | QUERY openClaims | traffic-1 | traffic   | 1      |
    And l'exemple « traffic-1 » de « claim » envoie « query claim($number: String) { claim(number: $number) { number } } » avec {"number":"CLM-1"}
    And il répond 200 et {"data":{"claim":{"number":"CLM-1"}}}

  @AC-05 @happy-path
  Scenario: S26_L'opération nommée par l'appel est la seule lue
    When le service « claims-graph » reçoit le corps {"operationName":"Two","query":"query One { claim { number } } query Two { openClaims }"} et répond 200 et {"data":{"openClaims":3,"claim":{"number":"1"}}}
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then ces candidats sont proposés :
      | opération        | candidat  | technique | appels |
      | QUERY openClaims | traffic-1 | traffic   | 1      |

  @AC-05 @edge-case
  Scenario: S33_Un appel qui dit ne nommer aucune opération est lu
    When le service « claims-graph » reçoit le corps {"operationName":null,"query":"{ openClaims }"} et répond 200 et {"data":{"openClaims":3}}
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then ces candidats sont proposés :
      | opération        | candidat  | technique | appels |
      | QUERY openClaims | traffic-1 | traffic   | 1      |

  @AC-05 @happy-path
  Scenario Outline: S27_Un appel par l'adresse est lu comme les autres
    When le service « claims-graph » reçoit la lecture « GET /graphql?<adresse> » et répond {"data":{"claim":{"number":"1"}}}
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then l'exemple « traffic-1 » de « claim » envoie « query claim($number: String) { claim(number: $number) { number } } » avec {"number":"CLM-1"}

    Examples:
      | adresse                                                                                                                      |
      | query=%7Bclaim(number:%22CLM-1%22)%7Bnumber%7D%7D                                                                            |
      | query=query(%24n:String)%7Bclaim(number:%24n)%7Bnumber%7D%7D&variables=%7B%22n%22:%22CLM-1%22%7D&operationName=               |
      | query=%7Bclaim(number:%22CLM-1%22)%7Bnumber%7D%7D&variables=                                                                  |
      | query=query+A(%24n:String)%7Bclaim(number:%24n)%7Bnumber%7D%7D+query+B%7BopenClaims%7D&variables=%7B%22n%22:%22CLM-1%22%7D&operationName=A |

  @AC-06 @edge-case
  Scenario Outline: S28_Un champ écarté par @skip ou @include n'est pas demandé
    When le service « claims-graph » reçoit cet appel :
      | requête                                                             | variables   | data                     |
      | query($yes: Boolean, $no: Boolean = false) { claim { number <écarté> } } | {"yes":true} | {"claim":{"number":"1"}} |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then l'exemple « traffic-1 » de « claim » envoie « query claim { claim { number } } » avec aucune variable
    And aucune valeur n'est dite hors du contrat

    Examples:
      | écarté                                          |
      | status @skip(if: true)                          |
      | status @skip(if: $yes)                          |
      | status @include(if: false)                      |
      | status @include(if: $no)                        |
      | status @include(if: true) @skip(if: true)       |
      | ... on Claim @skip(if: $yes) { status }         |
      | ... @include(if: false) { status }              |

  @AC-06 @edge-case
  Scenario: S29_Un champ gardé par @skip ou @include est demandé
    When le service « claims-graph » reçoit cet appel :
      | requête                                                                                        | variables    | data                                                   |
      | query($yes: Boolean) { claim { number @include(if: $yes) status @skip(if: false) amount @cached } } | {"yes":true} | {"claim":{"number":"1","status":"DECIDED","amount":2}} |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then l'exemple « traffic-1 » de « claim » envoie « query claim { claim { number status amount } } » avec aucune variable

  @AC-06 @edge-case
  Scenario Outline: S30_Un champ demandé avec des arguments est laissé de côté, et la revue le dit
    When le service « claims-graph » reçoit cet appel :
      | requête   | variables | data   |
      | <requête> | {}        | <reçu> |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then l'exemple « traffic-1 » de « <nom> » envoie « <envoyé> » avec <arguments>
    And il répond 200 et {"data":<gardé>}
    And la revue dit « <chemin> » laissé de côté, car demandé avec des arguments

    Examples:
      | nom    | requête                                                  | reçu                                                                | envoyé                                                                      | arguments       | gardé                                 | chemin                          |
      | claim  | { claim { number photo(size: 2) } }                      | {"claim":{"number":"1","photo":"p"}}                                | query claim { claim { number } }                                            | aucune variable | {"claim":{"number":"1"}}              | response.body.data.claim.photo  |
      | claim  | { claim { photo(size: 2) } }                             | {"claim":{"photo":"p"}}                                             | query claim { claim { __typename } }                                        | aucune variable | {"claim":{"__typename":"Claim"}}                          | response.body.data.claim.photo  |
      | latest | { latest { number photo(size: 2) } }                     | {"latest":[{"number":"1","photo":"p"},{"number":"2","photo":"q"}]}  | query latest($count: Int) { latest(count: $count) { number } }              | {"count":10}    | {"latest":[{"number":"1"},{"number":"2"}]} | response.body.data.latest.photo |

  @AC-03 @AC-05 @error-path
  Scenario Outline: S31_Un appel dont le sens reste inconnu ne donne rien, et n'empêche pas les autres
    When le service « claims-graph » reçoit le corps {"query":"<requête>"<reste>} et répond 200 et {"data":<reçu>}
    And le service « claims-graph » reçoit un appel de « claim »
    Then « claims-graph 1.0.0 » a 1 candidat, pour 1 appel

    Examples:
      | requête                                                       | reste                     | reçu                                              |
      | { party { name } }                                            |                           | {"party":{"name":"Ana"}}                          |
      | { claim { number owner { name } } }                           |                           | {"claim":{"number":"1","owner":{"name":"Ana"}}}   |
      | { search { __typename } }                                     |                           | {"search":[{"__typename":"Person"},{"name":"x"}]} |
      | { party { __typename } }                                      |                           | {"party":{"__typename":"Claim"}}                  |
      | { party { __typename } }                                      |                           | {"party":{"__typename":12}}                       |
      | { claim { number nope } }                                     |                           | {"claim":{"number":"1","nope":1}}                 |
      | { claim { policy } }                                          |                           | {"claim":{"policy":{"number":"1"}}}               |
      | { claim { number { x } } }                                    |                           | {"claim":{"number":"1"}}                          |
      | { claim { number @skip(if: true) } }                          |                           | {"claim":{}}                                      |
      | { claim { ...F } }                                            |                           | {"claim":{"number":"1"}}                          |
      | { claim { ...F } } fragment F on Claim { number ...F }        |                           | {"claim":{"number":"1"}}                          |
      | query A { openClaims } query B { openClaims }                 |                           | {"openClaims":1}                                  |
      | query A { openClaims } query B { openClaims }                 | ,"operationName":null     | {"openClaims":1}                                  |
      | query A { openClaims }                                        | ,"operationName":"B"      | {"openClaims":1}                                  |
      | subscription { claimDecided { number } }                      |                           | {"claimDecided":{"number":"1"}}                   |

  @AC-05 @error-path
  Scenario Outline: S32_Une adresse que Foundry ne sait pas lire ne donne rien, et n'empêche pas les autres
    When le service « claims-graph » reçoit la lecture « GET <adresse> » et répond {"data":{"claim":{"number":"1"}}}
    And le service « claims-graph » reçoit un appel de « claim »
    Then « claims-graph 1.0.0 » a 1 candidat, pour 1 appel

    Examples:
      | adresse                                                          |
      | /health                                                          |
      | /graphql?variables=%7B%7D                                        |
      | /graphql?query=%7Bclaim%7Bnumber%7D%7D&variables=%7B%22n%22:     |
