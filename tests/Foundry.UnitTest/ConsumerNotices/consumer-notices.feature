@consumer-notices
Feature: Karim est prévenu avant la fusion qu'une nouvelle version touche une opération que son service consomme

  Karim, développeur du service checkout, veut être prévenu, avant qu'elle soit fusionnée, qu'une nouvelle version d'une
  API touche une opération que son service appelle, afin de préparer sa migration avant que le changement n'arrive en
  recette (FR-303). Pour chaque opération touchée par une nouvelle version proposée, la colonne « Consommateurs vus dans
  le trafic » de la page « Changements » nomme les services appelants, et chaque équipe consommatrice reçoit avant la
  fusion un avis daté dans son espace d'équipe, qui renvoie à la page « Changements », sans rien lui montrer du contexte
  privé de l'équipe propriétaire ni d'une valeur de trafic (NFR-02). Chaque équipe déclare ses services dans le dossier
  .foundry de son espace (Q1) ; seuls les changements cassants envoient un avis (Q2) ; l'avis est une entrée datée de
  l'espace d'équipe (Q3).

  Background:
    Given acme-payments v2.4.1 en vigueur, propriété de payments-team
    And checkout-team déclare checkout-service dans le dossier .foundry de son espace, et billing-team y déclare billing-service

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim voit nommés checkout-service et billing-service dans la colonne « Consommateurs vus dans le trafic » de la ligne refunds.create
    Given acme-payments 3.0.0 proposée, qui touche refunds.create, appelée dans le trafic de recette par checkout-service et billing-service
    When Karim ouvre la page « Changements » d'acme-payments
    Then la colonne « Consommateurs vus dans le trafic » de la ligne refunds.create nomme checkout-service et billing-service

  @AC-02 @happy-path
  Scenario: S2_Karim trouve dans l'espace de checkout-team l'avis daté de la v3.0.0 avant la fusion de la PR qui la propose
    Given acme-payments 2.4.1 en vigueur
    And refunds.create appelée dans le trafic de recette par checkout-service, rattaché à checkout-team
    And acme-payments 3.0.0 rend customerId requis dans refunds.create (changement cassant)
    When payments-team ouvre, le 2026-12-09 à 11 h 05, la PR qui propose acme-payments 3.0.0
    Then l'espace de checkout-team montre l'avis « acme-payments v2.4.1 → v3.0.0 proposée : refunds.create, appelée par checkout-service, est touchée · 2026-12-09 11:05 » avant la fusion de cette PR
    And l'avis renvoie à la page « Changements » d'acme-payments
    And la passe suivante, qui ne trouve rien de neuf, n'ajoute aucun second avis dans l'espace de checkout-team

  @AC-03 @edge-case
  Scenario: S3_Karim ne voit dans l'avis et la colonne que les services appelants, rien du contexte de payments-team ni du trafic
    Given payments-team, propriétaire d'acme-payments, a un dictionnaire, une mémoire, des règles, des skills et le détail de son dernier audit
    And refunds.create est appelée dans le trafic de recette par checkout-service (412 appels) et billing-service (37 appels)
    And l'espace de checkout-team montre l'avis « acme-payments v2.4.1 → v3.0.0 proposée : refunds.create, appelée par checkout-service, est touchée · 2026-12-09 11:05 »
    When Karim, de checkout-team, ouvre depuis cet avis la page « Changements » d'acme-payments
    Then l'avis et la colonne « Consommateurs vus dans le trafic » montrent seulement checkout-service et billing-service
    And la colonne range billing-service avant checkout-service, par nom, sans trahir lequel appelle le plus
    And aucun nombre d'appels, aucune valeur de champ ni corps de requête, aucun dictionnaire, mémoire, règle, skill ni détail d'audit de payments-team n'apparaît

  @AC-04 @edge-case
  Scenario: S4_Karim ne reçoit aucun avis pour methods.list, qu'aucun service n'appelle dans le trafic de recette
    Given acme-payments 2.4.1 en vigueur
    And la 3.0.0 rend requis le paramètre currency de methods.list (changement cassant)
    And aucun service n'appelle methods.list dans le trafic de recette
    When payments-team ouvre la PR qui propose acme-payments 3.0.0
    Then la ligne methods.list de la page « Changements » d'acme-payments indique « aucun consommateur vu dans le trafic »
    And aucun espace d'équipe ne montre d'avis qui cite methods.list
