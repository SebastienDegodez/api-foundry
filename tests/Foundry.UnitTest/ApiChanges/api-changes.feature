@api-changes
Feature: Karim voit, avant sa fusion, ce qu'une version proposée d'une API change, opération par opération

  Karim, développeur consommateur du service checkout, voit avant qu'elle soit fusionnée ce qu'une nouvelle version
  d'une API qu'il utilise change, opération par opération, avec ce qui casse (FR-301, NFR-03). La version proposée est
  celle du contrat à la tête de la branche de chaque PR ouverte sur le dépôt lié à l'API qui modifie un fichier de
  contrat, relue à chaque passe du catalogue (Q1). Elle est comparée à la version en vigueur par l'algorithme de la
  phase 1, diff.classifier v1, sans autre classement ; la comparaison est datée, une passe dont l'empreinte des
  opérations est inchangée ne la refait pas, et une nouvelle tête qui change les opérations la refait, datée de sa passe.
  Une PR fermée sans fusion retire sa comparaison de la page et du panneau « Changements récents » ; une PR fusionnée la
  garde sur les deux, « fusionnée le » avec sa date, jusqu'à la version suivante (Q2). Une API sans autre version montre
  « première version, rien à comparer », datée de son import, et le panneau « Changements récents » ne l'annonce pas
  (Q3). Seuls les dépôts qu'un administrateur a liés à une équipe sont lus : une API sans propriétaire n'a pas de comparaison
  (accès aux dépôts refusé par défaut).

  Background:
    Given l'administrateur lie le dépôt « acme/payments-contracts » à payments-team
    And acme-payments v2.4.1 importée dans Microcks le 2026-12-01 à 08:00 par l'importeur du dépôt « acme/payments-contracts »

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim voit, avant sa fusion, la version proposée d'acme-payments comparée à la version en vigueur, chaque changement classé par opération
    Given la PR n°42 ouverte sur le dépôt « acme/payments-contracts », de tête « a1b2c3d », modifie le fichier de contrat « acme-payments.yaml » pour proposer acme-payments v3.0.0, qui retire reason de la réponse de refunds.create, ajoute metadata, facultatif, à sa requête et ajoute la valeur PARTIALLY_REFUNDED à l'énumération status de refunds.get
    And une passe du catalogue faite le 2026-12-09 à 09:50
    When Karim ouvre la page « Changements » d'acme-payments
    Then la page montre « v2.4.1 → v3.0.0 »
    And sous refunds.create, la page montre ces changements :
      | changement                                    | classement |
      | champ reason retiré de la réponse             | cassant    |
      | champ facultatif metadata ajouté à la requête | compatible |
    And la comparaison porte « comparée le 2026-12-09 à 09:50 »

  @AC-02 @edge-case
  Scenario: S2_Karim voit le changement risqué pour les clients avec le classement de l'algorithme de la phase 1, sans autre classement
    Given la PR n°42 ouverte sur le dépôt « acme/payments-contracts », de tête « a1b2c3d », modifie le fichier de contrat « acme-payments.yaml » pour proposer acme-payments v3.0.0, qui retire reason de la réponse de refunds.create, ajoute metadata, facultatif, à sa requête et ajoute la valeur PARTIALLY_REFUNDED à l'énumération status de refunds.get
    And une passe du catalogue faite le 2026-12-09 à 09:50
    When Karim ouvre la page « Changements » d'acme-payments
    Then sous refunds.get, la page montre ces changements :
      | changement                                                      | classement              |
      | PARTIALLY_REFUNDED ajoutée à l'énumération status de la réponse | risqué pour les clients |
    And chaque changement montré porte le classement que l'algorithme de la phase 1 lui donne

  @AC-03 @happy-path
  Scenario: S3_Karim voit la nouvelle version d'acme-payments annoncée dans le panneau « Changements récents » du catalogue
    Given la PR n°42 ouverte sur le dépôt « acme/payments-contracts », de tête « a1b2c3d », modifie le fichier de contrat « acme-payments.yaml » pour proposer acme-payments v3.0.0
    And une passe du catalogue faite le 2026-12-09 à 09:50
    When Karim ouvre le catalogue
    Then le panneau « Changements récents » montre « acme-payments v2.4.1 → v3.0.0 · 1 cassant · 2026-12-09 »

  @AC-04 @edge-case
  Scenario Outline: S4_Karim retrouve la comparaison datée de sa passe tant qu'un nouveau commit de la PR ne change pas les opérations de l'API
    Given la PR n°42 ouverte sur le dépôt « acme/payments-contracts », de tête « a1b2c3d », modifie le fichier de contrat « acme-payments.yaml » pour proposer acme-payments v3.0.0
    And une passe du catalogue faite le 2026-12-09 à 09:50
    And la PR n°42 reçoit le commit « <commit> », qui <changement>
    And une passe du catalogue faite le 2026-12-09 à 10:00
    When Karim rouvre la page « Changements » d'acme-payments
    Then la page montre « v2.4.1 → v3.0.0 », avec les <changements> changements de la passe du <passe>
    And la comparaison porte « comparée le <comparée> »

    Examples:
      | commit  | changement                                                   | changements | passe              | comparée           |
      | e4f5a6b | ne modifie que la description de l'API                       | 3           | 2026-12-09 à 09:50 | 2026-12-09 à 09:50 |
      | f6a7b8c | ajoute currency, obligatoire, à la requête de refunds.create | 4           | 2026-12-09 à 10:00 | 2026-12-09 à 10:00 |

  @AC-05 @edge-case
  Scenario: S5_Karim ne voit plus la comparaison d'une PR fermée sans fusion, ni sur la page « Changements » ni dans le panneau « Changements récents »
    Given la PR n°42 ouverte sur le dépôt « acme/payments-contracts », de tête « a1b2c3d », modifie le fichier de contrat « acme-payments.yaml » pour proposer acme-payments v3.0.0
    And une passe du catalogue faite le 2026-12-09 à 09:50
    And la PR n°42 est fermée sans être fusionnée
    When une passe du catalogue est faite le 2026-12-10 à 09:00
    Then la comparaison « v2.4.1 → v3.0.0 » est retirée de la page « Changements » d'acme-payments
    And la comparaison « acme-payments v2.4.1 → v3.0.0 » est retirée du panneau « Changements récents »

  @AC-06 @edge-case
  Scenario: S6_Karim voit la comparaison d'une PR fusionnée gardée, marquée « fusionnée le » avec la date de sa fusion, sur la page et dans le panneau « Changements récents »
    Given la PR n°42 ouverte sur le dépôt « acme/payments-contracts », de tête « a1b2c3d », modifie le fichier de contrat « acme-payments.yaml » pour proposer acme-payments v3.0.0
    And une passe du catalogue faite le 2026-12-09 à 09:50
    And la PR n°42 est fusionnée le 2026-12-10 à 14:05
    And acme-payments v3.0.0 importée dans Microcks le 2026-12-10 à 14:10 par l'importeur du dépôt « acme/payments-contracts »
    And une passe du catalogue faite le 2026-12-10 à 14:15
    When Karim rouvre la page « Changements » d'acme-payments
    Then la page montre « v2.4.1 → v3.0.0 », marquée « fusionnée le 2026-12-10 à 14:05 »
    And le panneau « Changements récents » montre toujours « acme-payments v2.4.1 → v3.0.0 · 1 cassant · 2026-12-09 »

  @AC-07 @edge-case
  Scenario: S7_Karim voit la comparaison fusionnée remplacée par celle de la version suivante, sur la page et dans le panneau « Changements récents »
    Given la PR n°42 ouverte sur le dépôt « acme/payments-contracts », de tête « a1b2c3d », modifie le fichier de contrat « acme-payments.yaml » pour proposer acme-payments v3.0.0
    And une passe du catalogue faite le 2026-12-09 à 09:50
    And la PR n°42 est fusionnée le 2026-12-10 à 14:05
    And acme-payments v3.0.0 importée dans Microcks le 2026-12-10 à 14:10 par l'importeur du dépôt « acme/payments-contracts »
    And la PR n°57 ouverte sur le dépôt « acme/payments-contracts », de tête « c7d8e9f », modifie le fichier de contrat « acme-payments.yaml » pour proposer acme-payments v3.1.0
    And une passe du catalogue faite le 2026-12-11 à 09:00
    When Karim rouvre la page « Changements » d'acme-payments
    Then la page montre « v3.0.0 → v3.1.0 »
    And la page ne montre plus « v2.4.1 → v3.0.0 »
    And le panneau « Changements récents » montre « acme-payments v3.0.0 → v3.1.0 · 0 cassant · 2026-12-11 »
    And le panneau « Changements récents » n'annonce plus « acme-payments v2.4.1 → v3.0.0 »
    And « v2.4.1 → v3.0.0 » reste gardée pour les seuls partenaires, le temps que la v2.4.1 soit servie

  @AC-08 @edge-case
  Scenario: S8_Karim voit « première version, rien à comparer » sur la page d'une API sans autre version, que le panneau « Changements récents » n'annonce pas
    Given aucune PR n'est ouverte sur le dépôt « acme/payments-contracts »
    When une passe du catalogue est faite le 2026-12-09 à 09:50
    Then la page « Changements » d'acme-payments montre « première version, rien à comparer · importée le 2026-12-01 à 08:00 »
    And le panneau « Changements récents » n'annonce pas acme-payments

  @AC-09 @error-case
  Scenario: S9_Karim ne lit pas la page « Changements » d'une API sans propriétaire, dont le dépôt n'est lié à aucune équipe, quand celle d'une API liée l'est
    Given la PR n°42 ouverte sur le dépôt « acme/payments-contracts », de tête « a1b2c3d », modifie le fichier de contrat « acme-payments.yaml » pour proposer acme-payments v3.0.0
    And geo-referential v1.3.0 importée dans Microcks le 2026-12-09 à 09:40 par l'importeur du dépôt « acme/geo-contracts », lié à aucune équipe
    And la PR n°7 ouverte sur le dépôt « acme/geo-contracts », de tête « b2c3d4e », modifie le fichier de contrat « geo-referential.yaml » pour proposer geo-referential v1.4.0
    When une passe du catalogue est faite le 2026-12-09 à 09:50
    Then la page « Changements » d'acme-payments montre la comparaison « v2.4.1 → v3.0.0 »
    And la page « Changements » de geo-referential est refusée car elle n'a pas de propriétaire

  @AC-01 @edge-case
  Scenario: S10_Karim ne voit aucune comparaison pour l'API d'un même dépôt lié que la PR ne propose pas
    Given geo-referential v1.3.0 importée dans Microcks le 2026-12-09 à 09:40 par l'importeur du dépôt « acme/payments-contracts »
    And la PR n°42 ouverte sur le dépôt « acme/payments-contracts », de tête « a1b2c3d », modifie le fichier de contrat « acme-payments.yaml » pour proposer acme-payments v3.0.0
    When une passe du catalogue est faite le 2026-12-09 à 09:50
    Then la page « Changements » d'acme-payments montre la comparaison « v2.4.1 → v3.0.0 »
    And la page « Changements » de geo-referential ne montre aucune comparaison
