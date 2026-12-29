@public-catalogue
Feature: Un agent non connecté lit les API publiques, et seulement elles

  Chaque passe du catalogue, et chaque décision de visibilité, écrit la vue « public » : les API publiques seules, avec
  leur nom, leur version, leur protocole et leurs opérations, sans propriétaire, sans trafic, sans rien de propre à une
  équipe. Sans connexion, l'index `/llms.txt` et le Markdown d'une API se lisent dans cette vue seule ; une API qui n'y est
  pas répond comme une API inexistante.

  Background:
    Given acme-payments v2.3.0 de payments-team, avec les opérations refunds.create et payments.read, au catalogue
    And acme-ledger v1.0.0 de payments-team, avec l'opération entries.list, au catalogue
    And une passe du catalogue faite le 2026-12-20 à 08:10

  @AC-01 @happy-path
  Scenario: S1_Avant toute décision, aucune API n'est lisible sans connexion
    When un agent non connecté lit /llms.txt
    Then l'index ne cite ni acme-payments ni acme-ledger

  @AC-02 @walking-skeleton @happy-path
  Scenario: S2_Une API publique est lisible sans connexion, sans trafic ni nom d'équipe
    Given Inès rend acme-payments publique le 2026-12-20
    When un agent non connecté lit /llms.txt
    Then l'index cite acme-payments, version 2.3.0, avec l'adresse de son Markdown
    And l'index ne cite pas acme-ledger
    And le Markdown d'acme-payments lu sans connexion cite refunds.create et payments.read
    And le Markdown d'acme-payments lu sans connexion ne cite pas payments-team

  @AC-04 @error-case
  Scenario: S3_Sans connexion, une API interne répond comme une API inexistante
    Given Inès rend acme-payments publique le 2026-12-20
    When un agent non connecté lit le Markdown d'acme-ledger, puis celui d'acme-inexistante
    Then les deux lectures sont refusées avec la même réponse

  @AC-06 @happy-path
  Scenario: S4_Revenir en interne retire l'API de la vue publique
    Given Inès rend acme-payments publique le 2026-12-20
    And Inès rend acme-payments interne le 2026-12-22
    When un agent non connecté lit /llms.txt
    Then l'index ne cite ni acme-payments ni acme-ledger
    And le Markdown d'acme-payments lu sans connexion est refusé comme celui d'une API inexistante

  @AC-03 @edge-case
  Scenario: S5_Une API privée n'est jamais dans la vue publique
    Given Inès rend acme-payments privée le 2026-12-20
    When un agent non connecté lit /llms.txt
    Then l'index ne cite ni acme-payments ni acme-ledger

  @NFR-A02 @error-case
  Scenario Outline: S6_Sans connexion, un texte du contrat qui nomme l'interne n'est pas lisible, le reste de l'API demeure
    Given le contrat d'acme-payments écrit « <texte> » dans la description de refunds.create
    And acme-orders v1.0.0 de payments-team, avec l'opération orders.list, au catalogue
    And une passe du catalogue faite le 2026-12-20 à 08:20
    And Inès rend acme-payments publique le 2026-12-20
    And Inès rend acme-orders publique le 2026-12-20
    Then le Markdown d'acme-payments lu sans connexion cite refunds.create et payments.read
    And la description de refunds.create est <lue> sans connexion

    Examples:
      | texte                                 | lue     |
      | Rembourse un paiement.                | montrée |
      | Rembourse un achat d'acme-payments.   | montrée |
      | Rembourse une commande d'acme-orders. | montrée |
      | Demandez à payments-team.             | retenue |
      | Appelée par checkout-service.         | retenue |
      | Voir acme/payments-contracts.         | retenue |
      | Comme acme-ledger.                    | retenue |
      | Écrite avec Norda Bank.               | retenue |

  @NFR-A02 @error-case
  Scenario: S7_Quand Foundry ne peut pas lire les noms internes, aucun texte n'est lisible sans connexion, et la passe suivante les rend
    Given le contrat d'acme-payments écrit « Rembourse un paiement. » dans la description de refunds.create
    And Inès rend acme-payments publique le 2026-12-20
    And les noms des équipes ne se lisent plus
    And une passe du catalogue faite le 2026-12-20 à 08:20
    Then la description de refunds.create est retenue sans connexion
    And le Markdown d'acme-payments lu sans connexion cite refunds.create et payments.read
    When les noms des équipes se lisent de nouveau
    And une passe du catalogue faite le 2026-12-20 à 08:30
    Then la description de refunds.create est montrée sans connexion
