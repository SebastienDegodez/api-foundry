@partner-masks
Feature: Inès masque aux partenaires une opération, un champ ou un exemple d'acme-payments

  L'équipe propriétaire d'une API ouverte à des entreprises partenaires leur masque ce qui doit rester interne, sans second
  contrat (FR-602). Un masque vaut pour tous les partenaires (Q1), se lève, et chaque masque ou levée est tracé comme une
  ouverture (Q3). Un champ que la requête exige ne se masque pas (Q2). La vue des partenaires est écrite sans ce qui est
  masqué : ni la page, ni le Markdown, ni l'index, ni la recherche n'en montrent rien, et une opération masquée répond comme
  une opération inexistante (NFR-07, Q5). La vue interne ne change pas.

  Background:
    Given Lumen Bank et Orion Credit sont des entreprises partenaires de la plateforme
    And acme-payments v2.3.0 de payments-team décrit payments.get, refunds.create, methods.list et methods.delete
    And les exemples relus et rejoués de refunds.create « remboursement-partiel-25-eur » (201), « 404 PAYMENT_NOT_FOUND » (404) et « 422 AMOUNT_EXCEEDS_PAYMENT » (422)
    And Inès, de payments-team, a ouvert acme-payments à Lumen Bank le 2026-12-13 à 10:00

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Inès masque methods.delete : la décision est tracée au journal comme une ouverture
    When Inès, de payments-team, masque l'opération « DELETE /methods/{id} » le 2026-12-14 à 10:05
    Then le journal de décisions d'acme-payments porte la ligne « Inès · masque methods.delete · 2026-12-14 10:05 »
    And le journal de décisions de payments-team porte la ligne « Inès a masqué methods.delete aux partenaires (acme-payments) · 2026-12-14 »
    And l'onglet d'acme-payments montre methods.delete parmi ce qui est masqué, et ne propose plus de le masquer

  @AC-02 @happy-path
  Scenario: S2_Un champ masqué de la réponse n'est ni dans la page ni dans le Markdown que lit Léa
    Given Léa lit sur la page de payments.get la description « Lit un paiement, avec son internalRiskScore. »
    When Inès, de payments-team, masque le champ « internalRiskScore » de la réponse 200 de « GET /payments/{id} » le 2026-12-14 à 10:05
    Then ni la page ni le Markdown de payments.get que lit Léa ne portent « internalRiskScore »
    And le journal de décisions d'acme-payments porte la ligne « Inès · masque internalRiskScore de payments.get (réponse 200) · 2026-12-14 10:05 »

  @AC-03 @error-case
  Scenario: S3_Un champ masqué est introuvable par la recherche partenaire
    Given Léa trouve « internalNote » au portail partenaire, un champ de refunds.create
    When Inès, de payments-team, masque le champ « internalNote » de la requête de « POST /refunds » le 2026-12-14 à 10:05
    Then Léa ne trouve rien pour « internalNote », comme pour « xyzzy »
    And la page de refunds.create que lit Léa ne montre que les champs « amount, currency, customer, customer.email, customer.segment »

  @AC-04 @happy-path
  Scenario: S4_Un exemple masqué disparaît, les autres restent
    When Inès, de payments-team, masque l'exemple « 422 AMOUNT_EXCEEDS_PAYMENT » de « POST /refunds » le 2026-12-14 à 10:05
    Then la page et le Markdown de refunds.create que lit Léa montrent « remboursement-partiel-25-eur » et « 404 PAYMENT_NOT_FOUND »
    And ni l'un ni l'autre ne montre « 422 AMOUNT_EXCEEDS_PAYMENT »

  @AC-05 @error-case
  Scenario: S5_Une opération masquée répond comme une opération inexistante
    When Inès, de payments-team, masque l'opération « DELETE /methods/{id} » le 2026-12-14 à 10:05
    Then la page et le Markdown de methods.delete répondent « Page introuvable » à Léa, comme ceux de methods.purge
    And Léa ne trouve rien pour « methods.delete », comme pour « methods.purge »
    And ni l'index du portail partenaire ni la page d'acme-payments ne citent « methods.delete » ni « DELETE »

  @Q1 @edge-case
  Scenario: S6_Un masque vaut pour chaque entreprise, y compris celle à qui l'API est ouverte après
    Given Inès, de payments-team, masque l'opération « DELETE /methods/{id} » le 2026-12-14 à 10:05
    When Inès, de payments-team, ouvre acme-payments à Orion Credit le 2026-12-15 à 09:00
    Then une personne d'Orion Credit lit methods.list et obtient « Page introuvable » pour methods.delete

  @Q2 @error-case
  Scenario Outline: S7_Un champ que la requête exige ne se masque pas
    When Inès, de payments-team, tente de masquer le champ « <champ> » à la place « <place> » de « <opération> »
    Then le masque est refusé avec « <raison> »
    And rien n'est masqué dans acme-payments

    Examples:
      | champ          | place | opération          | raison                                                    |
      | amount         | body  | POST /refunds      | le champ amount est requis par la requête de refunds.create |
      | customer.email | body  | POST /refunds      | le champ customer.email est requis                        |
      | id             | path  | GET /payments/{id} | le champ id est requis par la requête de payments.get     |
      | amount         | query | POST /refunds      | n'a pas cet élément de POST /refunds à masquer            |
      | amount         | body  | POST /purge        | n'a pas cet élément de POST /purge à masquer              |

  @Q3 @happy-path
  Scenario: S8_Inès lève le masque : la levée est tracée et Léa revoit l'opération
    Given Inès, de payments-team, masque l'opération « DELETE /methods/{id} » le 2026-12-14 à 10:05
    When Inès, de payments-team, lève le masque de l'opération « DELETE /methods/{id} » le 2026-12-15 à 09:00
    Then le journal de décisions d'acme-payments porte la ligne « Inès · lève le masque de methods.delete · 2026-12-15 09:00 »
    And Léa trouve « methods.delete » au portail partenaire et en lit la page

  @edge-case
  Scenario: S9_Masquer un champ masque ce qu'il porte
    When Inès, de payments-team, masque le champ « customer » de la requête de « POST /refunds » le 2026-12-14 à 10:05
    Then la page de refunds.create que lit Léa ne montre que les champs « amount, currency, internalNote »
    And Léa ne trouve rien pour « segment », comme pour « xyzzy »

  @edge-case
  Scenario: S10_Un masque survit à une nouvelle version du contrat, dont le champ masqué devient requis
    Given Inès, de payments-team, masque l'opération « DELETE /methods/{id} » le 2026-12-14 à 10:05
    And Inès, de payments-team, masque le champ « internalNote » de la requête de « POST /refunds » le 2026-12-14 à 10:06
    When acme-payments passe en v3.0.0, où methods.delete devient « DELETE /payment-methods/{methodId} » et internalNote est requis
    Then la page et le Markdown de methods.delete répondent « Page introuvable » à Léa, comme ceux de methods.purge
    And la page de refunds.create que lit Léa ne montre que les champs « amount, currency, customer, customer.email, customer.segment »
    And l'onglet d'acme-payments dit à Inès que « internalNote » est désormais requis

  @edge-case
  Scenario: S11_Un masque sans objet ne cache rien et se lève
    Given Inès, de payments-team, masque l'opération « DELETE /methods/{id} » le 2026-12-14 à 10:05
    When acme-payments passe en v3.0.0, sans methods.delete
    Then l'onglet d'acme-payments dit à Inès que le masque de methods.delete est sans objet
    And Inès, de payments-team, lève le masque de l'opération « DELETE /methods/{id} » le 2026-12-15 à 09:00
    And rien n'est masqué dans acme-payments

  @edge-case
  Scenario: S12_Une description du contrat qui nomme ce qui est masqué n'est plus montrée
    Given Léa lit la description « Les paiements. Utilisez methods.delete pour retirer un moyen de paiement. » d'acme-payments
    When Inès, de payments-team, masque l'opération « DELETE /methods/{id} » le 2026-12-14 à 10:05
    Then la page d'acme-payments que lit Léa n'a plus de description
    And celle de methods.list reste « Liste les moyens de paiement. »

  @FR-601 @error-case
  Scenario: S13_Seul un administrateur de l'espace propriétaire masque
    When Karim, de checkout-team, tente de masquer l'opération « DELETE /methods/{id} »
    Then le masque est refusé avec « réservé à l'équipe propriétaire »
    When Karim, Lecteur de payments-team, tente de masquer l'opération « DELETE /methods/{id} »
    Then le masque est refusé avec « il vous manque le droit « Partenaires : Gérer » »
    When Karim, de payments-team, tente de masquer l'opération « DELETE /methods/{id} »
    Then le masque est refusé avec « il vous manque le droit « Partenaires : Gérer » »
    When Léa, de Lumen Bank, tente de masquer l'opération « DELETE /methods/{id} »
    Then le masque est refusé avec « réservé à l'équipe propriétaire »
    And rien n'est masqué dans acme-payments

  @edge-case
  Scenario: S14_Deux personnes qui masquent la même opération ensemble ne laissent qu'une décision
    When Inès et Lucas, de payments-team, masquent au même instant l'opération « DELETE /methods/{id} »
    Then le journal de décisions d'acme-payments ne porte qu'une ligne de masque

  @edge-case
  Scenario: S15_La vue publique d'une API ne montre pas ce qui est masqué, la vue interne ne change pas
    Given acme-payments est publique
    When Inès, de payments-team, masque l'opération « DELETE /methods/{id} » le 2026-12-14 à 10:05
    And Inès, de payments-team, masque le champ « internalNote » de la requête de « POST /refunds » le 2026-12-14 à 10:06
    Then le Markdown d'acme-payments lu sans connexion ne cite ni « methods.delete » ni « internalNote »
    And la page, le Markdown et la recherche internes de payments-team montrent toujours methods.delete et internalNote

  @edge-case
  Scenario: S16_Un champ masqué qui change de place reste masqué
    Given Inès, de payments-team, masque le champ « internalNote » de la requête de « POST /refunds » le 2026-12-14 à 10:05
    When acme-payments passe en v3.0.0, où internalNote est un paramètre de l'adresse de refunds.create
    Then la page de refunds.create que lit Léa ne montre que les champs « amount, currency, customer, customer.email, customer.segment »
    And Léa ne trouve rien pour « internalNote », comme pour « xyzzy »
    And l'onglet d'acme-payments dit à Inès que le masque de « internalNote » cache encore le champ
