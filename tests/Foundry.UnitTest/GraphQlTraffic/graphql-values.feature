@graphql-traffic
Feature: Résoudre les valeurs masquées et changeantes d'une API GraphQL

  Le trafic contient des valeurs masquées par l'émetteur, et des dates qui changent à chaque appel. Elles suivent les
  règles de REST : une valeur masquée est remplacée par le dictionnaire de l'équipe ou signalée, une valeur qui change
  devient une expression que Microcks calcule. Un argument n'est jamais une expression : le mock choisit l'exemple avec.

  Background:
    Given l'API GraphQL « claims-graph 1.0.0 » de claims-team, importée dans Microcks

  @AC-01 @happy-path
  Scenario: S58_Une valeur masquée de la réponse, d'un argument ou d'un objet envoyé vient du dictionnaire
    Given claims-team a la graine 4211
    And le dictionnaire « claims.csv » de claims-team donne « Ines Morel » pour « holder »
    And le dictionnaire « policies.csv » de claims-team donne « POL-7 » pour « policyNumber »
    When le service « claims-graph » reçoit ces appels :
      | requête                                                                                      | variables | data                                                            |
      | { receipt(holder: "***") { holder claim { policy { holder } } } }                            | {}        | {"receipt":{"holder":"***","claim":{"policy":{"holder":"***"}}}} |
      | mutation { declareClaim(claim: {policyNumber: "[masked]", amount: 12}) { number } }          | {}        | {"declareClaim":{"number":"CLM-1"}}                             |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then l'exemple « traffic-1 » de « receipt » envoie « query receipt($holder: String) { receipt(holder: $holder) { holder claim { policy { holder } } } } » avec {"holder":"Ines Morel"}
    And il répond 200 et {"data":{"receipt":{"holder":"Ines Morel","claim":{"policy":{"holder":"Ines Morel"}}}}}
    And l'exemple « traffic-1 » de « declareClaim » envoie « mutation declareClaim($claim: ClaimInput!) { declareClaim(claim: $claim) { number } } » avec {"claim":{"policyNumber":"POL-7","amount":12}}
    And aucune valeur n'est à compléter
    And les valeurs remplacées sont :
      | valeur                                         | origine                 |
      | request.body.variables.holder                  | dictionary claims.csv   |
      | response.body.data.receipt.holder              | dictionary claims.csv   |
      | response.body.data.receipt.claim.policy.holder | dictionary claims.csv   |
      | request.body.variables.claim.policyNumber      | dictionary policies.csv |

  @AC-01 @edge-case
  Scenario Outline: S59_Une valeur masquée que rien ne remplace est gardée, et signalée à compléter
    Given claims-team a la graine 4211
    When le service « claims-graph » reçoit cet appel :
      | requête     | variables | data   |
      | { <appel> } | {}        | <data> |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then l'exemple « traffic-1 » répond 200 et {"data":<data>}
    And la revue demande de compléter « <valeur> »
    And la proposition ne dit rien de plus

    Examples:
      | appel                             | data                              | valeur                              |
      | receipt(id: "1") { reason }       | {"receipt":{"reason":"[masked]"}} | response.body.data.receipt.reason   |
      | receipt(holder: "***") { id }     | {"receipt":{"id":"1"}}            | request.body.variables.holder       |
      | tagged(claim: {policyNumber: "***"}) | {"tagged":1}                   | request.body.variables.claim.policyNumber |

  @AC-01 @edge-case
  Scenario: S60_Sans graine, la valeur masquée est gardée et la proposition dit qu'il en manque une
    Given claims-team n'a pas de graine
    When le service « claims-graph » reçoit cet appel :
      | requête                          | variables | data                         |
      | { receipt(id: "1") { holder } } | {}        | {"receipt":{"holder":"***"}} |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then l'exemple « traffic-1 » répond 200 et {"data":{"receipt":{"holder":"***"}}}
    And la revue demande de compléter « response.body.data.receipt.holder »
    And la proposition dit « MaskedValuesWithoutSeed »

  @AC-01 @edge-case
  Scenario: S61_Deux arguments masqués remplacés par la même valeur ne donnent qu'un exemple, et la revue le dit
    Given claims-team a la graine 4211
    And le dictionnaire « numbers.csv » de claims-team donne « CLM-7 » pour « number »
    When le service « claims-graph » reçoit ces appels :
      | requête                                         | variables | data                            |
      | { claim(number: "***") { status amount } }      | {}        | {"claim":{"status":"DECLARED","amount":1}} |
      | { claim(number: "[masked]") { status } }        | {}        | {"claim":{"status":"DECIDED"}}  |
      | { claim(number: "CLM-8") { status policy { number } } } | {} | {"claim":{"status":"DECIDED","policy":{"number":"P"}}} |
      | { receipt(id: "1") { id } }                     | {}        | {"receipt":{"id":"1"}}          |
      | mutation { claim(number: "CLM-7") { number } }  | {}        | {"claim":{"number":"CLM-7"}}    |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then ces candidats sont proposés :
      | opération     | candidat  | technique | appels |
      | QUERY claim   | traffic-1 | traffic   | 1      |
      | QUERY claim   | traffic-2 | traffic   | 2      |
      | QUERY receipt | traffic-1 | traffic   | 1      |
    And la revue dit qu'il manque l'exemple de MUTATION claim, de mêmes arguments qu'un autre
    And les contrôles de la livraison ne trouvent rien

  @AC-01 @edge-case
  Scenario: S66_Plusieurs exemples écartés d'une même opération ne sont dits qu'une fois
    Given claims-team a la graine 4211
    And le dictionnaire « numbers.csv » de claims-team donne « CLM-7 » pour « number »
    When le service « claims-graph » répond à ces appels :
      | requête                                  | statut | réponse                                                                            |
      | { claim(number: "***") { number } }      | 200    | {"data":{"claim":{"number":"CLM-7"}}}                                              |
      | { claim(number: "[masked]") { number } } | 200    | {"data":{"claim":null},"errors":[{"message":"Non","extensions":{"code":"A"}}]} |
      | { claim(number: "[hidden]") { number } } | 200    | {"data":{"claim":null},"errors":[{"message":"Non","extensions":{"code":"B"}}]} |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then l'exemple « traffic-1 » répond 200 et {"data":{"claim":{"number":"CLM-7"}}}
    And la revue dit qu'il manque l'exemple de QUERY claim, de mêmes arguments qu'un autre

  @AC-02 @happy-path
  Scenario Outline: S62_Un champ qui change à chaque appel devient l'expression de Microcks
    When le service « claims-graph » reçoit ces appels :
      | requête         | variables | data          |
      | { <demandé> }   | {}        | {<premier>}   |
      | { <demandé> }   | {}        | {<second>}    |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then l'exemple « traffic-1 » répond 200 et {"data":{<exemple>}}
    And ces valeurs ont une origine :
      | valeur                       | origine             |
      | response.body.data.<valeur>  | microcks expression |
    And les contrôles de la livraison ne trouvent rien

    Examples:
      | demandé               | premier                                                     | second                                                      | exemple                                                     | valeur            |
      | receipt { printedAt } | "receipt":{"printedAt":"2026-12-04T09:30:00Z"}              | "receipt":{"printedAt":"2026-12-05T10:31:00Z"}              | "receipt":{"printedAt":"{{ now(yyyy-MM-dd'T'HH:mm:ssXXX) }}"} | receipt.printedAt |
      | receipt { day }       | "receipt":{"day":"2026-12-04"}                              | "receipt":{"day":"2026-12-05"}                              | "receipt":{"day":"{{ now(yyyy-MM-dd) }}"}                   | receipt.day       |
      | receipt { id }        | "receipt":{"id":"3f6c2a9e-1b7d-4c2e-9a41-0d5b8e7f1c23"}     | "receipt":{"id":"8ab99dbf-c8d8-4ff0-aa9e-18b0259449b7"}     | "receipt":{"id":"{{ uuid() }}"}                             | receipt.id        |
      | receipt { token }     | "receipt":{"token":"kDJV4s1VsqNfR7YKvn5e1rko"}              | "receipt":{"token":"aDJV4s1VsqNfR7YKvn5e1rkp"}              | "receipt":{"token":"{{ randomString(24) }}"}                | receipt.token     |
      | printedAt             | "printedAt":"2026-12-04T09:30:00Z"                          | "printedAt":"2026-12-05T10:31:00Z"                          | "printedAt":"{{ now(yyyy-MM-dd'T'HH:mm:ssXXX) }}"           | printedAt         |

  @AC-02 @edge-case
  Scenario: S63_Un argument qui change reste comme observé, et la valeur qui le reprend aussi
    When le service « claims-graph » reçoit ces appels :
      | requête                                                                  | variables | data                                                                                            |
      | { receipt(id: "3f6c2a9e-1b7d-4c2e-9a41-0d5b8e7f1c23") { id printedAt } } | {}        | {"receipt":{"id":"3f6c2a9e-1b7d-4c2e-9a41-0d5b8e7f1c23","printedAt":"2026-12-04T09:30:00Z"}} |
      | { receipt(id: "8ab99dbf-c8d8-4ff0-aa9e-18b0259449b7") { id printedAt } } | {}        | {"receipt":{"id":"8ab99dbf-c8d8-4ff0-aa9e-18b0259449b7","printedAt":"2026-12-05T10:31:00Z"}} |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then l'exemple « traffic-1 » de « receipt » envoie « query receipt($id: ID) { receipt(id: $id) { id printedAt } } » avec {"id":"3f6c2a9e-1b7d-4c2e-9a41-0d5b8e7f1c23"}
    And il répond 200 et {"data":{"receipt":{"id":"3f6c2a9e-1b7d-4c2e-9a41-0d5b8e7f1c23","printedAt":"{{ now(yyyy-MM-dd'T'HH:mm:ssXXX) }}"}}}

  @AC-02 @edge-case
  Scenario: S64_Un champ n'est comparé qu'entre les appels qui le demandent
    When le service « claims-graph » reçoit ces appels :
      | requête                         | variables | data                                                                 |
      | { receipt { printedAt day id } } | {}       | {"receipt":{"printedAt":"2026-12-04T09:30:00Z","day":"2026-12-04","id":"A"}} |
      | { receipt { day id } }          | {}        | {"receipt":{"day":"2026-12-05","id":"A"}}                            |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then l'exemple « traffic-1 » répond 200 et {"data":{"receipt":{"printedAt":"2026-12-04T09:30:00Z","day":"{{ now(yyyy-MM-dd) }}","id":"A"}}}

  @AC-03 @edge-case
  Scenario Outline: S65_Une expression observée est signalée, et la livraison la bloque
    When le service « claims-graph » répond à ces appels :
      | requête                | statut | réponse |
      | { receipt { reason } } | 200    | <reçu>  |
    And Karim ouvre les candidats de « claims-graph 1.0.0 »
    Then la revue dit « <valeur> » écrit comme une expression que Foundry n'a pas écrite
    And les contrôles de la livraison trouvent « response »

    Examples:
      | reçu                                                                                       | valeur                                  |
      | {"data":{"receipt":{"reason":"Bonjour {{ client }}"}}}                                     | response.body.data.receipt.reason       |
      | {"data":{"receipt":null},"errors":[{"message":"Refusé à {{ now() }}"}]}                    | response.body.errors[0].message         |
      | {"data":{"receipt":null},"errors":[{"message":"Non","extensions":{"code":"{{ uuid() }}"}}]} | response.body.errors[0].extensions.code |
