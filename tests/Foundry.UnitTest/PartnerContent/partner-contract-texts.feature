@partner-contract-texts
Feature: Un texte du contrat qui nomme ce qu'une entreprise ne doit pas lire est retenu pour elle seule

  acme-payments, de payments-team, est ouverte à Lumen Bank et à Norda Bank. Son contrat a été écrit pour l'interne : une
  description, un groupe, une valeur d'énumération ou le nom d'un exemple peut nommer une équipe, un service, un dépôt, une
  API ou une autre entreprise partenaire. Comme un guide de migration ou une licence, un tel texte n'est pas montré du tout à
  l'entreprise qui ne doit pas lire ce nom, sans qu'il lui soit dit (FR-607, NFR-07) ; l'équipe propriétaire lit combien
  de textes sont retenus. Un nom que l'API ouverte porte elle-même ne retient rien.

  Background:
    Given acme-payments v2.3.0, de payments-team, au contrat dans « acme/payments-contracts », est ouverte à Lumen Bank et à Norda Bank
    And acme-billing, de billing-team, n'est ouverte à personne, et checkout-service appelle acme-payments

  @walking-skeleton @error-case
  Scenario Outline: S1_Chaque texte du contrat qui nomme l'interne est retenu, le reste de la page demeure
    Given le contrat écrit « <texte> » dans <endroit>
    When une passe écrit les vues des partenaires
    Then Lumen Bank ne lit « <texte> » ni en page, ni en Markdown, ni dans l'index, ni par la recherche
    And Lumen Bank lit toujours refunds.create, son champ reason et sa réponse 201

    Examples:
      | endroit                                    | texte                               |
      | la description de l'API                    | Demandez à payments-team.           |
      | la licence                                 | Licence de billing-team             |
      | le groupe de l'opération                   | payments-team                       |
      | la description de l'opération              | Appelée par checkout-service.       |
      | l'accès de l'opération                     | apiKey header X-Checkout-Service    |
      | la description du champ                    | Voir acme/payments-contracts.       |
      | la valeur par défaut du champ              | checkout-service                    |
      | l'exemple du champ                         | payments-contracts                  |
      | une valeur du champ                        | CHECKOUT_SERVICE                    |
      | le motif du champ                          | ^(checkout-service)$                |
      | le format du champ                         | billing-team                        |
      | l'unité du champ                           | acme-billing                        |
      | la description de la réponse               | Comme acme-billing.                 |
      | la description d'un champ de la réponse    | Écrit par checkout-service.         |
      | le nom d'un exemple vérifié                | remboursement-checkout-service      |

  @edge-case
  Scenario Outline: S2_Un même texte se lit selon l'entreprise, et un nom que l'API ouverte porte ne retient rien
    Given le contrat écrit « <texte> » dans la description de l'opération
    When une passe écrit les vues des partenaires
    Then la description de refunds.create est <Lumen Bank> pour Lumen Bank et <Norda Bank> pour Norda Bank

    Examples:
      | texte                                 | Lumen Bank | Norda Bank |
      | Rembourse un paiement.                | montrée    | montrée    |
      | Rembourse un achat d'acme-payments.   | montrée    | montrée    |
      | Écrite avec Norda Bank.               | retenue    | montrée    |
      | Écrite avec Lumen Bank.               | montrée    | retenue    |
      | Demandez à payments-team.             | retenue    | retenue    |
      | Demandez à l'équipe refunds.          | montrée    | montrée    |

  @error-case
  Scenario: S3_Quand Foundry ne peut pas lire les noms internes, aucun texte ne sort, et la passe suivante les rend
    Given le contrat écrit « Rembourse un paiement. » dans la description de l'opération
    And les noms des équipes ne se lisent plus
    When une passe écrit les vues des partenaires
    Then la description de refunds.create est retenue pour Lumen Bank et retenue pour Norda Bank
    And Lumen Bank lit toujours refunds.create, son champ reason et sa réponse 201
    When les noms des équipes se lisent de nouveau
    And une passe écrit les vues des partenaires
    Then la description de refunds.create est montrée pour Lumen Bank et montrée pour Norda Bank

  @edge-case
  Scenario: S4_L'équipe propriétaire lit combien de textes au moins une entreprise ne lit pas, chacun une fois
    Given le contrat écrit « Écrite avec Norda Bank. » dans la description de l'API
    And le contrat écrit « Demandez à payments-team. » dans la description de l'opération
    And le contrat écrit « Rembourse un paiement. » dans la description du champ
    When une passe écrit les vues des partenaires
    Then Inès, de payments-team, lit que 2 textes du contrat sont retenus
    And Karim, de checkout-team, ne lit aucun texte retenu

  @error-case
  Scenario Outline: S5_Un changement dont la valeur nomme l'interne reste annoncé, sans cette valeur, et l'équipe le compte
    Given le guide publié d'un changement qui retire « <valeur> » des valeurs du champ reason
    When une passe écrit les vues des partenaires
    Then Lumen Bank lit l'avis de ce changement, et qu'il retire <valeur lue> des valeurs du champ reason
    And Inès, de payments-team, lit que <retenus> changement publié est retenu

    Examples:
      | valeur           | valeur lue                    | retenus |
      | CUSTOMER         | CUSTOMER                      | 0       |
      | CHECKOUT_SERVICE | une valeur qui n'est pas dite | 1       |

  @error-case
  Scenario: S6_Quand Foundry ne peut pas lire les noms internes, un changement reste annoncé, sans sa valeur
    Given le guide publié d'un changement qui retire « CUSTOMER » des valeurs du champ reason
    And les noms des équipes ne se lisent plus
    When une passe écrit les vues des partenaires
    Then Lumen Bank lit l'avis de ce changement, et qu'il retire une valeur qui n'est pas dite des valeurs du champ reason

  @edge-case
  Scenario: S7_Un nom que porte un champ montré d'une réponse ne retient aucun texte
    Given le contrat écrit « Voir checkout-service. » dans la description de l'opération
    And la réponse de refunds.create porte le champ checkoutService
    When une passe écrit les vues des partenaires
    Then la description de refunds.create est montrée pour Lumen Bank et montrée pour Norda Bank
