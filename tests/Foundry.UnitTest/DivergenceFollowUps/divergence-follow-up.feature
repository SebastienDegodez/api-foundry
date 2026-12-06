@divergence-follow-up
Feature: Donner une suite graduée à un écart

  Inès, propriétaire du contrat Order API, décide si un écart vient d'un contrat en retard ou d'une implémentation
  suspecte, et la suite suit la règle de son équipe : ignorer, signaler ou exiger une décision (E2.6) ; « contrat en
  retard » propose une PR qui corrige le contrat, opérations documentées seules ou ajout des nouvelles (E2.13) ;
  « implémentation suspecte » propose de lancer le test Microcks de l'opération, sans toucher au contrat (E2.10).
  Chaque décision est tracée au journal avec son auteur (principe 1), et Foundry ne fait jamais échouer le pipeline de
  l'application. Le patch réel du YAML est prouvé par les tests de foundry-infrastructure, la lecture du service dans
  un Microcks en conteneur par ceux de foundry-app.

  Background:
    Given Order API 1.3, dans le dépôt payments/order-api que l'administrateur lie à payments-team, dont « POST /orders » exige « customer » avec « customer.id » et « customer.email » et répond 201 avec « status » parmi PENDING et PAID, et dont « GET /orders/{orderId} » lit une commande
    And Microcks connaît le service d'Order API 1.3 sous l'identifiant « 6571a0c2e4b0f1d2a3c4b5d6 »
    And le flux « orders-svc » rattaché à Order API 1.3 par une ligne de .foundry/mappings.yaml

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Le contrat en retard sur SHIPPED, mode « documentées seulement » : la PR ajoute SHIPPED et ignore l'historique
    Given payments-team met à jour ses contrats en mode « documented-only »
    And le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 12 répondues avec le statut « SHIPPED », et 8 lectures de « /orders/O-1/history »
    When Inès juge le contrat en retard sur l'écart « 201 · status » de « POST /orders » d'Order API 1.3
    Then le journal de payments-team trace « contract-outdated » sur « 201 · status » de « POST /orders », décidé par Inès
    And la prévisualisation de la PR d'Order API 1.3 ajoute « "SHIPPED" » à l'enum de « 201 · status » de « POST /orders »
    And seule l'opération documentée « POST /orders » est modifiée : aucune opération n'est ajoutée
    And la PR peut être ouverte sur payments/order-api, branche main
    And la PR ouverte est tracée au journal des changements de contrat de payments-team, par Inès

  @AC-02 @happy-path
  Scenario: S2_En mode « ajouter les nouvelles », l'opération observée non documentée est ajoutée à la proposition
    Given payments-team met à jour ses contrats en mode « add-new »
    And Inès a confirmé le motif « /orders/{orderId}/history »
    And le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 12 répondues avec le statut « SHIPPED », et 8 lectures de « /orders/O-1/history »
    When Inès juge le contrat en retard sur l'écart « 201 · status » de « POST /orders » d'Order API 1.3
    Then la prévisualisation de la PR d'Order API 1.3 ajoute « "SHIPPED" » à l'enum de « 201 · status » de « POST /orders »
    And elle ajoute l'opération « GET /orders/{orderId}/history », avec le paramètre de chemin « orderId » et la réponse 200

  @AC-03 @happy-path
  Scenario: S3_L'implémentation suspecte sur customer.email : Foundry propose le test Microcks, le contrat reste inchangé
    Given le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 37 sans « customer.email »
    When Inès juge l'implémentation suspecte sur l'écart « request · customer.email » de « POST /orders » d'Order API 1.3
    Then le journal de payments-team trace « implementation-suspect » sur « request · customer.email » de « POST /orders », décidé par Inès
    And Foundry propose de lancer le test Microcks de « POST /orders » d'Order API 1.3, service « 6571a0c2e4b0f1d2a3c4b5d6 »
    And le contrat d'Order API 1.3 reste inchangé : aucune modification n'est proposée

  @AC-02 @rules
  Scenario: S11_Une opération non documentée n'entre qu'avec un écart retenu, et sur un motif confirmé
    Given payments-team met à jour ses contrats en mode « add-new »
    And le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 12 répondues avec le statut « SHIPPED », et 8 lectures de « /orders/O-1/history »
    When Inès juge l'implémentation suspecte sur l'écart « 201 · status » de « POST /orders » d'Order API 1.3
    Then le contrat d'Order API 1.3 reste inchangé : aucune modification n'est proposée
    When Inès juge le contrat en retard sur l'écart « 201 · status » de « POST /orders » d'Order API 1.3
    Then la prévisualisation de la PR d'Order API 1.3 ajoute « "SHIPPED" » à l'enum de « 201 · status » de « POST /orders »
    And aucune opération n'est ajoutée : la prévisualisation dit que « GET /orders/{orderId}/history » attend la confirmation de son motif de chemin

  @AC-04 @happy-path
  Scenario: S4_En mode par défaut, une alerte par écart non ignoré, aucune PR, aucun pipeline en échec
    Given payments-team règle la règle « header-not-declared » sur « ignore »
    And le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 37 sans « customer.email », 12 répondues avec le statut « SHIPPED », 2 répondues 202, toutes avec l'en-tête « x-request-id »
    When Foundry détecte les écarts de payments-team
    Then la suite des écarts de « POST /orders » d'Order API 1.3 est :
      | écart                     | règle                 | traitement       | alerte | PR        |
      | request · customer.email  | required-field-absent | require-decision | oui    | on-demand |
      | 201 · header x-request-id | header-not-declared   | ignore           | non    | none      |
      | 201 · status              | value-outside-enum    | require-decision | oui    | on-demand |
      | 202                       | status-not-declared   | signal           | oui    | on-demand |
    And payments-team compte 3 alertes
    And aucune PR n'est ouverte et aucun pipeline n'échoue

  @AC-04 @rules
  Scenario Outline: S5_Le mode de suite, de l'équipe ou de l'API, décide de l'alerte et de la PR
    Given payments-team suit ses écarts en mode « <équipe> »
    And Order API 1.3 suit ses écarts en mode « <API> »
    And le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 12 répondues avec le statut « SHIPPED », les 28 autres avec « PAID »
    When Foundry détecte les écarts de payments-team
    Then l'écart « 201 · status » de « POST /orders » donne une alerte « <alerte> » et une PR « <PR> »
    And la prévisualisation de la PR d'Order API 1.3, sans que personne n'ait jugé, corrige <corrigés> écart

    Examples:
      | équipe             | API                | alerte | PR         | corrigés |
      | alert-pr-on-demand | -                  | oui    | on-demand  | 0        |
      | alert-and-pr       | -                  | oui    | with-alert | 1        |
      | alert-pr-on-demand | pr-only            | non    | only       | 1        |
      | pr-only            | alert-pr-on-demand | oui    | on-demand  | 0        |

  @AC-04 @rules
  Scenario: S6_Ignorer une règle pour l'API éteint ses alertes, et redécider la rallume
    Given le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 12 répondues avec le statut « SHIPPED », les 28 autres avec « PAID »
    When Inès ignore la règle de l'écart « 201 · status » de « POST /orders » d'Order API 1.3
    Then le journal de payments-team trace « rule-ignored » sur « 201 · status » de « POST /orders », décidé par Inès
    And l'écart « 201 · status » de « POST /orders » donne une alerte « non » et une PR « none »
    And payments-team compte 0 alertes
    When Inès juge le contrat en retard sur l'écart « 201 · status » de « POST /orders » d'Order API 1.3
    Then l'écart « 201 · status » de « POST /orders » donne une alerte « oui » et une PR « on-demand »

  @AC-01 @rules
  Scenario: S7_Une décision répétée n'est pas tracée deux fois, et le journal est borné
    Given le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 12 répondues avec le statut « SHIPPED », les 28 autres avec « PAID »
    When Inès juge le contrat en retard sur l'écart « 201 · status » de « POST /orders » d'Order API 1.3
    And Inès juge le contrat en retard sur l'écart « 201 · status » de « POST /orders » d'Order API 1.3
    Then le journal de payments-team tient 1 décision
    Given le journal de payments-team, borné à 10 décisions, en tient déjà 10
    When Inès juge l'implémentation suspecte sur l'écart « 201 · status » de « POST /orders » d'Order API 1.3
    Then la décision est refusée : « DivergenceDecisionsFull », rien n'est écrit

  @AC-03 @isolation
  Scenario: S8_Seule l'équipe propriétaire décide d'un écart de son API
    Given le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 12 répondues avec le statut « SHIPPED », les 28 autres avec « PAID »
    And le Collector de shop-team exporte les mêmes créations de commande de « orders-svc »
    When Karim, de shop-team, juge le contrat en retard sur l'écart « 201 · status » de « POST /orders » d'Order API 1.3
    Then la décision est refusée : « DivergenceNotFound », rien n'est écrit
    When Karim, de shop-team, demande le test Microcks de « POST /orders » d'Order API 1.3
    Then la demande est refusée : « DivergenceNotFound »
    When Karim, de shop-team, demande la prévisualisation de la PR d'Order API 1.3
    Then la demande est refusée : « DivergenceNotFound »

  @AC-01 @rules
  Scenario: S10_Une décision sur un écart que Foundry ne voit pas est refusée
    Given le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 37 sans « customer.email », 12 répondues avec le statut « SHIPPED », 2 répondues 202, toutes avec l'en-tête « x-request-id »
    When Inès juge le contrat en retard sur l'écart « 201 · total » de « POST /orders » d'Order API 1.3
    Then la décision est refusée : « DivergenceNotFound », rien n'est écrit

  @AC-01 @hostile
  Scenario: S9_Une valeur qu'on ne peut pas nommer n'entre jamais dans le contrat
    Given le Collector de payments-team exporte 3 créations de commande de « orders-svc » répondues avec un statut de 80 caractères
    When Inès juge le contrat en retard sur l'écart « 201 · status » de « POST /orders » d'Order API 1.3
    Then la prévisualisation de la PR d'Order API 1.3 laisse « 201 · status » en l'état : « values-withheld »
    And aucune modification n'est proposée
    And le statut de 80 caractères ne figure ni dans le journal ni dans la prévisualisation
