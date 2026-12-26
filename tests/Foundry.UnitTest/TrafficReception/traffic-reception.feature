@traffic-reception
Feature: Transformer un trafic OTLP en exemples candidats

  Karim, développeur de l'Order API, branche le Collector de son équipe sur Foundry : chaque export OTLP HTTP/protobuf
  porte le jeton de son équipe, qui désigne son espace (E2.1, E2.7). Les spans HTTP serveur deviennent des échanges de
  cet espace, leurs corps lus selon OpenTelemetry et les alias de l'équipe, sans filtre ni masque (E2.2) ; les autres
  spans sont ignorés et comptés. Les échanges deviennent des APIExamples candidats rattachés aux opérations des contrats
  de l'équipe, sans que le trafic brut entre dans un fichier proposé (E2.3, §11 Données). Le décodage du protocole OTLP,
  le port 4318 et un Collector standard en conteneur sont prouvés par les tests de foundry-infrastructure et de
  foundry-app, avec le jeu de traces enregistrées pastry-session.otlp.json.

  Background:
    Given le jeton « fdy_5b0e9c71d4a2e83f2a » délivré à payments-team

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Une lecture de Millefeuille exportée avec le jeton de payments-team devient un échange de payments-team seul
    When le Collector de payments-team exporte avec le jeton « fdy_5b0e9c71d4a2e83f2a » une lecture de Millefeuille : « GET /pastry/Millefeuille », statut 200, en-tête de réponse « content-type: application/json », corps de réponse « {"name":"Millefeuille","price":4.5} »
    Then payments-team voit 1 échange « GET /pastry/Millefeuille », statut 200, en-tête de réponse « content-type: application/json », corps de réponse « {"name":"Millefeuille","price":4.5} »
    And claims-team ne voit aucun échange

  @AC-02 @edge-case
  Scenario: S2_12 spans HTTP serveur et 30 spans de base de données donnent 12 échanges et 30 spans ignorés
    When le Collector de payments-team exporte 12 spans HTTP serveur et 30 spans de requête base de données
    Then le rapport de réception compte 12 échanges et 30 spans ignorés
    And payments-team voit 12 échanges

  @AC-03 @edge-case
  Scenario: S3_Le corps lu sous l'alias response_body est repris tel quel et un span sans corps donne un échange incomplet
    Given payments-team, dont la configuration lit aussi le corps de réponse sous l'alias « response_body »
    When le Collector de payments-team exporte 12 spans HTTP serveur « GET /pastry/Millefeuille », dont 11 portent sous « response_body » le corps « {"name":"Millefeuille","baker":"karim@example.com"} » et 1 aucun corps
    Then 11 échanges de payments-team ont pour corps de réponse « {"name":"Millefeuille","baker":"karim@example.com"} »
    And le rapport de réception compte 1 échange incomplet

  @AC-04 @happy-path
  Scenario: S4_Les échanges reçus deviennent des candidats rattachés à leur opération sans trafic brut dans le fichier proposé
    Given API Pastry 2.0, avec « GET /pastry » et « GET /pastry/{name} », dans le fichier « openapi.yaml » du dépôt payments/api-pastry lié à payments-team
    And payments-team a reçu ces échanges, chacun avec l'en-tête de requête « authorization: Bearer secret-of-karim » :
      | requête                  | statut | corps de réponse                    |
      | GET /pastry/Millefeuille | 200    | {"name":"Millefeuille","price":4.5} |
      | GET /pastry/Eclair       | 200    | {"name":"Eclair","price":3.2}       |
      | GET /pastry              | 200    |                                     |
      | GET /orders/42           | 200    | {"id":42}                           |
    When Karim ouvre les candidats d'API Pastry 2.0
    Then la proposition d'API Pastry 2.0 a ces candidats :
      | opération          | candidat  | technique | incomplet |
      | GET /pastry/{name} | traffic-1 | traffic   | non       |
      | GET /pastry        | traffic-1 | traffic   | oui       |
    And le candidat traffic-1 de « GET /pastry/{name} » a le paramètre name « "Millefeuille" » et le corps de réponse « {"name":"Millefeuille","price":4.5} »
    And aucun fichier proposé ne contient « authorization » ni « secret-of-karim »

  @ownership
  Scenario: S5_Le trafic de l'API d'une autre équipe ne lui donne aucun candidat, son flux n'étant jamais rattaché ; celle de la sienne se propose
    Given Order API 1.3, avec « GET /orders/{id} », importée dans Microcks
    And API Pastry 2.0, avec « GET /pastry » et « GET /pastry/{name} », importée dans Microcks depuis le dépôt bakery/api-pastry que l'administrateur lie à bakery-team
    And payments-team a reçu ces échanges, chacun avec l'en-tête de requête « authorization: Bearer secret-of-karim » :
      | requête                  | statut | corps de réponse                    |
      | GET /orders/42           | 200    | {"id":42}                           |
      | GET /pastry/Millefeuille | 200    | {"name":"Millefeuille","price":4.5} |
    When Karim tente d'ouvrir les candidats d'API Pastry 2.0
    Then seule Order API 1.3 a des candidats
    And l'ouverture est refusée : le trafic n'a donné aucun candidat pour API Pastry 2.0
    And Karim ouvre les candidats d'Order API 1.3

  @ownership
  Scenario: S11_Une API sans propriétaire ne figure pas dans l'écran Trafic, dont l'espace a pourtant reçu les appels
    Given Order API 1.3, avec « GET /orders/{id} », importée dans Microcks
    And API Pastry 2.0, avec « GET /pastry » et « GET /pastry/{name} », importée dans Microcks d'un dépôt qu'aucun espace n'a
    And payments-team a reçu ces échanges, chacun avec l'en-tête de requête « authorization: Bearer secret-of-karim » :
      | requête                  | statut | corps de réponse                    |
      | GET /orders/42           | 200    | {"id":42}                           |
      | GET /pastry/Millefeuille | 200    | {"name":"Millefeuille","price":4.5} |
    When Karim tente d'ouvrir les candidats d'API Pastry 2.0
    Then seule Order API 1.3 a des candidats
    And l'ouverture est refusée : le trafic n'a donné aucun candidat pour API Pastry 2.0

  @ownership
  Scenario: S8_Une API du dépôt lié à l'équipe est la sienne : ses candidats viennent de son dépôt, sans avertissement
    Given API Pastry 2.0, avec « GET /pastry » et « GET /pastry/{name} », dans le fichier « openapi.yaml » du dépôt payments/api-pastry lié à payments-team
    And API Pastry 2.0 est aussi importée dans Microcks
    And Order API 1.3, avec « GET /orders/{id} », importée dans Microcks
    And payments-team a reçu ces échanges, chacun avec l'en-tête de requête « authorization: Bearer secret-of-karim » :
      | requête                  | statut | type de contenu           | corps de réponse                    |
      | GET /pastry/Millefeuille | 200    | application/json          | {"name":"Millefeuille","price":4.5} |
      | GET /pastry/Eclair       | 200    | text/plain; charset=utf-8 | Eclair au chocolat                  |
    When Karim ouvre les candidats d'API Pastry 2.0
    Then seule API Pastry 2.0 a des candidats, lue dans le fichier « openapi.yaml » du dépôt de payments-team
    And la proposition d'API Pastry 2.0 ne porte aucun avertissement
    And le candidat traffic-2 de « GET /pastry/{name} » a le paramètre name « "Eclair" » et le corps de réponse « "Eclair au chocolat" »

  @error-case
  Scenario: S6_Un export dont le jeton ne désigne aucun espace est refusé et rien n'est gardé
    When un Collector exporte avec le jeton « fdy_0000000000000000dead » une lecture de Millefeuille
    Then l'export est refusé pour jeton inconnu
    And payments-team ne voit aucun échange

  @error-case
  Scenario: S9_Ouvrir les candidats d'une API que le trafic n'a pas atteinte est refusé
    Given Order API 1.3, avec « GET /orders/{id} », importée dans Microcks
    And API Pastry 2.0, avec « GET /pastry » et « GET /pastry/{name} », importée seulement dans Microcks
    And payments-team a reçu ces échanges, chacun avec l'en-tête de requête « authorization: Bearer secret-of-karim » :
      | requête                  | statut | corps de réponse                    |
      | GET /pastry/Millefeuille | 200    | {"name":"Millefeuille","price":4.5} |
    When Karim ouvre les candidats d'Order API 1.3
    Then l'ouverture est refusée : le trafic n'a donné aucun candidat pour Order API 1.3

  @retention
  Scenario: S7_Le trafic reçu il y a plus de 7 jours n'est plus gardé
    Given payments-team a reçu 3 lectures de Millefeuille il y a 8 jours
    When le Collector de payments-team exporte 12 spans HTTP serveur et 30 spans de requête base de données
    Then payments-team voit 12 échanges
    And le rapport de réception de payments-team compte 12 échanges, 30 spans ignorés et une rétention de 7 jours
    And le journal de payments-team ne garde plus les lectures d'il y a 8 jours

  @retention
  Scenario: S10_Le trafic expiré est oublié même sans nouvel export
    Given payments-team a reçu 3 lectures de Millefeuille il y a 8 jours
    And payments-team a reçu 2 lectures de Millefeuille il y a 1 jours
    When Foundry oublie le trafic expiré, sans nouvel export
    Then le journal de payments-team ne garde que les 2 lectures d'hier
