@graphql-traffic
Feature: Garder un seul exemple par cas observé d'une API GraphQL

  Cent lectures du même dossier n'apprennent pas plus qu'une, et le mock ne garde qu'une réponse par jeu d'arguments.
  Karim relit quelques exemples utiles, tous servis par le mock (PRD E2.3, E2.16, E1.11).

  Background:
    Given l'API GraphQL « claims-graph 1.0.0 » de claims-team, importée dans Microcks

  @AC-01 @happy-path
  Scenario: S34_120 appels de trois sortes donnent trois exemples
    When le service « claims-graph » reçoit ces appels, chacun plusieurs fois :
      | fois | requête                                                   | variables     | data                                         |
      | 80   | query($n: String) { claim(number: $n) { number status } } | {"n":"CLM-1"} | {"claim":{"number":"CLM-1","status":"DECIDED"}}  |
      | 39   | query($n: String) { claim(number: $n) { number status } } | {"n":"CLM-2"} | {"claim":{"number":"CLM-2","status":"DECLARED"}} |
      | 1    | query($n: String) { claim(number: $n) { number status } } | {"n":"CLM-9"} | {"claim":null}                               |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then ces candidats sont proposés :
      | opération   | candidat  | technique | appels |
      | QUERY claim | traffic-1 | traffic   | 80     |
      | QUERY claim | traffic-2 | traffic   | 39     |
      | QUERY claim | traffic-3 | traffic   | 1      |

  @AC-02 @happy-path
  Scenario Outline: S35_Demander moins de champs n'est pas un autre cas, l'appel le plus complet donne l'exemple
    When le service « claims-graph » reçoit ces appels :
      | requête    | variables | data       |
      | <première> | {}        | <réponse1> |
      | <seconde>  | {}        | <réponse2> |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then ces candidats sont proposés :
      | opération   | candidat  | technique | appels |
      | QUERY claim | traffic-1 | traffic   | 2      |
    And l'exemple « traffic-1 » de « claim » envoie « query claim($number: String) { claim(number: $number) <demandé> } » avec {"number":"<retenu>"}

    Examples:
      | première                                                            | réponse1                                                            | seconde                                                             | réponse2                                                            | demandé                                | retenu |
      | { claim(number: "1") { number } }                                   | {"claim":{"number":"1"}}                                            | { claim(number: "2") { number status policy { holder } } }          | {"claim":{"number":"2","status":"DECIDED","policy":{"holder":"A"}}} | { number status policy { holder } }    | 2      |
      | { claim(number: "2") { number status policy { holder } } }          | {"claim":{"number":"2","status":"DECIDED","policy":{"holder":"A"}}} | { claim(number: "1") { number } }                                   | {"claim":{"number":"1"}}                                            | { number status policy { holder } }    | 2      |
      | { claim(number: "1") { number status } }                            | {"claim":{"number":"1","status":"DECIDED"}}                         | { claim(number: "2") { number amount } }                            | {"claim":{"number":"2","amount":3}}                                 | { number status }                      | 1      |
      | { claim(number: "1") { number status } }                            | {"claim":{"number":"1","status":"DECIDED"}}                         | { claim(number: "2") { ...F } } fragment F on Claim { a: number b: number __typename } | {"claim":{"a":"2","b":"2","__typename":"Claim"}} | { number status }                      | 1      |
      | { claim(number: "1") { number status } }                            | {"claim":{"number":"1","status":"DECIDED"}}                         | { claim(number: "2") { number photo(size: 1) } }                    | {"claim":{"number":"2","photo":"p"}}                                | { number status }                      | 1      |
      | { claim(number: "1") { number owner { __typename name } } }         | {"claim":{"number":"1","owner":{"__typename":"Person","name":"A"}}} | { claim(number: "2") { owner { __typename } } }                     | {"claim":{"owner":{"__typename":"Person"}}}                         | { number owner { __typename ...Person_1 } } } fragment Person_1 on Person { name | 1      |

  @AC-02 @edge-case
  Scenario Outline: S36_Une réponse d'une autre sorte est un autre cas
    When le service « claims-graph » reçoit ces appels :
      | requête                                                          | variables | data                 |
      | { claim(number: "1") { number policy { holder } owner { __typename name } } } | {}        | {"claim":<première>} |
      | { claim(number: "2") { number policy { holder } owner { __typename name } } } | {}        | {"claim":<seconde>}  |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then ces candidats sont proposés :
      | opération   | candidat  | technique | appels |
      | QUERY claim | traffic-1 | traffic   | 1      |
      | QUERY claim | traffic-2 | traffic   | 1      |

    Examples:
      | première                                                                                        | seconde                                                                                          |
      | {"number":"1","policy":{"holder":"A"},"owner":{"__typename":"Person","name":"A"}}               | {"number":"2","policy":null,"owner":{"__typename":"Person","name":"A"}}                          |
      | {"number":"1","policy":{"holder":"A"},"owner":{"__typename":"Person","name":"A"}}               | {"number":"2","policy":{"holder":"A"},"owner":{"__typename":"Company","name":"A"}}               |

  @AC-03 @edge-case
  Scenario: S37_Le cas dont les arguments sont déjà pris donne un autre appel observé
    When le service « claims-graph » reçoit ces appels :
      | requête                                    | variables | data                                             |
      | { claim(number: "CLM-1") { number status } } | {}        | {"claim":{"number":"CLM-1","status":"DECLARED"}} |
      | { claim(number: "CLM-1") { number status } } | {}        | {"claim":{"number":"CLM-1","status":"DECIDED"}}  |
      | { claim(number: "CLM-2") { number status } } | {}        | {"claim":{"number":"CLM-2","status":"DECIDED"}}  |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then ces candidats sont proposés :
      | opération   | candidat  | technique | appels |
      | QUERY claim | traffic-1 | traffic   | 1      |
      | QUERY claim | traffic-2 | traffic   | 2      |
    And l'exemple « traffic-2 » de « claim » envoie « query claim($number: String) { claim(number: $number) { number status } } » avec {"number":"CLM-2"}
    And il répond 200 et {"data":{"claim":{"number":"CLM-2","status":"DECIDED"}}}
    And « claims-graph 1.0.0 » n'écarte aucun appel

  @AC-03 @edge-case
  Scenario Outline: S38_Le cas qui n'a pas d'autres arguments est écarté, et ses appels sont comptés
    When le service « claims-graph » reçoit ces appels, chacun plusieurs fois :
      | fois | requête    | variables | data                                           |
      | 1    | <première> | {}        | {"<nom>":{"number":"1","status":"DECLARED"}}   |
      | 3    | <seconde>  | {}        | {"<nom>":{"number":"1","status":"DECIDED"}}    |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then ces candidats sont proposés :
      | opération   | candidat  | technique | appels |
      | QUERY <nom> | traffic-1 | traffic   | 1      |
    And « claims-graph 1.0.0 » écarte 3 appels, de mêmes arguments qu'un autre exemple

    Examples:
      | nom      | première                                             | seconde                                                |
      | claim    | { claim(number: "1") { number status } }             | { claim(number: "1") { number status } }               |
      | claim    | { claim { number status } }                          | { claim { number status } }                            |
      | byAmount | { byAmount(amount: 1, text: "a") { number status } } | { byAmount(text: "a", amount: 1.0) { number status } } |

  @AC-03 @edge-case
  Scenario: S39_Une requête et une modification du même nom ne prennent pas les mêmes arguments
    When le service « claims-graph » reçoit ces appels :
      | requête                                            | variables | data                     |
      | query { claim(number: "1") { number } }            | {}        | {"claim":{"number":"1"}} |
      | mutation { claim(number: "1") { number } }         | {}        | {"claim":{"number":"1"}} |
      | mutation { claim(number: "2") { number } }         | {}        | {"claim":{"number":"2"}} |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then ces candidats sont proposés :
      | opération      | candidat  | technique | appels |
      | QUERY claim    | traffic-1 | traffic   | 1      |
      | MUTATION claim | traffic-2 | traffic   | 2      |
    And l'exemple « traffic-2 » de « claim » envoie « mutation claim($number: String) { claim(number: $number) { number } } » avec {"number":"2"}

  @AC-04 @happy-path
  Scenario Outline: S40_La revue dit les champs que l'appel retenu n'a pas demandés, sans bloquer la livraison
    When le service « claims-graph » reçoit cet appel :
      | requête   | variables | data   |
      | <requête> | {}        | <reçu> |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then la revue dit que ces champs n'ont pas été demandés : <champs>
    And aucune valeur n'est dite hors du contrat
    And les contrôles de la livraison ne trouvent rien

    Examples:
      | requête                                                       | reçu                                                                | champs                                                        |
      | { claim { number policy { number } } }                        | {"claim":{"number":"1","policy":{"number":"P"}}}                    | status, amount, policy.holder, photo, owner                   |
      | { claim { number status amount policy { number holder } photo owner { __typename name } } } | {"claim":{"number":"1","status":"DECIDED","amount":1,"policy":{"number":"P","holder":"A"},"photo":"p","owner":{"__typename":"Person","name":"A"}}} | aucun |
      | { claim { amount policy { number } } }                        | {"claim":{"amount":1,"policy":null}}                                | number, status, policy.holder, photo, owner                   |
      | { openClaims }                                                | {"openClaims":3}                                                    | aucun                                                         |
      | { party { __typename } }                                      | {"party":{"__typename":"Person"}}                                   | aucun                                                         |

  @AC-04 @error-path
  Scenario: S41_Un champ demandé que la réponse ne donne pas reste signalé par les contrôles
    When le service « claims-graph » reçoit cet appel :
      | requête                     | variables | data                     |
      | { claim { number status } } | {}        | {"claim":{"number":"1"}} |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then les contrôles de la livraison trouvent « data.claim.status »

  @AC-05 @happy-path
  Scenario Outline: S42_La revue dit quand le mock rend toujours le premier exemple
    When le service « claims-graph » reçoit ces appels :
      | requête    | variables | data       |
      | <première> | {}        | <réponse1> |
      | <seconde>  | {}        | <réponse2> |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then la revue annonce le premier exemple toujours rendu pour <annonce>

    Examples:
      | première                               | réponse1                                        | seconde                               | réponse2                                       | annonce         |
      | { tagged(status: DECIDED) }            | {"tagged":1}                                    | { tagged(status: DECLARED) }          | {"tagged":1}                                   | QUERY tagged    |
      | { tagged(status: DECIDED) }            | {"tagged":1}                                    | { tagged(status: DECIDED) }           | {"tagged":1}                                   | aucune opération |
      | { claim(number: "1") { status } }      | {"claim":{"status":"DECIDED"}}                  | { claim(number: "2") { status } }     | {"claim":{"status":"DECLARED"}}                | aucune opération |

  @AC-06 @edge-case
  Scenario: S43_Une valeur que le schéma n'admet pas forme un cas à part
    When le service « claims-graph » reçoit ces appels :
      | requête                                      | variables | data                                            |
      | { claim(number: "1") { status } }            | {}        | {"claim":{"status":"DECIDED"}}                  |
      | { claim(number: "2") { status } }            | {}        | {"claim":{"status":"LOST"}}                     |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then ces candidats sont proposés :
      | opération   | candidat  | technique | appels |
      | QUERY claim | traffic-1 | traffic   | 1      |
      | QUERY claim | traffic-2 | traffic   | 1      |

  @AC-06 @edge-case
  Scenario Outline: S45_Une valeur que le schéma n'admet pas n'est jamais prise pour un champ que l'autre appel n'a pas demandé
    When le service « claims-graph » reçoit ces appels :
      | requête    | variables | data                |
      | <première> | {}        | {"claim":<réponse1>} |
      | <seconde>  | {}        | {"claim":<réponse2>} |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then ces candidats sont proposés :
      | opération   | candidat  | technique | appels |
      | QUERY claim | traffic-1 | traffic   | 1      |
      | QUERY claim | traffic-2 | traffic   | 1      |

    Examples:
      | première                                | réponse1                     | seconde                          | réponse2            |
      | { claim(number: "1") { number amount } } | {"number":"1","amount":1}    | { claim(number: "2") { status } } | {"status":"LOST"}   |
      | { claim(number: "1") { number status } } | {"number":"1","status":"LOST"} | { claim(number: "2") { number } } | {"number":"2"}      |

  @AC-01 @edge-case
  Scenario: S46_Deux appels qui diffèrent sur un champ que le premier du cas n'a pas demandé sont de deux cas
    When le service « claims-graph » reçoit ces appels :
      | requête                                   | variables | data                                    |
      | { claim(number: "1") { number amount } }  | {}        | {"claim":{"number":"1","amount":1}}     |
      | { claim(number: "2") { status } }         | {}        | {"claim":{"status":"DECIDED"}}          |
      | { claim(number: "3") { status } }         | {}        | {"claim":{"status":"DECLARED"}}         |
      | { claim(number: "4") { status } }         | {}        | {"claim":{"status":"DECIDED"}}          |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then ces candidats sont proposés :
      | opération   | candidat  | technique | appels |
      | QUERY claim | traffic-1 | traffic   | 3      |
      | QUERY claim | traffic-2 | traffic   | 1      |

  @AC-01 @edge-case
  Scenario: S47_Un type que l'exemple généré ne décrit pas n'est pas une valeur hors du schéma
    When le service « claims-graph » reçoit ces appels :
      | requête                                                 | variables | data                                                             |
      | { claim(number: "1") { number owner { __typename } } }  | {}        | {"claim":{"number":"1","owner":{"__typename":"Company"}}}        |
      | { claim(number: "2") { number } }                       | {}        | {"claim":{"number":"2"}}                                         |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then ces candidats sont proposés :
      | opération   | candidat  | technique | appels |
      | QUERY claim | traffic-1 | traffic   | 2      |

  @AC-01 @edge-case
  Scenario: S44_Une valeur qui change est suivie même quand certains appels ne la demandent pas
    When le service « claims-graph » reçoit ces appels :
      | requête                                          | variables | data                                          |
      | { claim(number: "1") { number photo } }          | {}        | {"claim":{"number":"1","photo":"8f14e45f-ceea-467f-a0e6-1f3a5b7c9d10"}} |
      | { claim(number: "2") { number } }                | {}        | {"claim":{"number":"2"}}                      |
      | { claim(number: "3") { number photo } }          | {}        | {"claim":{"number":"3","photo":"45c48cce-2e2d-4fbb-9a2c-7d1e0f3b5a21"}} |
      | { claim(number: "4") { photo } }                 | {}        | {"claim":{"photo":"d3d94468-02a4-4259-b55d-38e6d163e820"}} |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then ces candidats sont proposés :
      | opération   | candidat  | technique | appels |
      | QUERY claim | traffic-1 | traffic   | 4      |
    And l'exemple « traffic-1 » de « claim » envoie « query claim($number: String) { claim(number: $number) { number photo } } » avec {"number":"1"}
    And il répond 200 et {"data":{"claim":{"number":"1","photo":"{{ uuid() }}"}}}
