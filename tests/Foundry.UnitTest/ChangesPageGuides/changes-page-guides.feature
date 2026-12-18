@changes-page-guides
Feature: Karim lit sous chaque changement cassant de la page « Changements » le guide de migration relu par l'équipe propriétaire

  Karim, développeur consommateur, lit sous chaque changement cassant d'une nouvelle version le guide de migration que
  l'équipe propriétaire a relu et publié (FR-304) : l'appel avant et après, et la mention datée de l'équipe qui l'a relu.
  Un changement cassant dont le guide n'est pas publié (encore en revue, ou rejeté) est signalé « guide de migration non
  publié », jamais présenté comme vérifié ; un changement compatible n'appelle ni guide ni signalement (FR-301). Le guide
  porte la date de sa relecture et passe « ancien » au-delà du seuil d'ancienneté de l'instance, celui des pages du
  portail (NFR-03, Q1). La page « Changements » existe aussi en Markdown pour les agents, tirée du même document : les
  mêmes changements, le même classement et les mêmes guides (FR-201, Q2).

  Background:
    Given acme-orders v2.4.1 d'orders-team, en vigueur
    And le seuil d'ancienneté de l'instance est de 7 jours
    And la PR n°7 de « acme/orders-contracts » propose acme-orders v3.0.0, comparée le 2026-12-09 à 08:00, avec ces changements :
      | changement                     | opération        | clé                       | classement |
      | status perd la valeur PENDING  | getOrder         | GET /orders/{id}          | cassant    |
      | customerId devient obligatoire | createOrder      | POST /orders              | cassant    |
      | nouvelle opération             | getOrderTracking | GET /orders/{id}/tracking | compatible |
    And le guide de « customerId devient obligatoire » est encore en revue chez orders-team

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim lit sous « status perd la valeur PENDING » le guide publié, son avant / après et sa relecture datée
    Given le guide « status sans PENDING » de « status perd la valeur PENDING », tiré de l'exemple vérifié « commande en attente », est publié par orders-team le 2026-12-08 avec ces appels :
      | avant | if (order.Status == OrderStatus.PENDING) ShowSpinner();                                     |
      | après | if (order.Status is OrderStatus.CREATED or OrderStatus.AWAITING_PAYMENT) ShowSpinner(); |
    When Karim ouvre la page « Changements » d'acme-orders le 2026-12-09
    Then sous « status perd la valeur PENDING », le guide « status sans PENDING » montre l'avant (v2.4.1) « if (order.Status == OrderStatus.PENDING) ShowSpinner(); » et l'après (v3.0.0) « if (order.Status is OrderStatus.CREATED or OrderStatus.AWAITING_PAYMENT) ShowSpinner(); »
    And la mention « relu par orders-team le 2026-12-08 » accompagne le guide de « status perd la valeur PENDING »

  @AC-02 @error-case
  Scenario: S2_Karim voit « guide de migration non publié » sous « customerId devient obligatoire », sans avant / après ni relecture
    When Karim ouvre la page « Changements » d'acme-orders le 2026-12-09
    Then la page montre « guide de migration non publié » sous « customerId devient obligatoire »
    And aucun avant / après ni aucune mention « relu » n'est affiché pour « customerId devient obligatoire »

  @AC-03 @edge-case
  Scenario: S3_Karim ne voit ni guide ni signalement sous la « nouvelle opération » compatible de suivi de livraison
    When Karim ouvre la page « Changements » d'acme-orders le 2026-12-09
    Then aucun guide ni signalement « guide de migration non publié » n'apparaît sous « nouvelle opération »

  @AC-04 @edge-case
  Scenario: S4_Karim voit le guide de « status perd la valeur PENDING » relu le 2026-10-01 signalé ancien au-delà d'un seuil de 30 jours
    Given le seuil d'ancienneté de l'instance est de 30 jours
    And le guide « status sans PENDING » de « status perd la valeur PENDING », tiré de l'exemple vérifié « commande en attente », est publié par orders-team le 2026-10-01 avec ces appels :
      | avant | if (order.Status == OrderStatus.PENDING) ShowSpinner();                                     |
      | après | if (order.Status is OrderStatus.CREATED or OrderStatus.AWAITING_PAYMENT) ShowSpinner(); |
    When Karim ouvre la page « Changements » d'acme-orders le 2026-12-09
    Then la date de relecture 2026-10-01 est affichée sous « status perd la valeur PENDING »
    And le guide de « status perd la valeur PENDING » est signalé comme ancien

  @AC-05 @happy-path
  Scenario: S5_L'agent de Karim lit dans le Markdown de la page « Changements » les mêmes changements, classements et guides que la page
    Given le guide « status sans PENDING » de « status perd la valeur PENDING », tiré de l'exemple vérifié « commande en attente », est publié par orders-team le 2026-12-08 avec ces appels :
      | avant | if (order.Status == OrderStatus.PENDING) ShowSpinner();                                     |
      | après | if (order.Status is OrderStatus.CREATED or OrderStatus.AWAITING_PAYMENT) ShowSpinner(); |
    When l'agent de Karim lit le Markdown de la page « Changements » d'acme-orders le 2026-12-09
    Then il y trouve les mêmes trois changements que la page, avec le même classement cassant ou compatible
    And il y trouve le guide « status sans PENDING » avec son avant / après et « relu par orders-team le 2026-12-08 », comme sur la page
    And il y trouve « guide de migration non publié » sous « customerId devient obligatoire », comme sur la page
