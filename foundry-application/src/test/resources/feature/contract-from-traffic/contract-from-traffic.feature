@contract-from-traffic
Feature: Consolider un OpenAPI depuis le trafic

  Karim, développeur de l'Order API, obtient un OpenAPI consolidé à partir du trafic de son service quand son API n'a
  pas encore de contrat (E2.4), afin de partir d'un contrat fidèle au comportement réel. Les chemins sont les motifs
  qu'il a confirmés (E2.12) ; le schéma de chaque corps est déduit par schema.inference v1 (PRD §8) : un champ présent
  partout est obligatoire, un type contradictoire est signalé, jamais tranché. Le document passe par la
  prévisualisation et ses contrôles (E1.10) avant d'être téléchargé. L'écriture YAML et la validation par
  swagger-parser sont prouvées par les tests de foundry-infrastructure, la réception OTLP et l'écran Générer par ceux
  de foundry-app.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Un champ présent partout devient obligatoire, un champ présent 37 fois sur 40 facultatif
    Given le Collector de orders-team qui exporte 40 créations « POST /orders » du service « orders-svc », chacune avec customer.id, dont 37 avec customer.email
    And Karim qui confirme le motif « /orders »
    When Karim demande la consolidation du flux « orders-svc »
    Then le champ « customer.id » du corps de requête de « POST /orders » est obligatoire, présent 40 fois sur 40
    And le champ « customer.email » du corps de requête de « POST /orders » est facultatif, présent 37 fois sur 40
    And l'OpenAPI proposé exige « id » et non « email » dans le customer de la requête de « POST /orders »

  @AC-02 @happy-path
  Scenario: S2_Un champ vu en nombre et en texte est signalé en conflit, sans être tranché
    Given le Collector de orders-team qui exporte 40 créations « POST /orders » du service « orders-svc », dont 38 avec une quantity en nombre et 2 en texte
    And Karim qui confirme le motif « /orders »
    When Karim demande la consolidation du flux « orders-svc »
    Then le champ « quantity » du corps de requête de « POST /orders » est en conflit : integer 38 fois sur 40, string 2 fois sur 40
    And l'OpenAPI proposé ne donne aucun type à « quantity » et signale le conflit integer 38, string 2

  @AC-03 @happy-path
  Scenario: S3_Les motifs confirmés sont repris tels quels dans l'OpenAPI 3.1
    Given le Collector de orders-team qui exporte les lectures « GET /orders/C-1042 », « GET /orders/C-1099 » et « GET /orders/history » du service « orders-svc »
    And Karim qui confirme les motifs « /orders/{orderId} » et « /orders/history »
    When Karim demande la consolidation du flux « orders-svc »
    Then l'OpenAPI 3.1 proposé a exactement les chemins « /orders/{orderId} » et « /orders/history »
    And « GET /orders/{orderId} » a le paramètre de chemin obligatoire « orderId »
    And « GET /orders/{orderId} » compte 2 appels et « GET /orders/history » 1 appel

  @AC-03 @happy-path
  Scenario: S4_L'OpenAPI passe par la prévisualisation avant toute livraison
    Given le Collector de orders-team qui exporte 40 créations « POST /orders » du service « orders-svc », chacune avec customer.id, dont 37 avec customer.email
    And Karim qui confirme le motif « /orders »
    When Karim télécharge l'OpenAPI du flux « orders-svc » sans l'avoir prévisualisé
    Then le téléchargement est refusé : l'OpenAPI de « orders-svc » n'est plus celui prévisualisé
    When Karim prévisualise l'OpenAPI du flux « orders-svc »
    Then la prévisualisation montre le fichier « orders-svc.openapi.yaml » et le contrôle « openapi-valid » réussi
    When Karim télécharge l'OpenAPI qu'il a prévisualisé
    Then le fichier téléchargé est « orders-svc.openapi.yaml » et son contenu est le document prévisualisé

  @AC-03 @rules
  Scenario: S5_Un motif encore proposé est à confirmer et reste hors de l'OpenAPI
    Given le Collector de orders-team qui exporte les lectures « GET /orders/C-1042 », « GET /orders/C-1099 » et « GET /orders/history » du service « orders-svc »
    And Karim qui confirme le motif « /orders/history »
    When Karim demande la consolidation du flux « orders-svc »
    Then l'OpenAPI 3.1 proposé a exactement le chemin « /orders/history »
    And le motif « GET /orders/{orderId} » est à confirmer, avec 2 appels
    When Karim télécharge l'OpenAPI du flux « orders-svc » après l'avoir prévisualisé
    Then le fichier téléchargé n'a que le chemin « /orders/history »

  @AC-03 @rules
  Scenario: S6_Sans motif confirmé, rien n'est livré
    Given le Collector de orders-team qui exporte 40 créations « POST /orders » du service « orders-svc », chacune avec customer.id, dont 37 avec customer.email
    When Karim télécharge l'OpenAPI du flux « orders-svc » après l'avoir prévisualisé
    Then le téléchargement est refusé : l'OpenAPI de « orders-svc » n'a encore aucune opération

  @AC-01 @rules
  Scenario: S7_Un flux qui a un contrat n'est pas consolidé, le flux d'une autre équipe n'existe pas
    Given Order API 1.3, avec « POST /orders », importée dans Microcks avec le label « foundry-service-name=orders-svc »
    And le Collector de orders-team qui exporte 40 créations « POST /orders » du service « orders-svc », chacune avec customer.id, dont 37 avec customer.email
    And le Collector de shop-team qui exporte 3 créations « POST /orders » du service « basket-svc »
    When Karim demande la consolidation du flux « orders-svc »
    Then la consolidation est refusée : « orders-svc » est rattaché à Order API 1.3
    When Karim demande la consolidation du flux « basket-svc »
    Then la consolidation est refusée : orders-team n'a aucun trafic de « basket-svc »

  @AC-02 @edge-case
  Scenario: S8_Une valeur masquée prouve la présence, jamais un type
    Given le Collector de orders-team qui exporte 40 créations « POST /orders » du service « orders-svc », dont 38 avec un amount en nombre et 2 avec un amount masqué « *** »
    And Karim qui confirme le motif « /orders »
    When Karim demande la consolidation du flux « orders-svc »
    Then le champ « amount » du corps de requête de « POST /orders » est obligatoire, présent 40 fois sur 40, de type number sans conflit
    And l'OpenAPI proposé ne contient aucune valeur observée

  @AC-01 @edge-case
  Scenario: S9_Un échange hostile ne casse pas la consolidation et aucun secret ne passe dans l'OpenAPI
    Given le Collector de orders-team qui exporte 40 créations « POST /orders » du service « orders-svc », chacune avec customer.id, dont 37 avec customer.email
    And le Collector de orders-team qui exporte aussi des créations hostiles de « orders-svc » : un corps tronqué, le nombre « 1e99999999999 », 200 tableaux imbriqués, un mot de passe, un jeton JWT et la clé « api_key » en requête
    And Karim qui confirme le motif « /orders »
    When Karim demande la consolidation du flux « orders-svc »
    Then « POST /orders » compte 45 appels
    And l'OpenAPI proposé n'a pas de paramètre « api_key » et ne contient ni le mot de passe, ni le jeton, ni la clé

  @AC-03 @rules
  Scenario: S10_Le trafic reçu après la prévisualisation ne change pas le fichier téléchargé
    Given le Collector de orders-team qui exporte 40 créations « POST /orders » du service « orders-svc », chacune avec customer.id, dont 37 avec customer.email
    And Karim qui confirme le motif « /orders »
    When Karim prévisualise l'OpenAPI du flux « orders-svc »
    And le Collector de orders-team exporte ensuite 5 créations « POST /orders » de « orders-svc » sans customer
    And Karim télécharge l'OpenAPI qu'il a prévisualisé
    Then le fichier téléchargé est « orders-svc.openapi.yaml » et son contenu est le document prévisualisé
    When Karim prévisualise l'OpenAPI du flux « orders-svc »
    Then le document prévisualisé ne rend plus « customer » obligatoire

  @AC-03 @rules
  Scenario: S11_Le fichier téléchargé reste celui prévisualisé quand la mémoire de trafic, pleine, oublie les premiers appels
    Given le Collector de orders-team qui exporte 40 créations « POST /orders » du service « orders-svc », chacune avec customer.id, dont 37 avec customer.email
    And Karim qui confirme le motif « /orders »
    When Karim prévisualise l'OpenAPI du flux « orders-svc »
    And le Collector de orders-team exporte ensuite 5 créations « POST /orders » de « orders-svc » sans customer
    And la mémoire de trafic de orders-team, pleine, oublie la réception des 40 premières créations
    And Karim télécharge l'OpenAPI qu'il a prévisualisé
    Then le fichier téléchargé est « orders-svc.openapi.yaml » et son contenu est le document prévisualisé
