@operation-traffic
Feature: Karim voit sur la page d'une opération dans combien d'appels de recette apparaît chaque champ

  Karim, développeur du service checkout qui consomme une API qu'il ne connaît pas, voit pour chaque champ d'une
  opération dans combien d'appels de recette il apparaît, sur le total des appels de l'opération, et sur la fiche de
  l'API combien de ses opérations ont été observées, afin de savoir quels champs sont vraiment envoyés en recette avant
  de coder son appel, sans jamais voir une donnée de recette (FR-103, NFR-02, NFR-03). La passe du catalogue lit les
  comptes de trafic des 7 derniers jours, par tranches d'une heure, et les date d'elle-même ; elle ne recalcule rien à
  la lecture. Des comptes plus anciens que le seuil d'ancienneté de l'instance, strictement, sont signalés « ancienne ».
  Un champ jamais vu ou une opération non observée sont des faits datés, jamais une alerte.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim voit pour chaque champ de refunds.create le nombre d'appels de recette où il apparaît, sur le total, daté
    Given le contrat d'acme-payments v2.3.0, de payments-team, dont refunds.create porte paymentId, amount, currency, reason et metadata
    And 1 284 appels de recette de refunds.create comptés dans les 7 derniers jours, dans lesquels paymentId et amount sont présents tous les 1 284, reason dans 1 102 et metadata dans 37
    And les comptes établis par la passe du catalogue le 2026-12-09 à 08:30
    When Karim ouvre la page de refunds.create le 2026-12-09 à 10:30
    Then la colonne « Vu dans le trafic » affiche :
      | champ     | vu dans le trafic      |
      | paymentId | 1 284 sur 1 284 appels |
      | amount    | 1 284 sur 1 284 appels |
      | reason    | 1 102 sur 1 284 appels |
      | metadata  | 37 sur 1 284 appels    |
    And les comptes sont datés du 2026-12-09 à 08:30 (« vu il y a 2 h »)

  @AC-02 @happy-path
  Scenario: S2_Karim lit le compte de paymentId sans jamais voir une valeur du trafic de recette
    Given le contrat d'acme-payments v2.3.0, de payments-team, dont refunds.create porte paymentId, amount, currency, reason et metadata
    And 1 284 appels de recette de refunds.create comptés dans les 7 derniers jours, dans lesquels paymentId est présent tous les 1 284, l'un d'eux portant la valeur « pay_8F3K2Q »
    And les comptes établis par la passe du catalogue le 2026-12-09 à 08:30
    When Karim ouvre la page de refunds.create le 2026-12-09 à 10:30
    Then la colonne « Vu dans le trafic » affiche « 1 284 sur 1 284 appels » pour paymentId
    And la valeur « pay_8F3K2Q » n'apparaît nulle part dans ce que le portail envoie à Karim pour afficher la page

  @AC-03 @happy-path
  Scenario: S3_Karim lit sur la fiche d'acme-payments « 12 opérations observées sur 14 », datée, sans alerte pour les deux autres
    Given le contrat d'acme-payments v2.3.0, de payments-team, avec ses 14 opérations
    And 40 appels de recette comptés dans les 7 derniers jours pour chacune de ses opérations, sauf refunds.cancel et payments.capture
    And les comptes établis par la passe du catalogue le 2026-12-09 à 08:30
    When Karim ouvre la page de refunds.create le 2026-12-09 à 10:30
    Then la fiche de l'API affiche « 12 opérations observées sur 14 », datée du 2026-12-09 à 08:30
    And refunds.cancel et payments.capture apparaissent dans la fiche sans alerte, sans couleur d'erreur et sans libellé « problème »

  @AC-04 @edge-case
  Scenario Outline: S4_Les comptes de refunds.create établis il y a plus de 7 jours sont signalés « ancienne », à 7 jours exactement ils ne le sont pas
    Given le seuil d'ancienneté de l'instance est de 7 jours
    And le contrat d'acme-payments v2.3.0, de payments-team, dont refunds.create porte paymentId, amount, currency, reason et metadata
    And 1 284 appels de recette de refunds.create comptés dans les 7 derniers jours, dans lesquels paymentId et amount sont présents tous les 1 284, reason dans 1 102 et metadata dans 37
    And les comptes établis par la passe du catalogue le 2026-12-01 à 09:10
    And les passes suivantes du catalogue ont échoué, Microcks arrêté
    When Karim ouvre la page de refunds.create le <moment> (<délai>)
    Then la colonne « Vu dans le trafic » affiche la date du 2026-12-01 à 09:10 <mention>

    Examples:
      | moment             | délai              | mention                          |
      | 2026-12-09 à 10:30 | 8 jours plus tard  | avec le signalement « ancienne » |
      | 2026-12-08 à 09:10 | 7 jours exactement | sans le signalement « ancienne » |

  @AC-05 @edge-case
  Scenario: S5_Karim lit « 0 sur 1 284 appels » pour currency, jamais vu, sans alerte
    Given le contrat d'acme-payments v2.3.0, de payments-team, dont refunds.create porte paymentId, amount, currency, reason et metadata
    And 1 284 appels de recette de refunds.create comptés dans les 7 derniers jours, dans lesquels paymentId et amount sont présents tous les 1 284, reason dans 1 102 et metadata dans 37, aucun ne portant currency
    And les comptes établis par la passe du catalogue le 2026-12-09 à 08:30
    When Karim ouvre la page de refunds.create le 2026-12-09 à 10:30
    Then la colonne « Vu dans le trafic » affiche « 0 sur 1 284 appels » pour currency
    And ce compte n'est présenté ni comme une alerte, ni en couleur d'erreur, ni avec le libellé « problème »

  @AC-06 @edge-case
  Scenario: S6_Karim lit « opération non observée », datée, sur la page de refunds.cancel que personne n'a appelée
    Given le contrat d'acme-payments v2.3.0, de payments-team, avec ses 14 opérations
    And aucun appel de recette de refunds.cancel compté dans les 7 derniers jours
    And les comptes établis par la passe du catalogue le 2026-12-09 à 08:30
    When Karim ouvre la page de refunds.cancel le 2026-12-09 à 10:30
    Then la page affiche « opération non observée », datée du 2026-12-09 à 08:30
    And aucun compte par champ n'est affiché, ni alerte, ni couleur d'erreur, ni libellé « problème »
