@private-api-traffic
Feature: Le trafic importé ne révèle pas une API privée

  Une équipe importe un fichier HAR : Foundry cherche les API dont une opération correspond à ces échanges, parmi toutes
  celles de l'entreprise. Une API privée d'une autre équipe n'en fait pas partie : rien ne la nomme, ni son équipe. Une API
  interne reste listée avec son équipe, et l'équipe propriétaire travaille comme avant.

  @AC-01 @walking-skeleton @edge-case
  Scenario Outline: S1_Karim ne voit pas une API privée parmi les exemples tirés de son trafic
    Given Karim, membre de orders-team
    And « Fraud Scoring API » 1.0.0, privée, est de payments-team <rattachement>
    And un fichier HAR importé dans orders-team appelle « GET /scores »
    When Karim liste les exemples tirés du trafic
    Then « Fraud Scoring API » n'y est pas
    And rien ne nomme payments-team

    Examples:
      | rattachement                        |
      | par son dépôt                       |
      | par affectation d'un administrateur |

  @AC-02 @error-case
  Scenario: S2_Demander les exemples d'une API privée répond comme pour une API inconnue
    Given Karim, membre de orders-team
    And « Fraud Scoring API » 1.0.0, privée, est de payments-team par son dépôt
    And un fichier HAR importé dans orders-team appelle « GET /scores »
    When Karim demande une proposition depuis le trafic pour « Fraud Scoring API » 1.0.0, puis pour « Unknown API » 1.0.0
    Then il reçoit pour « Fraud Scoring API » la même réponse que pour « Unknown API » : aucun exemple à proposer

  @AC-03 @happy-path
  Scenario: S3_Une API interne reste listée avec son équipe
    Given Karim, membre de orders-team
    And « Payments API » 1.0.0, interne, est de payments-team par son dépôt
    And un fichier HAR importé dans orders-team appelle « GET /scores »
    When Karim liste les exemples tirés du trafic
    Then « Payments API » y est, avec son équipe payments-team

  @AC-04 @happy-path
  Scenario: S4_Inès voit son API privée parmi les exemples tirés de son trafic
    Given Inès, membre de payments-team
    And « Fraud Scoring API » 1.0.0, privée, est de payments-team par son dépôt
    And un fichier HAR importé dans payments-team appelle « GET /scores »
    When Inès liste les exemples tirés du trafic
    Then « Fraud Scoring API » y est, avec son équipe payments-team

  @AC-04 @happy-path
  Scenario: S5_Inès obtient depuis son trafic la proposition de son API privée
    Given Inès, membre de payments-team
    And « Fraud Scoring API » 1.0.0, privée, est de payments-team par son dépôt
    And un fichier HAR importé dans payments-team appelle « GET /scores »
    When Inès demande une proposition depuis le trafic pour « Fraud Scoring API » 1.0.0
    Then la proposition d'exemples de « Fraud Scoring API » 1.0.0 est créée

  @AC-04 @edge-case
  Scenario: S6_Karim, membre aussi de l'équipe propriétaire, voit l'API privée depuis son autre espace
    Given Karim, membre de orders-team et de payments-team
    And « Fraud Scoring API » 1.0.0, privée, est de payments-team par son dépôt
    And un fichier HAR importé dans orders-team appelle « GET /scores »
    When Karim liste les exemples tirés du trafic
    Then « Fraud Scoring API » y est, avec son équipe payments-team

  # Le comptage passe sans personne connectée : l'espace qu'il compte tient lieu d'équipe.
  @AC-04 @edge-case
  Scenario: S7_Foundry compte toujours les appels de l'API privée pour son équipe
    Given personne n'est connecté
    And « Fraud Scoring API » 1.0.0, privée, est de payments-team par son dépôt
    And un fichier HAR importé dans payments-team appelle « GET /scores »
    When Foundry compte le trafic
    Then payments-team lit 1 appel de « GET /scores » pour « Fraud Scoring API »

  # Le dépôt de Karim porte un contrat du même nom : un administrateur a donné ce nom à payments-team, et le dire la révélerait.
  @AC-01 @AC-02 @edge-case
  Scenario Outline: S8_Un contrat de son dépôt au nom d'une API privée est traité comme un nom que personne n'a pris
    Given Karim, membre de orders-team
    And « Fraud Scoring API » 1.0.0, privée, est de payments-team par affectation d'un administrateur
    And le dépôt de orders-team porte les contrats de « Fraud Scoring API » 1.0.0 et de « Unknown API » 1.0.0
    And un fichier HAR importé dans orders-team appelle « GET /scores »
    When Karim <demande>
    Then il y trouve « Fraud Scoring API » comme « Unknown API »
    And rien ne nomme payments-team

    Examples:
      | demande                            |
      | liste les exemples tirés du trafic |
      | liste les flux de ses API          |
      | lit les appels comptés de ses API  |

  @AC-01 @edge-case
  Scenario: S9_Importer des appels vers l'hôte d'une API privée répond comme pour un hôte inconnu
    Given Karim, membre de orders-team
    And « Fraud Scoring API » 1.0.0, privée, est de payments-team par son dépôt
    When Karim importe un fichier HAR vers l'hôte de « Fraud Scoring API », puis vers un hôte inconnu
    Then les deux fois, 0 échange est ajouté et 1 requête est ignorée

  @AC-04 @happy-path
  Scenario: S10_Inès importe des appels vers l'hôte de son API privée
    Given Inès, membre de payments-team
    And « Fraud Scoring API » 1.0.0, privée, est de payments-team par son dépôt
    When Inès importe un fichier HAR vers l'hôte de « Fraud Scoring API »
    Then 1 échange est ajouté

  @AC-01 @edge-case
  Scenario Outline: S11_Le modèle de chemin d'une API privée ne se montre pas à Karim
    Given <personne>, membre de <équipe>
    And « Fraud Scoring API » 1.0.0, privée, est de payments-team par son dépôt
    And un fichier HAR importé dans <équipe> appelle « GET /scores/42 »
    When <personne> lit les modèles de chemins de son trafic
    Then le chemin « /scores/42 » <nommage> du contrat de « Fraud Scoring API »

    Examples:
      | personne | équipe        | nommage               |
      | Karim    | orders-team   | ne prend pas le nom   |
      | Inès     | payments-team | prend le nom          |

  # Le catalogue ne connaît pas encore l'équipe : le propriétaire que Microcks donne maintenant décide.
  @AC-01 @AC-04 @edge-case
  Scenario Outline: S12_L'équipe propriétaire retrouve son API privée dans son trafic sans attendre le catalogue
    Given <personne>, membre de <équipe>
    And « Fraud Scoring API » 1.0.0, privée, est de payments-team par son dépôt
    And « Fraud Scoring API » a quitté Microcks puis y revient, ce que le catalogue ne sait pas encore
    When <personne> importe un fichier HAR vers l'hôte de « Fraud Scoring API »
    Then <échanges> échange est ajouté

    Examples:
      | personne | équipe        | échanges |
      | Inès     | payments-team | 1        |
      | Karim    | orders-team   | 0        |

  # L'audit ne montre à une équipe que ses propres API : il suit toujours l'affectation de l'administrateur.
  @AC-04 @edge-case
  Scenario: S13_L'audit de Karim laisse à payments-team l'API qu'un administrateur lui a donnée
    Given Karim, membre de orders-team
    And « Fraud Scoring API » 1.0.0, privée, est de payments-team par affectation d'un administrateur
    And le dépôt de orders-team porte les contrats de « Fraud Scoring API » 1.0.0 et de « Unknown API » 1.0.0
    When Karim audite les contrats de son espace
    Then Foundry garde l'audit de « Unknown API », pas celui de « Fraud Scoring API »

  # Les labels que payments-team pose dans Microcks rattachent ses flux : un contrat du même nom n'en montre rien.
  @AC-01 @edge-case
  Scenario Outline: S14_Les labels d'une API privée ne se montrent pas sur un contrat du même nom
    Given Karim, membre de orders-team
    And « Fraud Scoring API » 1.0.0, <type>, privée, porte dans Microcks le label de payments-team « foundry-service-name=fraud-svc »
    And le dépôt de orders-team porte les contrats <type> de « Fraud Scoring API » 1.0.0 et de « Unknown API » 1.0.0
    When Karim liste les flux de ses API
    Then il y trouve « Fraud Scoring API » comme « Unknown API »

    Examples:
      | type    |
      | REST    |
      | GraphQL |

  @AC-04 @edge-case
  Scenario Outline: S15_Les labels de son API privée rattachent toujours les flux de payments-team
    Given Inès, membre de payments-team
    And « Fraud Scoring API » 1.0.0, <type>, privée, porte dans Microcks le label de payments-team « foundry-service-name=fraud-svc »
    And le catalogue <connaissance>
    When Inès liste les flux de ses API
    Then le label « fraud-svc » rattache les flux à « Fraud Scoring API »

    Examples:
      | type    | connaissance                     |
      | REST    | connaît son équipe               |
      | REST    | ne connaît pas encore son équipe |
      | GraphQL | connaît son équipe               |
      | GraphQL | ne connaît pas encore son équipe |

  @AC-02 @edge-case
  Scenario: S16_Proposer un test Microcks sur un contrat du même nom répond comme pour un nom que Microcks n'a pas
    Given Karim, membre de orders-team
    And « Fraud Scoring API » 1.0.0, privée, est de payments-team par affectation d'un administrateur
    And le dépôt de orders-team porte les contrats de « Fraud Scoring API » 1.0.0 et de « Unknown API » 1.0.0
    And un fichier HAR importé dans orders-team appelle « GET /scores »
    When Karim demande le test Microcks de « GET /scores » pour « Fraud Scoring API » 1.0.0, puis pour « Unknown API » 1.0.0
    Then les deux demandes sont refusées : Microcks n'a pas ce service

  @AC-04 @happy-path
  Scenario: S17_Inès obtient le test Microcks de son API privée
    Given Inès, membre de payments-team
    And « Fraud Scoring API » 1.0.0, privée, est de payments-team par son dépôt
    And un fichier HAR importé dans payments-team appelle « GET /scores »
    When Inès demande le test Microcks de « GET /scores » pour « Fraud Scoring API » 1.0.0
    Then le test de « Fraud Scoring API » est proposé

  @AC-01 @edge-case
  Scenario: S18_Un flux que seul le label d'une API privée rattacherait reste sans contrat pour Karim
    Given Karim, membre de orders-team
    And « Fraud Scoring API » 1.0.0, REST, privée, porte dans Microcks le label de payments-team « foundry-service-name=fraud-svc »
    And le dépôt de orders-team porte les contrats REST de « Fraud Scoring API » 1.0.0 et de « Unknown API » 1.0.0
    And le service « fraud-svc » de orders-team reçoit l'appel « GET /scores »
    When Karim liste les exemples tirés de ce flux, puis demande le contrat de « fraud-svc »
    Then aucune API n'a d'exemple
    And Foundry propose un contrat depuis le trafic de « fraud-svc »

  @AC-02 @edge-case
  Scenario: S19_Quand Microcks ne répond plus, le test Microcks d'un contrat du même nom est refusé comme un autre
    Given Karim, membre de orders-team
    And « Fraud Scoring API » 1.0.0, privée, est de payments-team par affectation d'un administrateur
    And le dépôt de orders-team porte les contrats de « Fraud Scoring API » 1.0.0 et de « Unknown API » 1.0.0
    And un fichier HAR importé dans orders-team appelle « GET /scores »
    And Microcks ne répond plus
    When Karim demande le test Microcks de « GET /scores » pour « Fraud Scoring API » 1.0.0, puis pour « Unknown API » 1.0.0
    Then les deux demandes sont refusées : Microcks ne répond pas

  @AC-03 @edge-case
  Scenario Outline: S20_Les labels d'une API interne se lisent toujours sur un contrat du même nom
    Given Karim, membre de orders-team
    And « Fraud Scoring API » 1.0.0, <type>, interne, est de payments-team par son dépôt et porte dans Microcks le label « foundry-service-name=fraud-svc »
    And le dépôt de orders-team porte les contrats <type> de « Fraud Scoring API » 1.0.0 et de « Unknown API » 1.0.0
    When Karim liste les flux de ses API
    Then le label « fraud-svc » rattache les flux à « Fraud Scoring API »

    Examples:
      | type    |
      | REST    |
      | GraphQL |

  # Le comptage lit ses contrats à part, pour se passer de Microcks : il laisse de côté les mêmes API que les écrans.
  @AC-01 @edge-case
  Scenario: S21_Foundry compte les appels d'un contrat au nom d'une API privée comme ceux d'un nom que personne n'a pris
    Given personne n'est connecté
    And « Fraud Scoring API » 1.0.0, privée, est de payments-team par affectation d'un administrateur
    And le dépôt de orders-team porte les contrats de « Fraud Scoring API » 1.0.0 et de « Unknown API » 1.0.0
    And un fichier HAR importé dans orders-team appelle « GET /scores »
    When Foundry compte le trafic
    Then orders-team lit 1 appel de « GET /scores » pour « Unknown API »
    And orders-team lit 1 appel de « GET /scores » pour « Fraud Scoring API »
