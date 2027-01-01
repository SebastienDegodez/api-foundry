@graphql-traffic
Feature: Dire quels appels GraphQL n'ont pas été lus, et pourquoi

  Un appel qui ne donne aucun exemple ne doit pas disparaître en silence. Karim voit combien d'appels n'ont pas été lus
  et la raison, pour corriger ce que son service envoie. Ni la requête, ni le message du lecteur ne sont montrés.

  Background:
    Given l'API GraphQL « claims-graph 1.0.0 » de claims-team, importée dans Microcks

  @AC-01 @AC-02 @error-path
  Scenario Outline: S67_Un appel non lu est compté sous sa raison, et son API est listée sans candidat
    When le service « claims-graph » reçoit le corps <envoyé> et répond <statut> et <reçu>
    Then « claims-graph 1.0.0 » a 0 candidat et ces appels non lus :
      | raison   | appels |
      | <raison> | 1      |

    Examples:
      | envoyé | statut | reçu | raison |
      | aucun | 200 | {"data":{"claim":{"number":"1"}}} | no-request-body |
      | aucun | 200 | {"errors":[{"message":"m"}]} | no-request-body |
      | aucun | 200 | aucun | no-request-body |
      | {"operationName":"claim"} | 200 | {"data":{"claim":{"number":"1"}}} | query-not-sent |
      | {"variables":{}} | 200 | {"data":{"claim":{"number":"1"}}} | query-not-sent |
      | {"extensions":{"persistedQuery":{"version":1,"sha256Hash":"ab"}}} | 200 | aucun | query-not-sent |
      | [{"query":"{ claim { number } }"}] | 200 | [{"data":{"claim":{"number":"1"}}}] | batch |
      | [{"query":"{ claim { number } }"}] | 200 | aucun | batch |
      | [{"id":1},{"query":"{ claim { number } }"}] | 200 | aucun | batch |
      | [{"extensions":{"persistedQuery":{"version":1,"sha256Hash":"ab"}}}] | 200 | aucun | batch |
      | {"query":"{ claim { number } }"} | 200 | aucun | no-response-body |
      | {"query":"{ claim { number } }"} | 200 | <html> | no-response-body |
      | {"query":"{ claim { number } }"} | 200 | {"extensions":{}} | no-response-body |
      | {"query":"{ claim { number } }"} | 200 | {"data":{"other":1}} | no-response-body |
      | {"query":"{ claim { number } }"} | 500 | {"data":{"claim":{"number":"1"}}} | no-response-body |
      | {"query":"{ claim { number"} | 200 | {"data":{"claim":{"number":"1"}}} | unreadable-query |
      | {"query":"claims"} | 200 | {"errors":[{"message":"m"}]} | unreadable-query |
      | {"query":12} | 200 | {"data":{"claim":{"number":"1"}}} | unreadable-query |
      | { claim { number } } | 200 | {"data":{"claim":{"number":"1"}}} | unreadable-query |
      | {"query":"{ claim { ...F } }"} | 200 | {"data":{"claim":{"number":"1"}}} | unreadable-query |
      | {"query":"query A { openClaims }","operationName":"B"} | 200 | {"data":{"openClaims":1}} | unreadable-query |
      | {"query":"subscription { claimDecided { number } }"} | 200 | {"data":{"claimDecided":{"number":"1"}}} | subscription |
      | {"query":"{ unknown { number } }"} | 200 | {"data":{"unknown":{"number":"1"}}} | outside-schema |
      | {"query":"{ claim(unknown: 1) { number } }"} | 200 | {"data":{"claim":{"number":"1"}}} | outside-schema |
      | {"query":"{ claim { oldField } }"} | 200 | {"data":{"claim":{"oldField":"1"}}} | outside-schema |
      | {"query":"{ openClaims unknown }"} | 200 | {"data":{"openClaims":1}} | outside-schema |
      | {"query":"{ party { name } }"} | 200 | {"data":{"party":{"name":"Ana"}}} | unknown-type |
      | {"query":"{ party { name } claims { number } }"} | 200 | {"data":{"party":{"name":"Ana"}}} | no-response-body |
      | {"query":"{ claim { ...F } } fragment F on Claim { number ...F }"} | 200 | {"data":{"claim":{"number":"1"}}} | too-large |
      | {"query":"{ claim { number } }"} | 200 | un corps trop imbriqué | too-large |
      | {"query":"{ claim { number } }"} | 200 | {"data":{"claim":{"nu | too-large |
      | {"query":"{ auditor { name } }"} | 200 | {"data":{"auditor":{"name":"Ana"}}} | too-large |

  @AC-04 @edge-case
  Scenario Outline: S68_Ce qui n'interroge pas l'API n'est pas un défaut
    When le service « claims-graph » reçoit le corps <envoyé> et répond 200 et <reçu>
    Then « claims-graph 1.0.0 » n'est pas listée

    Examples:
      | envoyé | reçu |
      | {"query":"{ __schema { types { name } } }"} | {"data":{"__schema":{}}} |
      | {"query":"{ __typename }"} | {"data":{"__typename":"Query"}} |
      | {"query":"{ __type(name: \"Claim\") { name } }"} | {"data":{"__type":null}} |
      | {"query":"{ claim { number @skip(if: true) } }"} | {"data":{"claim":{}}} |
      | {"query":"shoes"} | {"results":[]} |
      | {"query":{"match_all":{}}} | {"hits":{"total":1}} |
      | {"variables":{}} | {"ok":true} |
      | {"query":"shoes"} | aucun |
      | {"name":"x"} | {"data":{}} |
      | aucun | {"status":"UP"} |
      | <xml/> | {"ok":true} |
      | [1] | {"data":{}} |
      | [{"name":"x"}] | {"data":{}} |

  @AC-04 @edge-case
  Scenario: S69_Une lecture n'est comptée que si elle interroge en GraphQL
    When le service « claims-graph » reçoit une lecture « GET /health »
    And le service « claims-graph » reçoit la lecture « GET /search?query=shoes » et répond {"results":[]}
    And le service « claims-graph » reçoit « DELETE /claims/1 » sans rien répondre
    And le service « claims-graph » reçoit la lecture « GET /graphql?extensions=%7B%7D » et répond {"data":{"claim":{"number":"1"}}}
    And le service « claims-graph » reçoit la lecture « GET /graphql?query=%7Bclaim%7Bnumber%7D%7D&variables=%7B » et répond {"data":{"claim":{"number":"1"}}}
    Then « claims-graph 1.0.0 » a 0 candidat et ces appels non lus :
      | raison           | appels |
      | query-not-sent   | 1      |
      | unreadable-query | 1      |

  @AC-01 @happy-path
  Scenario: S70_Les raisons sont comptées à côté des candidats, la plus fréquente d'abord
    When le service « claims-graph » reçoit le corps aucun et répond 200 et {"data":{"claim":{"number":"1"}}}
    And le service « claims-graph » reçoit le corps {"query":"{ party { name } }"} et répond 200 et {"data":{"party":{"name":"Ana"}}}
    And le service « claims-graph » reçoit le corps {"query":"{ party { name } }"} et répond 200 et {"data":{"party":{"name":"Bob"}}}
    And le service « claims-graph » reçoit le corps {"query":"{ claim { number } party { name } }"} et répond 200 et {"data":{"claim":{"number":"1"},"party":{"name":"Ana"}}}
    Then « claims-graph 1.0.0 » a 1 candidat et ces appels non lus :
      | raison          | appels |
      | unknown-type    | 2      |
      | no-request-body | 1      |

  @AC-01 @edge-case
  Scenario: S74_À nombre égal, les raisons suivent toujours le même ordre
    When le service « claims-graph » reçoit le corps {"query":"{ party { name } }"} et répond 200 et {"data":{"party":{"name":"Ana"}}}
    And le service « claims-graph » reçoit le corps aucun et répond 200 et {"data":{"claim":{"number":"1"}}}
    And le service « claims-graph » reçoit le corps [{"query":"{ claim { number } }"}] et répond 200 et aucun
    Then « claims-graph 1.0.0 » a 0 candidat et ces appels non lus :
      | raison          | appels |
      | no-request-body | 1      |
      | batch           | 1      |
      | unknown-type    | 1      |

  @AC-02 @edge-case
  Scenario: S75_Un champ dont tout est écarté n'empêche pas de lire les autres
    When le service « claims-graph » reçoit le corps {"query":"{ claim { number @skip(if: true) } openClaims }"} et répond 200 et {"data":{"claim":{},"openClaims":2}}
    Then « claims-graph 1.0.0 » a 1 candidat et ces appels non lus :
      | raison | appels |

  @AC-05 @error-path
  Scenario: S71_Une requête hostile est comptée, et les autres appels sont lus
    When le service « claims-graph » reçoit une requête de 100001 caractères
    And le service « claims-graph » reçoit une requête imbriquée 20000 fois
    And le service « claims-graph » reçoit une réponse de 2000 objets à une requête de 999 champs
    And le service « claims-graph » reçoit un appel de « claim »
    Then « claims-graph 1.0.0 » a 1 candidat et ces appels non lus :
      | raison           | appels |
      | too-large        | 2      |
      | unreadable-query | 1      |

  @AC-02 @error-path
  Scenario: S72_Une API sans candidat ne s'ouvre pas
    When le service « claims-graph » reçoit le corps aucun et répond 200 et {"data":{"claim":{"number":"1"}}}
    Then l'ouverture de « claims-graph 1.0.0 » est refusée, faute de candidat

  @AC-01 @edge-case
  Scenario: S73_Les appels d'une API d'une autre équipe ne sont pas expliqués
    Given le même schéma dans le dépôt de claims-team
    And la ligne de mappings.yaml « claims-graph » vers « claims-graph 1.0.0 »
    And l'administrateur a donné « claims-graph » à payments-team
    When le service « claims-graph » reçoit le corps aucun et répond 200 et {"data":{"claim":{"number":"1"}}}
    Then « claims-graph 1.0.0 » n'est pas listée

  @AC-01 @edge-case
  Scenario: S76_Les appels d'un flux sans API ne sont pas expliqués
    When le service « autre-service » reçoit le corps aucun et répond 200 et {"data":{"claim":{"number":"1"}}}
    Then « claims-graph 1.0.0 » n'est pas listée
