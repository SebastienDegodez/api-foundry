@partner-changes
Feature: Léa Martin est prévenue dans son portail d'un changement cassant d'acme-payments, avec le guide publié

  Quand l'équipe propriétaire publie le guide de migration relu d'un changement cassant, chaque entreprise à qui l'API est
  ouverte le lit dans son portail : un avis daté du jour de la publication, qui mène à la page « Changements » (FR-609).
  Le partenaire n'y lit que la partie ouverte (FR-602) : un changement de ce qui est masqué n'existe pas pour lui, et un guide
  qui nommerait un champ masqué, une équipe, un service ou un dépôt est retenu (FR-607), comme celui qui nommerait une autre
  entreprise partenaire ou une API qui n'est pas ouverte à la sienne : elle ne lui est jamais révélée (NFR-07).

  Background:
    Given Lumen Bank et Norda Bank sont des entreprises partenaires de la plateforme
    And acme-payments v2.3.0 de payments-team, dont refunds.create est appelé par checkout-service
    And Inès, de payments-team, a ouvert acme-payments à Lumen Bank le 2026-12-10
    And Inès, de payments-team, masque aux partenaires le champ « internalRiskScore » de la réponse 201 de refunds.create
    And la PR n°42 de « acme/payments-contracts » propose acme-payments v3.0.0 avec ces changements :
      | opération       | clé                   | partie  | emplacement            | genre    | valeur | signe   | classement |
      | refunds.create  | POST /refunds         | request | body.reason            | required |        | added   | breaking   |
      | refunds.create  | POST /refunds         | 201     | body.internalRiskScore | type     | string | added   | breaking   |
      | refunds.create  | POST /refunds         | request | body.note              | property |        | added   | compatible |
      | methods.delete  | DELETE /methods/{id}  |         |                        | operation |       | removed | breaking   |
    And acme-billing, de billing-team, n'est ouverte à personne, et acme-cards, de cards-team, est privée, son contrat dans « acme/cards-contracts »

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Léa Martin voit l'avis daté du guide publié, qui nomme l'API et l'opération
    Given payments-team publie le guide de « body.reason » de refunds.create le 2026-12-15
    When Léa Martin ouvre le portail de Lumen Bank
    Then elle voit un seul avis : « Changement cassant sur acme-payments · refunds.create · 2026-12-15 »

  @AC-02 @happy-path
  Scenario: S2_la page « Changements » montre le changement ouvert et son guide, sans nom interne
    Given le guide publié de « body.reason » de refunds.create, relu le 2026-12-15, montre avant « new RefundRequest { Amount = 1250 } » et après « new RefundRequest { Amount = 1250, Reason = RefundReason.CustomerRequest } »
    And payments-team publie le guide de « body.internalRiskScore » de refunds.create le 2026-12-16
    And payments-team annonce la v2.3.0 servie jusqu'au 2027-03-31
    When Léa Martin ouvre la page « Changements » d'acme-payments
    Then elle lit un seul changement : « reason devient obligatoire dans refunds.create »
    And son guide montre avant « new RefundRequest { Amount = 1250 } » et après « new RefundRequest { Amount = 1250, Reason = RefundReason.CustomerRequest } »
    And elle lit « relu par l'équipe propriétaire le 2026-12-15 » et « v2.3.0 servie jusqu'au 2027-03-31 »
    And le document de Lumen Bank ne porte ni « payments-team », ni « checkout-service », ni « payments-contracts », ni « internalRiskScore », ni « 1240 »

  @AC-03 @edge-case
  Scenario: S3_un changement limité à un champ masqué ne prévient personne
    Given payments-team publie le guide de « body.reason » de refunds.create le 2026-12-15
    And payments-team publie le guide de « body.internalRiskScore » de refunds.create le 2026-12-16
    When Léa Martin ouvre le portail de Lumen Bank
    Then elle voit un seul avis : « Changement cassant sur acme-payments · refunds.create · 2026-12-15 »

  @AC-04 @error-case
  Scenario: S4_Ana Silva, à qui l'API n'est pas ouverte, n'est pas prévenue
    Given payments-team publie le guide de « body.reason » de refunds.create le 2026-12-15
    When Ana Silva ouvre le portail de Norda Bank
    Then elle ne voit aucun avis, et rien n'y cite acme-payments
    And la page « Changements » d'acme-payments lui répond « Page introuvable », comme celle d'une API qui n'existe pas

  @Q2 @edge-case
  Scenario: S5_tant que le guide n'est pas publié, ou s'il est rejeté, aucun avis
    Given payments-team rejette le guide de « body.reason » de refunds.create le 2026-12-15
    When Léa Martin ouvre le portail de Lumen Bank
    Then elle ne voit aucun avis
    And la page « Changements » d'acme-payments ne lui montre aucun changement

  @edge-case
  Scenario: S6_un masque posé après la publication retire l'avis, et sa levée le rend à sa date
    Given payments-team publie le guide de « body.internalRiskScore » de refunds.create le 2026-12-16
    And Inès lève le masque du champ « internalRiskScore » de la réponse 201 de refunds.create
    And Léa Martin voit un seul avis : « Changement cassant sur acme-payments · refunds.create · 2026-12-16 »
    When Inès, de payments-team, masque aux partenaires le champ « internalRiskScore » de la réponse 201 de refunds.create
    Then Léa Martin ne voit plus aucun avis

  @edge-case
  Scenario: S7_un changement d'une opération masquée n'existe pas pour le partenaire
    Given payments-team publie le guide du retrait de methods.delete le 2026-12-15
    And Léa Martin voit un seul avis : « Changement cassant sur acme-payments · methods.delete · 2026-12-15 »
    When Inès, de payments-team, masque aux partenaires l'opération methods.delete
    Then Léa Martin ne voit plus aucun avis

  @edge-case
  Scenario: S8_une entreprise à qui l'API est ouverte après la publication lit l'avis à la date du guide
    Given payments-team publie le guide de « body.reason » de refunds.create le 2026-12-15
    When Inès, de payments-team, ouvre acme-payments à Norda Bank le 2026-12-20
    Then Ana Silva voit un seul avis : « Changement cassant sur acme-payments · refunds.create · 2026-12-15 »

  @error-case
  Scenario Outline: S9_une API qui n'est plus ouverte ne laisse aucun avis
    Given payments-team publie le guide de « body.reason » de refunds.create le 2026-12-15
    When <événement>
    Then Léa Martin ne voit plus aucun avis
    And la page « Changements » d'acme-payments lui répond « Page introuvable », comme celle d'une API qui n'existe pas

    Examples:
      | événement                                  |
      | Inès ferme acme-payments à Lumen Bank      |
      | acme-payments devient privée               |

  @edge-case
  Scenario Outline: S10_un guide qui nomme ce qui est masqué ou interne est retenu, l'avis reste
    Given le guide publié de « body.reason » de refunds.create, relu le 2026-12-15, explique « <explication> » et montre après « <après> »
    When Léa Martin ouvre la page « Changements » d'acme-payments
    Then elle lit un seul changement : « reason devient obligatoire dans refunds.create »
    And l'explication est <explication lue> et le code est <code lu>

    Examples:
      | explication                                 | après                                | explication lue | code lu |
      | Envoyez reason.                             | Reason = RefundReason.Other          | montrée         | montré  |
      | Voyez internalRiskScore dans la réponse.    | Reason = RefundReason.Other          | retenue         | montré  |
      | checkout-service envoie déjà reason.        | Reason = RefundReason.Other          | retenue         | montré  |
      | Demandez à payments-team.                   | Reason = RefundReason.Other          | retenue         | montré  |
      | Voir le dépôt payments-contracts.           | Reason = RefundReason.Other          | retenue         | montré  |
      | Comme billing-team l'a fait.                | Reason = RefundReason.Other          | retenue         | montré  |
      | Comme ledger-team l'a fait.                 | Reason = RefundReason.Other          | retenue         | montré  |
      | Comme Norda Bank l'a demandé.               | Reason = RefundReason.Other          | retenue         | montré  |
      | Voir le portail /partners/norda-bank.       | Reason = RefundReason.Other          | retenue         | montré  |
      | Comme Lumen Bank l'a demandé.               | Reason = RefundReason.Other          | montrée         | montré  |
      | Utilisez plutôt acme-billing.               | Reason = RefundReason.Other          | retenue         | montré  |
      | Utilisez plutôt acme-cards.                 | Reason = RefundReason.Other          | retenue         | montré  |
      | Comme cards-team l'a fait.                  | Reason = RefundReason.Other          | retenue         | montré  |
      | Voir acme/cards-contracts.                  | Reason = RefundReason.Other          | retenue         | montré  |
      | Injectez ICheckoutService.                  | Reason = RefundReason.Other          | retenue         | montré  |
      | Injectez CheckoutService2.                  | Reason = RefundReason.Other          | retenue         | montré  |
      | Voir /docs/checkout%2Dservice.              | Reason = RefundReason.Other          | retenue         | montré  |
      | Implémentez IInternalRiskScore.             | Reason = RefundReason.Other          | retenue         | montré  |
      | Envoyez reason.                             | Partner = "norda-bank"               | montrée         | retenu  |
      | Envoyez reason.                             | InternalRiskScore = 3                | montrée         | retenu  |
      | Envoyez reason.                             | Requester = "checkout-service"       | montrée         | retenu  |

  @edge-case
  Scenario Outline: S11_le code d'un guide tiré d'un exemple que le partenaire ne lit pas est retenu
    Given le guide de « body.reason » de refunds.create, tiré <origine>, est publié le 2026-12-15
    When Léa Martin ouvre la page « Changements » d'acme-payments
    Then elle lit un seul changement : « reason devient obligatoire dans refunds.create »
    And l'explication est montrée et le code est retenu

    Examples:
      | origine                                     |
      | du trafic                                   |
      | d'un exemple masqué aux partenaires         |
      | d'un exemple dont l'origine n'est pas connue |

  @edge-case
  Scenario: S12_deux versions proposées donnent chacune leurs changements, un avis par jour et par opération
    Given payments-team publie le guide de « body.reason » de refunds.create le 2026-12-15
    And la PR n°57 propose aussi acme-payments v4.0.0, où refunds.create retire « body.reason », son guide publié le 2026-12-18
    When Léa Martin ouvre le portail de Lumen Bank
    Then elle voit les avis « Changement cassant sur acme-payments · refunds.create · 2026-12-18 » puis « Changement cassant sur acme-payments · refunds.create · 2026-12-15 »
    And la page « Changements » d'acme-payments lui montre la v4.0.0 puis la v3.0.0

  @edge-case
  Scenario: S13_un guide dont le changement a disparu de la proposition n'est plus montré
    Given payments-team publie le guide de « body.reason » de refunds.create le 2026-12-15
    When la PR n°42 est fermée sans être fusionnée
    Then Léa Martin ne voit plus aucun avis

  @edge-case
  Scenario: S14_une entreprise importée n'est pas prévenue tant que l'équipe propriétaire n'a pas confirmé l'ouverture
    Given payments-team publie le guide de « body.reason » de refunds.create le 2026-12-15
    When la plateforme importe Norda Bank avec acme-payments, que payments-team n'a pas encore confirmée
    Then Ana Silva ne voit aucun avis, et rien n'y cite acme-payments
    And la page « Changements » d'acme-payments lui répond « Page introuvable », comme celle d'une API qui n'existe pas

  @edge-case
  Scenario Outline: S15_un même guide se lit selon l'entreprise : ni une autre entreprise ni une API qui n'est pas ouverte à la sienne
    Given Inès, de payments-team, ouvre acme-payments à Norda Bank le 2026-12-10
    And acme-billing est ouverte à Norda Bank seule
    And Atlas Pay n'est plus une entreprise partenaire, et Norda Bank s'appelait Nordic Trust
    And le guide publié de « body.reason » de refunds.create, relu le 2026-12-15, explique « <explication> » et montre après « Reason = 1 »
    Then l'explication lue par Lumen Bank est <Lumen Bank> et par Norda Bank est <Norda Bank>

    Examples:
      | explication                       | Lumen Bank | Norda Bank |
      | Envoyez reason.                   | montrée    | montrée    |
      | Comme Norda Bank l'a demandé.     | retenue    | montrée    |
      | Comme Lumen Bank l'a demandé.     | montrée    | retenue    |
      | Voir le portail nordic-trust.     | retenue    | montrée    |
      | Comme Atlas Pay l'a demandé.      | retenue    | retenue    |
      | Utilisez plutôt acme-billing.     | retenue    | montrée    |
      | Comme billing-team l'a fait.      | retenue    | retenue    |

  @edge-case
  Scenario Outline: S16_l'avis d'une version fusionnée reste tant que l'ancienne est servie, même si une version suivante est proposée
    Given payments-team publie le guide de « body.reason » de refunds.create le 2026-12-15
    And la PR n°42 est fusionnée le 2026-12-20
    And la PR n°57 propose ensuite acme-payments v3.1.0, sans changement cassant
    And payments-team <fin de service>, et la v<en vigueur> est en vigueur le <jour>
    Then Léa Martin <avis> l'avis du 2026-12-15

    Examples:
      | fin de service                                | en vigueur | jour       | avis         |
      | annonce la v2.3.0 servie jusqu'au 2027-03-31  | 3.0.0      | 2027-03-31 | voit         |
      | annonce la v2.3.0 servie jusqu'au 2027-03-31  | 3.1.0      | 2027-03-31 | voit         |
      | annonce la v2.3.0 servie jusqu'au 2027-03-31  | 3.0.0      | 2027-04-01 | ne voit plus |
      | n'annonce aucune fin de service               | 2.3.0      | 2027-04-01 | voit         |
      | n'annonce aucune fin de service               | 3.0.0      | 2027-04-01 | voit         |
      | n'annonce aucune fin de service               | 3.0.1      | 2027-04-01 | voit         |
      | n'annonce aucune fin de service               | 3.1.0      | 2027-04-01 | voit         |

  @edge-case
  Scenario: S17_le partenaire lit qu'une version n'est que proposée, jusqu'à ce qu'elle soit fusionnée
    Given payments-team publie le guide de « body.reason » de refunds.create le 2026-12-15
    And la page « Changements » d'acme-payments dit à Léa Martin que la v3.0.0 est proposée
    When la PR n°42 est fusionnée le 2026-12-20
    Then la page « Changements » d'acme-payments ne dit plus que la v3.0.0 est proposée

  @error-case
  Scenario Outline: S18_quand Foundry ne peut pas lire les noms internes, tous les textes sont retenus, l'avis reste
    Given le guide publié de « body.reason » de refunds.create, relu le 2026-12-15, explique « Envoyez reason. » et montre après « Reason = 1 »
    When <source> ne se lisent plus
    Then Léa Martin voit un seul avis : « Changement cassant sur acme-payments · refunds.create · 2026-12-15 »
    And l'explication est retenue et le code est retenu

    Examples:
      | source                             |
      | les espaces d'équipe               |
      | les appels d'acme-billing          |
      | les décisions sur les espaces      |
      | les décisions d'une version suivante sur les espaces |

  @edge-case
  Scenario: S19_l'équipe propriétaire lit combien de changements publiés une entreprise ne lit pas, ou pas en entier
    Given le guide publié de « body.reason » de refunds.create, relu le 2026-12-15, explique « Demandez à payments-team. » et montre après « Reason = 1 »
    And Inès lit dans l'onglet « Partenaires » que 1 changement publié n'est pas lu en entier
    When payments-team publie le guide de « body.internalRiskScore » de refunds.create le 2026-12-16
    Then Inès lit dans l'onglet « Partenaires » que 2 changements publiés ne sont pas lus en entier
    And Karim, de checkout-team, ne lit pas ce nombre

  @edge-case
  Scenario: S20_les appels d'une API retirée du catalogue, même illisibles, ne retiennent rien
    Given le guide publié de « body.reason » de refunds.create, relu le 2026-12-15, explique « Envoyez reason. » et montre après « Reason = 1 »
    When les appels d'acme-legacy, qui n'est plus au catalogue, ne se lisent plus
    Then l'explication est montrée et le code est montré

  @edge-case
  Scenario: S21_un changement retenu pour deux entreprises compte une fois
    Given Inès, de payments-team, ouvre acme-payments à Norda Bank le 2026-12-10
    When le guide publié de « body.reason » de refunds.create, relu le 2026-12-15, explique « Demandez à payments-team. » et montre après « Reason = 1 »
    Then Inès lit dans l'onglet « Partenaires » que 1 changement publié n'est pas lu en entier

  @edge-case
  Scenario: S22_une API devenue privée n'est lue par aucune entreprise : rien n'y est compté
    Given le guide publié de « body.reason » de refunds.create, relu le 2026-12-15, explique « Demandez à payments-team. » et montre après « Reason = 1 »
    When acme-payments devient privée
    Then Inès ne lit aucun changement retenu dans l'onglet « Partenaires »

  @edge-case
  Scenario Outline: S22_un guide qui nomme un espace créé dans Foundry est retenu, par son identifiant ou par un nom qu'il porte ou a porté
    Given Nadia a créé l'espace « reglements », affiché « Équipe Encaissement », puis l'a renommé « Paiements »
    And le guide publié de « body.reason » de refunds.create, relu le 2026-12-15, explique « <explication> » et montre après « Reason = 1 »
    When Léa Martin ouvre la page « Changements » d'acme-payments
    Then l'explication est <explication lue> et le code est montré

    Examples:
      | explication                             | explication lue |
      | Envoyez reason.                         | montrée         |
      | Demandez à reglements.                  | retenue         |
      | Demandez à l'équipe encaissement.       | retenue         |
      | Vos paiements déjà faits ne changent pas. | retenue       |
