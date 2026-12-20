@replay-traffic-samples
Feature: Inès reçoit dans la PR de rejeu des échantillons de trafic de recette dédoublonnés, valeurs masquées remplacées

  Inès, propriétaire d'acme-payments chez payments-team, veut que le rejeu de sa nouvelle version porte aussi des cas
  réellement observés en recette, sans aucune donnée de recette brute, afin de voir avant la fusion si la nouvelle version
  casse des appels que ses consommateurs font vraiment (FR-302, NFR-02). Quand une PR propose une nouvelle version, la PR
  de rejeu reçoit, pour chaque opération touchée, un échantillon de trafic par classe d'équivalence (traffic.dedup v1),
  5 au plus, les classes les plus appelées d'abord, sur la fenêtre d'ancienneté de l'instance (Q3) ; chaque valeur
  masquée par l'émetteur est remplacée par une valeur synthétique de même format ; un échantillon qui montre en clair une
  donnée personnelle, un secret ou un champ d'identifiant n'est pas écrit, et aucun en-tête de la recette n'est écrit
  hormis Content-Type et Accept (NFR-02). Les appels représentés sont ceux que toutes les répliques ont comptés (Q2). La relecture de la PR de rejeu par l'équipe propriétaire suffit (Q1). La page
  « Changements » et son Markdown montrent les seuls comptes, datés, jamais une valeur.

  Background:
    Given l'administrateur lie le dépôt « acme/payments-contracts » à payments-team, qui écrit ses PR en français
    And acme-payments v2.4.1 en vigueur avec les 61 exemples vérifiés de refunds.create et refunds.get du jeu « acme-payments-2.4.1-examples.yaml »
    And payments-team a la graine 42
    And le seuil d'ancienneté est de 7 jours

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Inès reçoit dans la PR de rejeu de la v3.0.0 un échantillon de trafic par classe d'équivalence de refunds.create, 5 au plus
    Given du 2026-12-02 au 2026-12-09, 1 240 appels de recette à refunds.create observés, répartis en 6 classes d'équivalence
    When Inès ouvre le 2026-12-09 à 10:00 la PR n°42 du dépôt « acme/payments-contracts » qui propose acme-payments v3.0.0, qui touche refunds.create et payments.capture
    Then la PR de rejeu porte, à côté des 61 exemples vérifiés de la v2.4.1, 5 échantillons de trafic écrits comme exemples de la v3.0.0 pour refunds.create, ceux des 5 classes les plus appelées, trafic-1-400-appels la plus appelée
    And dans la PR, chaque échantillon porte le nom et la version de l'algorithme « traffic.dedup v1 »

  @AC-02 @edge-case
  Scenario: S2_Inès lit dans la PR de rejeu un IBAN synthétique à la place de l'IBAN masqué par l'émetteur
    Given un échantillon de refunds.create dont l'émetteur a remplacé le champ iban par « **** » et dont le champ amount vaut 2500
    And une autre classe de refunds.create dont l'émetteur a laissé en clair l'iban « FR1420041010050500013M02606 »
    When Inès ouvre le 2026-12-09 à 10:00 la PR n°42 du dépôt « acme/payments-contracts » qui propose acme-payments v3.0.0, qui touche refunds.create et payments.capture
    Then dans la PR de rejeu, iban porte un IBAN français de 27 caractères dont la clé de contrôle est valide, écrit par groupes de quatre comme « FR76 3000 6000 0112 3456 7890 189 », qui n'est ni « **** » ni aucune valeur d'iban du trafic reçu
    And amount garde la valeur 2500
    And « **** » n'apparaît nulle part dans le fichier écrit dans git
    And l'iban « FR1420041010050500013M02606 » n'apparaît nulle part dans le fichier écrit dans git

  @AC-03 @happy-path
  Scenario: S3_Inès voit sur la page « Changements » le nombre d'échantillons et d'appels représentés de refunds.create, daté
    Given la PR de rejeu de la v3.0.0 ouverte le 2026-12-09 avec 5 échantillons de trafic pour refunds.create, représentant 1 240 appels
    When Inès ouvre la page « Changements » d'acme-payments v3.0.0
    Then la ligne de refunds.create affiche « 5 échantillons de trafic · 1 240 appels représentés »
    And l'information porte sa date, le 2026-12-09

  @AC-04 @edge-case
  Scenario: S4_Inès ne reçoit aucun échantillon pour payments.capture, que personne n'a appelée en recette
    Given la v3.0.0 touche aussi payments.capture, sans aucun appel de recette observé du 2026-12-02 au 2026-12-09
    When Inès ouvre le 2026-12-09 à 10:00 la PR n°42 du dépôt « acme/payments-contracts » qui propose acme-payments v3.0.0, qui touche refunds.create et payments.capture
    Then la PR de rejeu ne porte pour payments.capture que ses exemples vérifiés, aucun échantillon de trafic
    And la page « Changements » affiche « pas de trafic observé » pour payments.capture

  @AC-05 @edge-case
  Scenario: S5_Karim, d'une autre équipe, ne lit sur la page « Changements » et son Markdown que les comptes des échantillons
    Given la PR de rejeu de la v3.0.0 ouverte le 2026-12-09 avec 5 échantillons de trafic pour refunds.create, représentant 1 240 appels
    When Karim, de l'équipe checkout, lit la page « Changements » d'acme-payments v3.0.0 et son Markdown
    Then il lit les seuls comptes « 5 échantillons de trafic · 1 240 appels représentés »
    And aucun corps de requête, aucune valeur de champ ni aucun contenu d'échantillon n'apparaît, ni dans la page ni dans le Markdown

  @AC-02 @edge-case
  Scenario: S6_Inès ne lit dans la PR de rejeu aucun en-tête de la recette, ni Authorization ni Cookie
    Given du 2026-12-02 au 2026-12-09, 1 240 appels de recette à refunds.create envoyés avec l'en-tête Authorization « Bearer eyJhbGciOiJIUzI1NiJ9.cmVjZXR0ZQ.c2lnbmF0dXJlcmVjZXR0ZQ » et le cookie « session=7f3a9c2e41d8 »
    When Inès ouvre le 2026-12-09 à 10:00 la PR n°42 du dépôt « acme/payments-contracts » qui propose acme-payments v3.0.0, qui touche refunds.create et payments.capture
    Then aucun échantillon de la PR de rejeu ne porte d'en-tête de requête autre que Content-Type ou Accept
    And ni « eyJhbGciOiJIUzI1NiJ9.cmVjZXR0ZQ.c2lnbmF0dXJlcmVjZXR0ZQ » ni « 7f3a9c2e41d8 » n'apparaît nulle part dans le fichier écrit dans git
