@contract-text
Feature: L'agent de Karim lit le texte du contrat en vigueur

  Pour proposer un changement exact, l'agent lit le texte du contrat par morceaux, tel que l'équipe l'a écrit, sans ses
  commentaires, pour les API que Karim voit déjà (PRD du portail, FR-204 et FR-205).

  Background:
    Given le catalogue de la dernière passe, vu par Karim, de checkout :
      | API           | version | équipe        | protocole | contrat importé                                         |
      | acme-payments | 2.3.0   | payments-team | REST      | openapi: 3.0.3\n# à revoir avec Paul\nreason: [A, B]  # DUPLICATE ? |
      | acme-events   | 1.0.0   | payments-team | EVENT     | asyncapi: 2.6.0\nchannel: refunds                       |
      | acme-graph    | 1.0.0   | payments-team | GRAPHQL   | type Query                                              |
      | acme-rates    | 1.0.0   | payments-team | GRPC      | syntax = "proto3";                                      |
      | acme-windows  | 1.0.0   | payments-team | REST      | openapi: 3.0.3\r\n# note\r\npaths: {}\r\n                  |
      | acme-ledger   | 1.0.0   | paiements     | REST      | openapi: 3.1.0                                          |
      | acme-stock    | 1.0.0   |               | REST      | openapi: 3.0.3                                          |
    And acme-orders, de payments-team, qui n'a qu'un contrat proposé
    And acme-ledger privée à paiements

  @walking-skeleton @happy-path
  Scenario Outline: S1_L'agent lit le contrat en vigueur sans ses commentaires, chacun marqué à sa place
    When l'agent de Karim lit le texte du contrat d'<API>
    Then il reçoit <API> <version>, lignes 1 à <dernière> sur <dernière> :
      """
      <texte>
      """

    Examples:
      | API           | version | dernière | texte                                  |
      | acme-payments | 2.3.0   | 3        | openapi: 3.0.3\n#…\nreason: [A, B]  #… |
      | acme-events   | 1.0.0   | 2        | asyncapi: 2.6.0\nchannel: refunds      |
      | acme-windows  | 1.0.0   | 3        | openapi: 3.0.3\r\n#…\r\npaths: {}\r     |

  @happy-path
  Scenario Outline: S2_L'agent va droit au passage qu'il cherche
    Given le contrat d'acme-payments a 1000 lignes, dont les lignes <lignes> contiennent « refundReason »
    When l'agent de Karim cherche « refundReason » dans le contrat d'acme-payments<depuis>
    Then il apprend que le mot est aux lignes <trouvées>
    And il reçoit les lignes <première> à <dernière> sur 1000

    Examples: le texte commence 10 lignes avant le premier passage
      | lignes   | depuis                  | trouvées | première | dernière |
      | 500, 800 |                         | 500, 800 | 490      | 889      |
      | 11       |                         | 11       | 1        | 400      |
      | 5        |                         | 5        | 1        | 400      |
      | 500, 800 | , à partir de la ligne 795 | 500, 800 | 795   | 1000     |

  @edge
  Scenario Outline: S3_L'agent lit la suite, ou une ligne qui n'existe pas
    Given le contrat d'acme-payments a 1000 lignes
    When l'agent de Karim lit le texte du contrat d'acme-payments à partir de la ligne <depuis>
    Then il reçoit les lignes <première> à <dernière> sur 1000

    Examples: 400 lignes au plus
      | depuis | première | dernière |
      | 1      | 1        | 400      |
      | 401    | 401      | 800      |
      | 601    | 601      | 1000     |
      | 602    | 602      | 1000     |
      | 1000   | 1000     | 1000     |
      | 1001   | 1000     | 1000     |

  @edge
  Scenario Outline: S4_Un mot absent du contrat se dit, et un mot d'un commentaire ne se trouve pas
    When l'agent de Karim cherche « <mot> » dans le contrat d'acme-payments
    Then il apprend que le mot n'est à aucune ligne
    And il reçoit les lignes 1 à 3 sur 3

    Examples:
      | mot    | pourquoi                          |
      | Paul   | il n'est que dans un commentaire  |
      | REASON | le contrat l'écrit en minuscules  |

  @edge
  Scenario: S5_Les 50 premières lignes qui contiennent le mot sont données
    Given le contrat d'acme-payments a 1000 lignes, dont les lignes 101 à 151 contiennent « refundReason »
    When l'agent de Karim cherche « refundReason » dans le contrat d'acme-payments
    Then il apprend que le mot est aux lignes 101 à 150

  @edge
  Scenario Outline: S6_Une réponse reste assez courte pour être lue en une fois
    Given le contrat d'acme-payments a 3 lignes de <longueur> caractères
    When l'agent de Karim lit le texte du contrat d'acme-payments
    Then il reçoit les lignes 1 à <dernière> sur 3
    And le texte reçu a <reçus> caractères

    Examples: 40 000 caractères au plus ; une première ligne trop longue est coupée
      | longueur | dernière | reçus |
      | 13332    | 3        | 39998 |
      | 13333    | 2        | 26667 |
      | 20000    | 1        | 20000 |
      | 40000    | 1        | 40000 |
      | 40001    | 1        | 40000 |

  @security
  Scenario Outline: S7_L'agent ne lit rien de plus que Karim
    When l'agent de Karim lit le texte du contrat d'<API>
    Then il lit « <refus> »

    Examples:
      | API              | refus                        |
      | acme-ledger      | ApiNotInCatalogue            |
      | acme-inexistante | ApiNotInCatalogue            |
      | acme-stock       | ApiWithoutOwner              |
      | acme-orders      | ContractOnlyProposed         |
      | acme-graph       | ContractTextNotOffered       |
      | acme-rates       | ContractTextNotOffered       |

  @happy-path
  Scenario: S7b_L'agent lit une API privée de l'équipe de sa personne
    When l'agent de Claire, de paiements, lit le texte du contrat d'acme-ledger
    Then il reçoit les lignes 1 à 1 sur 1

  @edge
  Scenario: S7c_Avant la première passe, le catalogue ne nomme aucune API
    Given aucune passe n'a encore eu lieu
    When l'agent de Karim lit le texte du contrat d'acme-payments
    Then il lit « ApiNotInCatalogue »

  @edge
  Scenario: S6b_La réponse la plus longue est donnée en entier, sans sa ligne de trop
    Given le contrat d'acme-payments a 2 lignes, de 19999 et 20000 caractères
    When l'agent de Karim lit le texte du contrat d'acme-payments
    Then il reçoit les lignes 1 à 2 sur 2
    And le texte reçu a 40000 caractères

  @edge
  Scenario: S6c_Un contrat vide se lit comme une ligne vide
    Given le contrat d'acme-payments est vide
    When l'agent de Karim lit le texte du contrat d'acme-payments
    Then il reçoit les lignes 1 à 1 sur 1
    And le texte reçu a 0 caractères

  @security
  Scenario: S8_Une entreprise partenaire ne lit pas le texte du contrat
    When l'agent de Léa, de Lumen Bank, lit le texte du contrat d'acme-payments
    Then il lit « NotAnInternalUser »

  @edge
  Scenario Outline: S9_Un contrat que Foundry ne peut pas lire n'est pas donné, commentaires compris
    Given <cas>
    When l'agent de Karim lit le texte du contrat d'acme-payments
    Then il lit « CatalogueContractUnavailable »

    Examples:
      | cas                                                        |
      | Microcks n'a plus de contrat pour acme-payments            |
      | le contrat d'acme-payments n'est pas du YAML               |

  @edge
  Scenario: S10_Pendant qu'une pull request propose une version, l'agent lit celle en vigueur
    Given acme-payments 3.0.0, servie par Microcks et seulement proposée par une pull request
    When l'agent de Karim lit le texte du contrat d'acme-payments
    Then il reçoit les lignes 1 à 3 sur 3
    And c'est le contrat de la version 2.3.0

  @happy-path
  Scenario: S11_Foundry garde le même contrat, commentaires compris, pour relire ce qu'un agent en propose
    When Foundry relit pour checkout le contrat d'acme-payments
    Then Foundry a le contrat d'acme-payments 2.3.0 tel que l'équipe l'a écrit

  @security
  Scenario Outline: S12_Ce que l'agent ne lit pas, Foundry ne le relit pas non plus pour lui
    When Foundry relit pour checkout le contrat d'<API>
    Then il lit « NoContractInForce »

    Examples:
      | API              |
      | acme-ledger      |
      | acme-inexistante |
      | acme-stock       |
      | acme-orders      |
      | acme-graph       |

  @edge
  Scenario: S13_Un contrat que Microcks n'a plus ne se relit pas
    Given Microcks n'a plus de contrat pour acme-payments
    When Foundry relit pour checkout le contrat d'acme-payments
    Then il lit « ContractInForceUnreadable »
