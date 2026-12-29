@agent-cards
Feature: Lina montre qu'un agent sert son API, et comment le joindre

  L'équipe d'une API servie par un agent dépose la carte de cet agent, au format A2A, à côté du contrat de l'API. Chaque passe du
  catalogue lit les cartes qui ont changé et en vérifie la forme seulement : Foundry n'appelle jamais l'agent, et n'écrit rien dans
  le dépôt. La page de l'API montre la dernière carte valide ; l'équipe propriétaire, et elle seule, lit ce qu'il faut corriger
  (PRD du portail, §12).

  Background:
    Given l'API claims 1.0.0, de sinistres-team, dont le contrat est « apis/claims/openapi.yaml » sur main

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_La page de l'API montre l'agent, ses compétences, ses adresses et son authentification
    Given la carte « agent-card.json », modifiée le 2026-12-20 :
      """
      {
        "name": "Agent sinistres",
        "description": "Déclare un sinistre et suit son avancement.",
        "version": "1.0.0",
        "supportedInterfaces": [
          { "url": "https://sinistres.example.com/agent", "protocolBinding": "JSONRPC", "protocolVersion": "1.0" },
          { "url": "sinistres.example.com:443", "protocolBinding": "GRPC", "protocolVersion": "1.0" }
        ],
        "capabilities": { "streaming": true },
        "defaultInputModes": ["text/plain"],
        "defaultOutputModes": ["application/json"],
        "securitySchemes": { "entreprise": { "openIdConnectSecurityScheme": { "openIdConnectUrl": "https://login.example.com/.well-known/openid-configuration" } } },
        "securityRequirements": [{ "schemes": { "entreprise": { "list": ["openid"] } } }],
        "skills": [
          { "id": "declarer-un-sinistre", "name": "Déclarer un sinistre", "description": "Crée une déclaration à partir d'un récit en langage courant.", "tags": ["sinistre", "déclaration"] }
        ]
      }
      """
    And une passe du catalogue
    When Karim, de checkout-team, ouvre la page de claims
    Then il lit l'agent « Agent sinistres », version « 1.0.0 », « Déclare un sinistre et suit son avancement. », modifié le 2026-12-20, de sinistres-team
    And il lit les compétences :
      | identifiant          | nom                  | description                                                  | mots-clés             |
      | declarer-un-sinistre | Déclarer un sinistre | Crée une déclaration à partir d'un récit en langage courant. | sinistre, déclaration |
    And il lit les adresses :
      | adresse                             | protocole | version |
      | https://sinistres.example.com/agent | JSONRPC   | 1.0     |
      | sinistres.example.com:443           | GRPC      | 1.0     |
    And il lit l'authentification « entreprise », OpenIdConnect, « https://login.example.com/.well-known/openid-configuration »

  @AC-01 @edge
  Scenario Outline: S2_L'authentification dit ce qu'il faut pour s'en servir
    Given une carte valide où « securitySchemes » vaut « {"acces": <moyen>} »
    And une passe du catalogue
    When Karim, de checkout-team, ouvre la page de claims
    Then il lit l'authentification « acces », <genre>, « <détail> »

    Examples:
      | moyen                                                                                                       | genre     | détail                          |
      | {"apiKeySecurityScheme": {"location": "header", "name": "X-Api-Key"}}                                       | ApiKey    | X-Api-Key (header)              |
      | {"httpAuthSecurityScheme": {"scheme": "Bearer"}}                                                            | Http      | Bearer                          |
      | {"oauth2SecurityScheme": {"flows": {}, "oauth2MetadataUrl": "https://login.example.com"}}                   | OAuth2    | https://login.example.com       |
      | {"apiKeySecurityScheme": {"name": "X-Api-Key"}}                                                             | ApiKey    | X-Api-Key                       |
      | {"apiKeySecurityScheme": {}}                                                                                | ApiKey    |                                 |
      | {"oauth2SecurityScheme": {"flows": {"clientCredentials": {"tokenUrl": "https://login.example.com/token"}}}} | OAuth2    | https://login.example.com/token |
      | {"oauth2SecurityScheme": {"flows": {}}}                                                                     | OAuth2    |                                 |
      | {"mtlsSecurityScheme": {}}                                                                                  | MutualTls |                                 |
      | {"unAutreMoyen": {}}                                                                                        | Unknown   |                                 |

  @AC-01 @edge
  Scenario: S3_Une carte qui ne demande aucune authentification le laisse lire
    Given une carte valide
    And une passe du catalogue
    When Karim, de checkout-team, ouvre la page de claims
    Then il ne lit aucune authentification

  @AC-02
  Scenario: S4_Une carte sans compétence n'est pas publiée, et l'équipe lit quoi corriger
    Given une carte valide où « skills » vaut « [] »
    And une passe du catalogue
    When Lina, de sinistres-team, ouvre la page de claims
    Then elle ne lit aucun agent
    And elle lit que « agent-card.json » est à corriger :
      | endroit | attendu    |
      | skills  | FilledList |

  @AC-02 @security
  Scenario: S5_Une personne d'une autre équipe ne lit rien de ce qui est à corriger
    Given une carte valide où « skills » vaut « [] »
    And une passe du catalogue
    When Karim, de checkout-team, ouvre la page de claims
    Then il ne lit aucun agent
    And il ne lit rien à corriger

  @AC-02
  Scenario Outline: S6_Chaque champ exigé par la norme est vérifié, et la place à corriger est dite
    Given une carte valide où « <champ> » vaut « <valeur> »
    And une passe du catalogue
    When Lina, de sinistres-team, ouvre la page de claims
    Then elle lit que « agent-card.json » est à corriger :
      | endroit   | attendu   |
      | <endroit> | <attendu> |

    Examples: les champs de la carte
      | champ               | valeur       | endroit                                | attendu    |
      | name                | absent       | name                                   | Text       |
      | name                | "  "         | name                                   | Text       |
      | name                | 12           | name                                   | Text       |
      | description         | null         | description                            | Text       |
      | version             | absent       | version                                | Text       |
      | capabilities        | absent       | capabilities                           | Structure  |
      | capabilities        | ["streaming"] | capabilities                          | Structure  |
      | defaultInputModes   | absent       | defaultInputModes                      | FilledList |
      | defaultInputModes   | [""]         | defaultInputModes[0]                   | Text       |
      | defaultOutputModes  | "text/plain" | defaultOutputModes                     | FilledList |
      | supportedInterfaces | []           | supportedInterfaces                    | FilledList |
      | skills              | absent       | skills                                 | FilledList |
      | securitySchemes     | []           | securitySchemes                        | Structure  |
      | securitySchemes     | {"a": "b"}   | securitySchemes.a                      | Structure  |

    Examples: les champs d'une adresse
      | champ               | valeur                                                        | endroit                                | attendu |
      | supportedInterfaces | [{"protocolBinding": "GRPC", "protocolVersion": "1.0"}]       | supportedInterfaces[0].url             | Text    |
      | supportedInterfaces | [{"url": "a.example.com:443", "protocolVersion": "1.0"}]      | supportedInterfaces[0].protocolBinding | Text    |
      | supportedInterfaces | [{"url": "a.example.com:443", "protocolBinding": "GRPC"}]     | supportedInterfaces[0].protocolVersion | Text    |

    Examples: les champs d'une compétence
      | champ  | valeur                                                                                                                     | endroit               | attendu          |
      | skills | [{"name": "A", "description": "a", "tags": ["a"]}]                                                                         | skills[0].id          | Text             |
      | skills | [{"id": "a", "description": "a", "tags": ["a"]}]                                                                           | skills[0].name        | Text             |
      | skills | [{"id": "a", "name": "A", "tags": ["a"]}]                                                                                  | skills[0].description | Text             |
      | skills | [{"id": "a", "name": "A", "description": "a"}]                                                                             | skills[0].tags        | FilledList       |
      | skills | [{"id": "a", "name": "A", "description": "a", "tags": [1]}]                                                                | skills[0].tags[0]     | Text             |
      | skills | [{"id": "a", "name": "A", "description": "a", "tags": ["a"]}, {"id": "a", "name": "B", "description": "b", "tags": ["b"]}] | skills[1].id          | UniqueIdentifier |

    Examples: l'authentification exigée est définie dans la carte
      | champ                | valeur                                                                                                                | endroit                                           | attendu       |
      | securityRequirements | {"schemes": {"inconnu": {"list": []}}}                                                                                | securityRequirements                              | List          |
      | securityRequirements | "inconnu"                                                                                                             | securityRequirements                              | List          |
      | skills               | [{"id": "a", "name": "A", "description": "a", "tags": ["a"], "securityRequirements": {}}]                             | skills[0].securityRequirements                    | List          |
      | securityRequirements | [{"schemes": {"inconnu": {"list": []}}}]                                                                              | securityRequirements[0].schemes.inconnu           | DefinedScheme |
      | securityRequirements | [{"inconnu": []}]                                                                                                     | securityRequirements[0].schemes                   | Structure     |
      | skills               | [{"id": "a", "name": "A", "description": "a", "tags": ["a"], "securityRequirements": [{"schemes": {"inconnu": {}}}]}] | skills[0].securityRequirements[0].schemes.inconnu | DefinedScheme |

  @AC-02 @edge
  Scenario Outline: S7_Un champ inconnu de Foundry, ou une exigence vide, ne bloque pas la carte
    Given une carte valide où « <champ> » vaut « <valeur> »
    And une passe du catalogue
    When Lina, de sinistres-team, ouvre la page de claims
    Then elle lit l'agent « Agent sinistres »
    And elle ne lit rien à corriger

    Examples:
      | champ                | valeur           |
      | unChampDemain        | {"a": [1, true]} |
      | securityRequirements | [{}]             |
      | capabilities         | {}               |
      | securitySchemes      | {}               |

  @AC-02 @edge
  Scenario: S8_Un fichier qui n'est pas du JSON dit la ligne où sa lecture s'arrête
    Given la carte « agent-card.json », modifiée le 2026-12-20 :
      """
      {
        "name": "Agent sinistres",
      }
      """
    And une passe du catalogue
    When Lina, de sinistres-team, ouvre la page de claims
    Then elle lit que « agent-card.json » est à corriger :
      | endroit | attendu |
      | 3       | Json    |

  @AC-02 @edge
  Scenario: S9_Un fichier JSON qui n'est pas un objet n'est pas une carte
    Given la carte « agent-card.json », modifiée le 2026-12-20 :
      """
      ["Agent sinistres"]
      """
    And une passe du catalogue
    When Lina, de sinistres-team, ouvre la page de claims
    Then elle lit que « agent-card.json » est à corriger :
      | endroit | attendu   |
      |         | Structure |

  @AC-02 @edge
  Scenario Outline: S10_Une carte de plus de 200 Ko n'est pas publiée
    Given une carte valide de <octets> octets, dont le dépôt <annonce> la taille
    And une passe du catalogue
    And une passe du catalogue
    When Lina, de sinistres-team, ouvre la page de claims
    Then elle lit <lu>
    And la carte a été lue <lectures> fois

    Examples:
      | octets | annonce       | lu                            | lectures |
      | 204800 | annonce       | l'agent « Agent sinistres »   | 1        |
      | 204801 | annonce       | que le fichier est trop long  | 0        |
      | 204801 | n'annonce pas | que le fichier est trop long  | 1        |

  @AC-02 @edge
  Scenario: S11_Au plus vingt places à corriger sont dites à la fois
    Given une carte valide où « skills » a 30 compétences sans nom
    And une passe du catalogue
    When Lina, de sinistres-team, ouvre la page de claims
    Then elle lit 20 places à corriger

  @AC-03
  Scenario: S12_Une carte cassée laisse la dernière carte valide publiée, avec sa date
    Given une carte valide modifiée le 2026-12-20
    And une passe du catalogue
    And la carte devient invalide le 2026-12-22
    And une passe du catalogue
    When Lina, de sinistres-team, ouvre la page de claims
    Then elle lit l'agent « Agent sinistres », modifié le 2026-12-20
    And elle lit que « agent-card.json » est à corriger :
      | endroit | attendu    |
      | skills  | FilledList |

  @AC-03
  Scenario: S13_Corriger la carte la publie, et il ne reste rien à corriger
    Given une carte valide modifiée le 2026-12-20
    And une passe du catalogue
    And la carte devient invalide le 2026-12-22
    And une passe du catalogue
    And une carte valide modifiée le 2026-12-23, où « name » vaut « "Agent corrigé" »
    And une passe du catalogue
    When Lina, de sinistres-team, ouvre la page de claims
    Then elle lit l'agent « Agent corrigé », modifié le 2026-12-23
    And elle ne lit rien à corriger

  @AC-03 @edge
  Scenario: S14_Revenir à la carte déjà publiée ne demande pas de la relire
    Given une carte valide modifiée le 2026-12-20
    And une passe du catalogue
    And la carte devient invalide le 2026-12-22
    And une passe du catalogue
    And une carte valide modifiée le 2026-12-20
    And une passe du catalogue
    When Lina, de sinistres-team, ouvre la page de claims
    Then elle ne lit rien à corriger
    And la carte a été lue 2 fois

  @AC-04
  Scenario Outline: S15_Retirer la carte retire l'agent, et ce qui restait à corriger
    Given une carte valide modifiée le 2026-12-20
    And une passe du catalogue
    And la carte devient invalide le 2026-12-22
    And une passe du catalogue
    And <retrait>
    And une passe du catalogue
    When Lina, de sinistres-team, ouvre la page de claims
    Then elle ne lit aucun agent
    And elle ne lit rien à corriger

    Examples:
      | retrait                                             |
      | la carte est retirée du dépôt                       |
      | le dépôt de claims n'est plus lu par aucun importer |
      | claims n'est plus que proposée                      |

  @AC-05
  Scenario: S16_Une API sans carte ne signale rien, même à son équipe
    Given une passe du catalogue
    When Lina, de sinistres-team, ouvre la page de claims
    Then elle ne lit aucun agent
    And elle ne lit rien à corriger

  @edge
  Scenario: S17_Le dépôt ne répond pas : la dernière carte reste, et celles des autres API sont lues
    Given une carte valide modifiée le 2026-12-20
    And une passe du catalogue
    And le dépôt de claims ne répond plus
    And l'API rates 1.2.0, de rates-team, avec une carte valide
    When une passe du catalogue dit que le dépôt de claims n'a pas répondu
    Then Karim lit un agent pour claims et pour rates

  @edge
  Scenario Outline: S18_Dans un dossier partagé par plusieurs API, la carte porte le nom du contrat
    Given le dossier du contrat <partage>
    And les cartes « <fichiers> » dans ce dossier
    And une passe du catalogue
    When Karim, de checkout-team, ouvre la page de claims
    Then il lit l'agent de « <lue> »

    Examples:
      | partage                    | fichiers                                | lue                     |
      | ne sert que claims         | agent-card.json                         | agent-card.json         |
      | ne sert que claims         | openapi.agent-card.json                 | openapi.agent-card.json |
      | ne sert que claims         | agent-card.json,openapi.agent-card.json | openapi.agent-card.json |
      | sert aussi une autre API   | agent-card.json,openapi.agent-card.json | openapi.agent-card.json |
      | sert aussi une autre API   | agent-card.json                         | aucun fichier           |
      | ne sert que claims         | Agent-Card.json,autre.agent-card.json   | aucun fichier           |

  @security
  Scenario: S19_L'agent d'une API privée ne se lit pas plus que l'API
    Given une carte valide
    And une passe du catalogue
    And sinistres-team a rendu claims privée
    Then Karim, de checkout-team, reçoit pour l'agent de claims la réponse d'une API inconnue

  @security
  Scenario: S20_L'agent d'une API sans propriétaire ne se lit pas
    Given une carte valide
    And une passe du catalogue
    And plus aucune équipe ne possède claims
    Then Karim, de checkout-team, est refusé pour l'agent de claims : l'API n'a pas de propriétaire
