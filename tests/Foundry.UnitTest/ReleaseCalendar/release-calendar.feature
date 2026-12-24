@release-calendar
Feature: Inès annonce le calendrier d'une nouvelle version d'acme-payments sur sa page « Changements »

  Le panneau « Calendrier » de la page « Changements » d'une API montre depuis quand la nouvelle version est disponible
  sur le mock Microcks, constaté par le portail à chaque passe du catalogue, et la date jusqu'à laquelle l'ancienne
  version reste servie, que seule l'équipe propriétaire fixe et modifie (FR-305), par qui gère ses API. Chaque information porte sa date de
  dernière vérification, et le panneau est signalé « ancienne » au-delà du seuil d'ancienneté (NFR-03). La nouvelle
  version est celle que propose la comparaison la plus récente de l'API, l'ancienne la version en vigueur qu'elle compare.

  Background:
    Given l'administrateur lie le dépôt « acme/payments-contracts » à payments-team
    And acme-payments v2.4.1 importée dans Microcks le 2027-01-02 à 08:00 par l'importeur du dépôt « acme/payments-contracts »
    And la PR n°42 ouverte sur le dépôt « acme/payments-contracts », de tête « a1b2c3d », modifie le fichier de contrat « acme-payments.yaml » pour proposer acme-payments v3.0.0
    And une passe du catalogue faite le 2027-01-10 à 09:20

  @AC-03 @walking-skeleton @happy-path
  Scenario: S1_Inès de payments-team repousse la date de fin de service de la v2.4.1 et le panneau montre la nouvelle date, datée et attribuée
    Given Inès, Administratrice d'espace de payments-team, fixe « v2.4.1 servie jusqu'au 2027-06-30 » le 2027-01-13
    When Inès repousse la date au 2027-07-31 le 2027-03-02
    Then le panneau « Calendrier » d'acme-payments affiche « v2.4.1 servie jusqu'au 2027-07-31 »
    And à côté de la date, le panneau affiche « modifiée le 2027-03-02 par payments-team »

  @AC-04 @error-case
  Scenario: S2_Karim de checkout-team lit la date de fin de service sans pouvoir la changer
    Given Inès, Administratrice d'espace de payments-team, fixe « v2.4.1 servie jusqu'au 2027-06-30 » le 2027-01-13
    When Karim, de checkout-team, tente de modifier cette date au 2027-09-30 le 2027-01-14
    Then la modification est refusée avec « réservé à l'équipe propriétaire »
    And le panneau « Calendrier » d'acme-payments affiche toujours « v2.4.1 servie jusqu'au 2027-06-30 »

  @AC-04 @error-case
  Scenario Outline: Un membre de l'équipe propriétaire qui ne gère pas ses API lit la date de fin de service et ne la change pas
    Given Inès, Administratrice d'espace de payments-team, fixe « v2.4.1 servie jusqu'au 2027-06-30 » le 2027-01-13
    When Karim, <rôle>, tente de modifier cette date au 2027-09-30 le 2027-01-14
    Then la modification est refusée avec « vous ne gérez pas les API de payments-team : il vous manque le droit « API : Gérer » »
    And le panneau « Calendrier » dit à Karim, <rôle>, qu'il lui manque « API : Gérer » dans payments-team
    And le panneau « Calendrier » d'acme-payments affiche toujours « v2.4.1 servie jusqu'au 2027-06-30 »

    Examples:
      | rôle                     |
      | de payments-team         |
      | Lecteur de payments-team |

  @AC-01 @happy-path
  Scenario: S3_Karim voit la v3.0.0 disponible sur le mock depuis le jour où le portail l'a constatée dans Microcks
    Given la PR n°42 est fusionnée le 2027-01-12 à 10:30
    And acme-payments v3.0.0 importée dans Microcks le 2027-01-12 à 10:40 par l'importeur du dépôt « acme/payments-contracts »
    And une passe du catalogue faite le 2027-01-12 à 10:50
    When Karim, de checkout-team, ouvre le panneau « Calendrier » de la page « Changements » d'acme-payments le 2027-01-12 à 10:50
    Then le panneau affiche « v3.0.0 disponible sur le mock depuis le 2027-01-12 »
    And l'information porte « vérifié le 2027-01-12 à 10:50 »

  @AC-02 @edge-case
  Scenario: S4_Karim voit la v3.0.0 proposée mais absente de Microcks annoncée comme pas encore disponible, sans date inventée
    When Karim, de checkout-team, ouvre le panneau « Calendrier » de la page « Changements » d'acme-payments le 2027-01-10 à 09:20
    Then le panneau affiche « v3.0.0 pas encore disponible sur le mock »
    And l'information porte « vérifié le 2027-01-10 à 09:20 »
    And aucune date de disponibilité n'est affichée

  @AC-05 @edge-case
  Scenario: S5_Karim voit le calendrier signalé ancien quand Microcks est arrêté depuis plus que le seuil d'ancienneté
    Given le seuil d'ancienneté est de 7 jours
    And la PR n°42 est fusionnée le 2027-01-12 à 10:30
    And acme-payments v3.0.0 importée dans Microcks le 2027-01-12 à 10:40 par l'importeur du dépôt « acme/payments-contracts »
    And une passe du catalogue faite le 2027-01-12 à 10:50
    And Microcks est arrêté depuis 8 jours quand une passe du catalogue est tentée
    When Karim, de checkout-team, ouvre le panneau « Calendrier » de la page « Changements » d'acme-payments le 2027-01-20 à 10:55
    Then le panneau affiche « v3.0.0 disponible sur le mock depuis le 2027-01-12 »
    And l'information porte « vérifié le 2027-01-12 à 10:50 »
    And le panneau porte la mention « ancienne »
