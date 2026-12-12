@catalogue-without-contract
Feature: Karim voit au catalogue les API sans contrat avec leur contrat proposé

  Karim, développeur du service checkout qui appelle des services internes encore sans contrat publié, voit au
  catalogue les API sans contrat, déduites du trafic de recette, avec leur contrat proposé et l'état daté de sa revue,
  et les retrouve par les filtres d'état « sans contrat » et « contrat proposé » (FR-107, FR-101). Les contrats proposés
  sont ceux que l'espace de chaque équipe garde (EP-001-S14) ; une passe du catalogue les lit, puis Karim lit ce que la
  dernière passe a gardé. Un contrat proposé rejeté ne ressort plus qu'au filtre « sans contrat » ; « contrat proposé »
  couvre ceux en revue et ceux acceptés que rien n'a encore publiés. Une autre équipe voit la version, l'état daté de la
  revue et la forme du contrat, jamais la raison d'un rejet (NFR-02).

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim voit loyalty-points sans contrat, avec son contrat proposé en revue depuis le 2026-12-04
    Given loyalty-points, vue dans le trafic de recette, sans contrat, dont l'équipe fidélité (loyalty-team) a reçu le contrat proposé 0.1.0, en revue depuis le 2026-12-04
    And une passe du catalogue faite après cette proposition
    When Karim ouvre le catalogue
    Then la carte loyalty-points porte l'équipe loyalty-team et l'état « sans contrat »
    And elle porte « contrat proposé : en revue » daté du 2026-12-04
    And elle mène au contrat proposé 0.1.0, marqué comme proposé et non vérifié, qui montre ces opérations, champs et types :
      | opération    | emplacement  | champ      | requis | types   |
      | POST /points | request      | customerId | oui    | string  |
      | POST /points | request      | points     | oui    | integer |
      | POST /points | response 201 | balance    | oui    | integer |
    And le contrat proposé ne montre aucune valeur d'exemple tirée du trafic

  @AC-02 @happy-path
  Scenario: S2_Karim retrouve par le filtre « sans contrat » les trois API sans contrat, et elles seules
    Given un catalogue de 42 API dont loyalty-points, stock-sync et label-printer sont sans contrat
    And une passe du catalogue faite après ces propositions
    When Karim choisit le filtre d'état « sans contrat »
    Then le catalogue montre loyalty-points, stock-sync et label-printer, et elles seules

  @AC-03 @edge-case
  Scenario: S3_Karim retrouve par le filtre « contrat proposé » les API dont le contrat proposé est en revue ou accepté, jamais celle au contrat rejeté
    Given loyalty-points a un contrat proposé en revue, stock-sync un contrat proposé accepté le 2026-12-05 que rien n'a encore publié, label-printer un contrat proposé rejeté, et 39 API ont un contrat
    And une passe du catalogue faite après ces propositions
    When Karim choisit le filtre d'état « contrat proposé »
    Then le catalogue montre loyalty-points et stock-sync, et elles seules
    And label-printer, au contrat proposé rejeté, n'y figure pas
    And il ne montre aucune des 39 API avec contrat

  @AC-04 @edge-case
  Scenario: S4_Karim voit le rejet du contrat proposé de label-printer, daté, sans sa raison
    Given le contrat proposé de label-printer rejeté le 2026-12-06 par l'équipe étiquetage (labelling-team) avec la raison « nom de dépôt interne visible dans les exemples »
    And une passe du catalogue faite après ce rejet
    When Karim, de checkout-team, regarde la carte label-printer
    Then la carte porte « sans contrat » et « contrat proposé : rejeté » daté du 2026-12-06
    And la raison du rejet n'apparaît ni sur la carte, ni dans la réponse du catalogue, ni sur la page du contrat proposé
