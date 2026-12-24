@migration-guides
Feature: Inès relit, corrige puis accepte ou rejette le guide de migration proposé pour chaque changement cassant de sa nouvelle version

  Inès, propriétaire d'acme-payments chez payments-team, relit le guide de migration que Foundry propose dans la revue de
  son équipe pour chaque changement cassant d'une version proposée (FR-304) : un avant / après de l'appel en C#, écrit
  avec les noms du client .NET que génère Kiota (FR-410), tiré du diff et des seuls exemples vérifiés, jamais d'une
  valeur de trafic brute (NFR-02). Elle corrige son explication puis l'accepte, ce qui le publie relu par son équipe et
  daté, ou le rejette : rien n'est publié sans son accord, et une autre équipe ne voit aucun guide avant. Un changement
  compatible n'a pas de guide. Le guide proposé est déterministe : aucune IA ne le rédige (Q1). Un changement cassant
  qu'aucun exemple vérifié n'illustre reçoit son guide sans appel (Q3).

  Background:
    Given acme-payments v2.4.1 de payments-team, en vigueur
    And l'exemple vérifié « remboursement partiel » de refunds.create, relu par Inès et rejoué avec succès dans Microcks, a pour requête POST /payments/pay-7731/refunds avec le corps {"amount":1250,"merchantReference":"CHK-20931","reason":"duplicate"}
    And l'exemple vérifié « annulation » de refunds.cancel, relu par Inès et rejoué avec succès dans Microcks, a pour requête DELETE /payments/pay-7731/refunds/rf-1042
    And la PR n°42 de « acme/payments-contracts » propose acme-payments v3.0.0, comparée le 2026-12-09 à 09:50, avec ces changements :
      | opération      | clé                                             | partie  | emplacement | genre     | signe   | classement |
      | refunds.create | POST /payments/{paymentId}/refunds              | request | body.reason | required  | added   | breaking   |
      | refunds.list   | GET /payments/{paymentId}/refunds               | request | query.since | parameter | added   | compatible |
      | refunds.cancel | DELETE /payments/{paymentId}/refunds/{refundId} |         |             | operation | removed | breaking   |

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_payments-team trouve dans sa revue un guide avant / après en C# pour « reason » de refunds.create, aux seules valeurs de l'exemple vérifié
    When payments-team ouvre sa revue de la nouvelle version d'acme-payments
    Then un guide est proposé pour le changement de « reason » de refunds.create avec un appel C# client.Payments["…"].Refunds.PostAsync avant et après
    And l'appel après porte reason = "duplicate" et merchantReference "CHK-20931" tirés de l'exemple vérifié « remboursement partiel »
    And l'appel avant ne porte pas reason
    And aucune valeur du trafic de recette n'y figure

  @AC-02 @edge-case
  Scenario: S2_payments-team ne trouve aucun guide pour le paramètre facultatif « since » ajouté à refunds.list
    When payments-team ouvre sa revue de la nouvelle version d'acme-payments
    Then aucun guide n'est proposé pour le changement de « since » de refunds.list

  @AC-03 @happy-path
  Scenario: S3_Inès corrige puis accepte le guide de « reason », publié avec sa relecture datée
    Given payments-team a ouvert sa revue de la nouvelle version d'acme-payments
    When Inès corrige l'explication du guide de « reason » de refunds.create en « Envoyez désormais reason : duplicate, fraud ou customer_request. » puis l'accepte le 2026-12-10
    Then le guide publié de « reason » de refunds.create porte l'explication « Envoyez désormais reason : duplicate, fraud ou customer_request. »
    And il porte « relu par payments-team le 2026-12-10 »
    And une seconde relecture de ce guide est refusée : sa relecture est définitive

  @AC-04 @error-case
  Scenario: S4_Inès rejette le guide de la suppression de refunds.cancel, rien n'est publié et Karim n'en voit aucun
    Given le guide proposé pour la suppression de refunds.cancel est en attente de relecture dans la revue de payments-team
    When Inès le rejette le 2026-12-10
    Then aucun guide n'est publié pour la suppression de refunds.cancel
    And le changement reste « guide de migration non publié » dans la revue de payments-team
    And Karim, de checkout-team, ne voit aucun guide sur la suppression de refunds.cancel
    And Karim, de checkout-team, ne peut relire aucun guide d'acme-payments
    And Karim, Lecteur de payments-team, ne peut relire aucun guide d'acme-payments

  @AC-05 @edge-case
  Scenario: S5_le guide de refunds.create ne reprend jamais l'IBAN réel du trafic de recette, ni proposé ni publié
    Given l'exemple « capture-recette » de refunds.create, tiré du trafic de recette et jamais vérifié dans Microcks, a pour requête POST /payments/pay-7731/refunds avec le corps {"amount":1250,"iban":"FR7630006000011234567890189","reason":"duplicate"}
    When Foundry propose le guide du changement de « reason » de refunds.create
    And Inès accepte ce guide le 2026-12-10
    Then l'IBAN « FR7630006000011234567890189 » n'apparaît ni dans le guide proposé ni dans le guide publié
    And seules les valeurs de l'exemple vérifié « remboursement partiel » y figurent

  @edge-case
  Scenario Outline: S6_l'appel du guide écrit l'identifiant du chemin selon le type que lui donne le contrat
    Given le contrat en vigueur donne à paymentId de refunds.create le type <type>, et l'exemple vérifié « remboursement partiel » la valeur <identifiant>
    When payments-team ouvre sa revue de la nouvelle version d'acme-payments
    Then les appels avant et après du guide de « reason » de refunds.create commencent par <appel>

    Examples:
      | type        | identifiant                          | appel                                                                                        |
      | integer     | 42                                   | await client.Payments[42].Refunds.PostAsync(                                                 |
      | string uuid | 7b0a6c1e-3f52-4d18-9c40-1f2e3d4c5b6a | await client.Payments[Guid.Parse("7b0a6c1e-3f52-4d18-9c40-1f2e3d4c5b6a")].Refunds.PostAsync( |
      | string      | 42                                   | await client.Payments["42"].Refunds.PostAsync(                                               |

  @edge-case
  Scenario: S7_l'appel du guide écrit un UUID du corps selon le type que lui donne le contrat
    Given le contrat en vigueur donne à merchantReference du corps de refunds.create le type string uuid, et l'exemple vérifié « remboursement partiel » la valeur 7b0a6c1e-3f52-4d18-9c40-1f2e3d4c5b6a
    When payments-team ouvre sa revue de la nouvelle version d'acme-payments
    Then les appels avant et après du guide de « reason » de refunds.create contiennent MerchantReference = Guid.Parse("7b0a6c1e-3f52-4d18-9c40-1f2e3d4c5b6a")

  Scenario: S8_un Lecteur de l'équipe à qui l'API est confiée relit ses guides
    Given le guide proposé pour la suppression de refunds.cancel est en attente de relecture dans la revue de payments-team
    When Karim, Lecteur de payments-team à qui acme-payments est confiée, le rejette le 2026-12-10
    Then aucun guide n'est publié pour la suppression de refunds.cancel
    And le changement reste « guide de migration non publié » dans la revue de payments-team
    When Foundry propose le guide du changement de « reason » de refunds.create
    And Karim, Lecteur de payments-team à qui acme-payments est confiée, accepte ce guide le 2026-12-10
    Then le guide publié de « reason » de refunds.create porte l'explication « Envoyez désormais reason. »
