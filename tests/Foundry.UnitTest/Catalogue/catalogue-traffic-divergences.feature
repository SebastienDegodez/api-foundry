@catalogue-traffic-divergences
Feature: Karim voit sur chaque carte du catalogue les écarts contrat / trafic datés de l'API et filtre les API avec écarts

  Karim, développeur du service checkout qui cherche une API à consommer, voit sur chaque carte du catalogue combien
  d'écarts sépare le contrat du trafic de recette, cassants et non cassants, et depuis quand c'est vérifié, afin de
  savoir s'il peut se fier au contrat avant de coder contre lui ; il retrouve d'un filtre d'état les API qui s'en
  écartent (FR-101, FR-102, NFR-02, NFR-03). La passe du catalogue lit les comptes de trafic des 7 derniers jours, par
  tranches d'une heure, et date les écarts de la dernière tranche lue ; elle ne recalcule rien à la lecture. Le
  catalogue écrit un fait daté, jamais un verdict ni un score, ni une valeur observée. Un écart accepté par une décision
  de l'équipe reste compté et la carte le précise ; le filtre « avec écarts » ne retient que les API qui ont au moins un
  écart non accepté, et se cumule aux autres filtres.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim voit sur la carte d'une API sans écart un fait daté, jamais un verdict
    Given acme-payments v2.3.0, de payments-team, importée dans Microcks
    And les comptes de trafic de recette d'acme-payments des 7 derniers jours ne montrent aucun écart avec le contrat, la dernière tranche d'une heure lue par la passe du catalogue datant de 2 heures
    When Karim ouvre le catalogue
    Then la carte d'acme-payments affiche « 0 écart contrat / trafic · vérifié il y a 2 h »
    And aucune carte n'affiche « conforme » ni un score de conformité

  @AC-02 @happy-path
  Scenario: S2_Karim voit les écarts cassants et non cassants d'une API d'une autre équipe, jamais une valeur observée
    Given acme-orders v1.2.0, d'orders-team, importée dans Microcks
    And les comptes de trafic de recette d'acme-orders des 7 derniers jours montrent 1 écart cassant et 3 non cassants avec le contrat, aucun accepté, la dernière tranche d'une heure lue datant de 40 minutes
    And un appel de recette d'acme-orders portait orderId ord_7Kp2 et amount 2500
    When Karim, de checkout-team, ouvre le catalogue
    Then la carte d'acme-orders affiche « 1 écart cassant · 3 non cassants · vérifié il y a 40 min »
    And ni ord_7Kp2 ni 2500 n'apparaissent dans ce que le catalogue renvoie à Karim

  @AC-03 @edge-case
  Scenario: S3_Karim lit « pas de trafic observé » sur la carte d'une API dont aucun appel n'a été compté
    Given acme-loyalty v1.0.0, API commune, importée dans Microcks
    And aucun appel de recette d'acme-loyalty n'a été compté dans les 7 derniers jours
    When Karim ouvre le catalogue
    Then la carte d'acme-loyalty affiche « pas de trafic observé »
    And la carte d'acme-loyalty n'affiche pas « 0 écart »

  @AC-06 @edge-case
  Scenario: S4_Karim lit « pas de trafic observé » sur la carte d'une API dont les seuls appels comptés datent de 8 jours
    Given acme-loyalty v1.0.0, API commune, importée dans Microcks
    And les seuls appels de recette d'acme-loyalty comptés datent de 8 jours, avec 2 écarts non cassants
    When Karim ouvre le catalogue
    Then la carte d'acme-loyalty affiche « pas de trafic observé »

  @AC-07 @edge-case
  Scenario: S5_Karim voit compté l'écart qu'orders-team a accepté, et la carte le précise
    Given acme-orders v1.2.0, d'orders-team, importée dans Microcks
    And les comptes de trafic de recette d'acme-orders des 7 derniers jours montrent 1 écart cassant et 3 non cassants avec le contrat, aucun accepté, la dernière tranche d'une heure lue datant de 40 minutes
    And orders-team a accepté l'un des écarts non cassants d'acme-orders en ignorant sa règle pour acme-orders
    When Karim ouvre le catalogue
    Then la carte d'acme-orders affiche « 1 écart cassant · 3 non cassants, dont 1 accepté · vérifié il y a 40 min »

  @AC-04 @happy-path
  Scenario: S6_Karim ne garde sous le filtre « avec écarts » que les API qui en ont
    Given le catalogue d'acme-payments (payments-team, 0 écart), acme-orders (orders-team, 4 écarts, aucun accepté) et acme-loyalty (API commune, pas de trafic), affiché sous « Toutes »
    When Karim choisit le filtre d'état « avec écarts » sous « Toutes »
    Then seule acme-orders est listée

  @AC-05 @edge-case
  Scenario: S7_Karim cumule le filtre « avec écarts » et « Communes » et ne trouve aucune API
    Given le catalogue d'acme-payments (payments-team, 0 écart), acme-orders (orders-team, 4 écarts, aucun accepté) et acme-loyalty (API commune, pas de trafic), et le filtre « avec écarts » choisi sous « Toutes »
    When Karim passe sous « Communes »
    Then aucune API n'est listée

  @AC-08 @edge-case
  Scenario: S8_Karim ne retrouve pas sous le filtre « avec écarts » une API dont tous les écarts sont acceptés
    Given le catalogue d'acme-orders (orders-team, 4 écarts, aucun accepté) et acme-billing (billing-team, 2 écarts non cassants, tous deux acceptés par billing-team), affiché sous « Toutes »
    When Karim choisit le filtre d'état « avec écarts »
    Then seule acme-orders est listée
