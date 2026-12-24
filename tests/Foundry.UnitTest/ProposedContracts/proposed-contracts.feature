@proposed-contracts
Feature: Relire, accepter ou rejeter le contrat proposé depuis le trafic dans l'espace d'équipe

  Inès, propriétaire de l'API paiements dont un service émet du trafic sans contrat, retrouve dans son espace d'équipe
  le contrat proposé à partir de ce trafic, même plusieurs jours plus tard, et l'accepte ou le rejette, afin que ce
  contrat déduit ne se perde plus au bout de 15 minutes (FR-107). Le contrat proposé est enregistré quand l'équipe
  prévisualise l'OpenAPI consolidé du flux ; il ne garde que la structure du trafic (opérations, champs, types), jamais
  une valeur observée (NFR-02). Accepter ou rejeter ne fait que changer son état et tracer la décision dans le journal
  des décisions de l'équipe : aucune PR n'est ouverte, aucun contrat n'est publié (E1.13).

  Le trafic de recette de payment-webhooks est la session enregistrée payment-webhooks.otlp.json : 412 appels du service
  payment-webhooks, dont les corps portent iban « FR7630006000011234567890189 » et merchantName « Boulangerie Martin ».
  Le trafic de recette de legacy-batch, flux de payments-team sans contrat, est la session enregistrée
  legacy-batch.otlp.json. Les motifs de chemin des opérations d'un flux sont confirmés par l'équipe avant la
  prévisualisation (E2.12). Une étiquette de l'espace d'équipe se lit avec les libellés français du produit ; une date
  et une heure s'y lisent en UTC ; un contrat proposé dont le scénario ne donne pas la date est enregistré à l'heure de
  l'horloge, qu'aucun résultat ne lit. Les scénarios entrent par la prévisualisation de l'OpenAPI du flux, la liste et
  la relecture des contrats proposés, leur acceptation et leur rejet, avec le trafic, le journal des décisions, les
  contrats proposés et une horloge en mémoire ; le redémarrage de l'hôte et l'absence des valeurs dans les fichiers du
  stockage sont prouvés par les tests d'intégration de Foundry.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Inès retrouve après un redéploiement le contrat proposé de payment-webhooks et le relit en entier
    Given le flux payment-webhooks de payments-team, sans contrat, avec 412 appels de recette sur 3 opérations : « POST /webhooks/settlements », « POST /webhooks/chargebacks » et « GET /webhooks/health »
    And son contrat proposé enregistré le 2026-12-09 à 10:00
    When Inès ouvre son espace d'équipe le 2026-12-11, après un redéploiement de Foundry
    Then le contrat proposé de payment-webhooks est listé avec ses 3 opérations et « proposé le 2026-12-09 à 10:00 »
    And Inès peut le relire en entier

  @AC-02 @happy-path
  Scenario: S2_Inès relit le contrat proposé de payment-webhooks sans y trouver aucune valeur du trafic
    Given le flux payment-webhooks de payments-team, sans contrat, dont les appels portent iban « FR7630006000011234567890189 » et merchantName « Boulangerie Martin »
    And son contrat proposé enregistré le 2026-12-09 à 10:00
    When Inès relit le contrat proposé de payment-webhooks dans son espace d'équipe le 2026-12-11
    Then iban et merchantName sont décrits avec leur type texte
    And ni « FR7630006000011234567890189 » ni « Boulangerie Martin » n'y figurent

  @AC-03 @happy-path
  Scenario: S3_Inès accepte le contrat proposé de payment-webhooks et l'espace d'équipe montre sa décision
    Given le flux payment-webhooks de payments-team, sans contrat, avec 412 appels de recette sur 3 opérations : « POST /webhooks/settlements », « POST /webhooks/chargebacks » et « GET /webhooks/health »
    And son contrat proposé enregistré le 2026-12-09 à 10:00, en attente de relecture
    When Inès l'accepte le 2026-12-11 à 14:20
    Then l'espace d'équipe montre « acceptée par Inès le 2026-12-11 à 14:20 » sur la proposition de payment-webhooks
    And le journal des décisions de payments-team garde l'acceptation d'Inès du 2026-12-11 à 14:20 sur la proposition de payment-webhooks
    And le flux payment-webhooks reste sans contrat

  @AC-04 @happy-path
  Scenario: S4_Inès rejette le contrat proposé de legacy-batch, qui reste sans contrat
    Given le contrat proposé du flux legacy-batch en attente de relecture
    When Inès le rejette le 2026-12-11 à 14:25
    Then l'espace d'équipe montre « rejetée par Inès le 2026-12-11 à 14:25 » sur la proposition de legacy-batch
    And le journal des décisions de payments-team garde le rejet d'Inès du 2026-12-11 à 14:25 sur la proposition de legacy-batch
    And le flux legacy-batch reste sans contrat

  @A2.2 @error-case
  Scenario Outline: Un Lecteur relit le contrat proposé mais n'en décide pas
    Given le contrat proposé du flux legacy-batch en attente de relecture
    When Karim, Lecteur de payments-team, <décide> le contrat proposé
    Then il est refusé car il lui manque « API : Modifier » dans payments-team
    And le contrat proposé de legacy-batch reste à relire

    Examples:
      | décide  |
      | accepte |
      | rejette |
