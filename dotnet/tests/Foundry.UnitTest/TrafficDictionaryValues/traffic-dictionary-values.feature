@traffic-dictionary-values
Feature: Proposer au dictionnaire les valeurs du trafic

  Claire, QA de l'équipe paiements, voit les valeurs observées dans le trafic de son équipe proposées à ses
  dictionnaires, afin d'enrichir le dictionnaire de l'équipe avec des valeurs réellement observées (E4.7, FR-407). Une
  valeur proposée entre dans le dictionnaire par une PR que Claire ouvre elle-même (principe 1), par le même circuit que
  la mémoire de l'équipe ; une valeur rejetée ne revient plus, une valeur synthétique ou secrète n'est jamais proposée
  (§11 Données). Les scénarios entrent par les cas d'usage avec un journal du trafic, un dossier d'équipe, un journal de
  mémoire et une forge en mémoire ; le trafic reçu en OTLP, le dossier sur disque et l'écran Contexte sont prouvés par
  les tests d'intégration de foundry-app (§11 Tests). L'équipe de Claire, « payments-team », a autorisé le dépôt
  « payments/order-api » et tient le dictionnaire « order-status.csv », champ « status », avec PENDING et PAID.

  Background:
    Given l'équipe de Claire tient le dictionnaire « order-status.csv », champ « status », avec PENDING, PAID

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Claire voit SHIPPED, observé dans 12 appels, proposé au dictionnaire order-status.csv
    Given le trafic de l'équipe de Claire montre « order.status » à « SHIPPED » dans 12 appels
    When Claire ouvre les propositions de dictionnaire
    Then « SHIPPED » de « order.status » est proposé au dictionnaire « order-status.csv » avec 12 observations

  @AC-01 @edge-case
  Scenario: S2_Une valeur que le dictionnaire tient déjà, ou vue dans un seul appel, n'est pas proposée
    Given le trafic de l'équipe de Claire montre « order.status » à « PAID » dans 5 appels
    And le trafic de l'équipe de Claire montre « order.status » à « RETURNED » dans 1 appel
    When Claire ouvre les propositions de dictionnaire
    Then aucune valeur n'est proposée au dictionnaire

  @AC-02 @happy-path
  Scenario: S3_Claire accepte SHIPPED et la prévisualisation de PR ajoute une ligne à order-status.csv
    Given le trafic de l'équipe de Claire montre « order.status » à « SHIPPED » dans 12 appels
    When Claire accepte « SHIPPED » de « order.status » et prévisualise la PR
    Then la prévisualisation modifie « .foundry/dictionaries/order-status.csv » en ajoutant la seule ligne « SHIPPED »

  @AC-02 @happy-path
  Scenario: S4_Claire ouvre la PR qui ajoute SHIPPED au dictionnaire order-status.csv
    Given le trafic de l'équipe de Claire montre « order.status » à « SHIPPED » dans 12 appels
    When Claire accepte « SHIPPED » de « order.status » et ouvre la PR sur la branche « main » du dépôt « payments/order-api »
    Then la PR est ouverte sur « payments/order-api » avec le seul fichier « .foundry/dictionaries/order-status.csv »
    And ce dictionnaire se termine par la ligne « SHIPPED » et garde toutes les autres

  @AC-03 @happy-path
  Scenario: S5_Claire rejette DELAYED, vu dans 2 appels, et il n'est plus jamais proposé
    Given le trafic de l'équipe de Claire montre « order.status » à « DELAYED » dans 2 appels
    When Claire écarte la valeur du trafic « DELAYED » de « order.status »
    And le trafic de l'équipe de Claire montre encore « order.status » à « DELAYED » dans 3 appels
    Then aucune valeur n'est proposée au dictionnaire
    And l'acceptation de « DELAYED » de « order.status » est refusée sans qu'aucune PR ne soit préparée

  @AC-03 @edge-case
  Scenario: S6_La valeur synthétique lea.durand@example.com n'est jamais proposée
    Given l'équipe de Claire tient le dictionnaire « customer-emails.csv », champ « email », avec claire.martin@payments.fr
    And le trafic de l'équipe de Claire montre « customer.email » à « lea.durand@example.com » dans 12 appels
    When Claire ouvre les propositions de dictionnaire
    Then aucune valeur n'est proposée au dictionnaire
    And l'acceptation de « lea.durand@example.com » de « customer.email » est refusée sans qu'aucune PR ne soit préparée

  @AC-03 @isolation
  Scenario: S7_Les valeurs du trafic de payments-team restent invisibles de claims-team
    Given le trafic de l'équipe de Claire montre « order.status » à « SHIPPED » dans 12 appels
    And « claims-team » tient le dictionnaire « order-status.csv », champ « status », avec PENDING et a autorisé le dépôt « claims/claims-api »
    When un membre de « claims-team » ouvre les propositions de dictionnaire
    Then aucune valeur n'est proposée au dictionnaire
    And l'acceptation de « SHIPPED » de « order.status » par « claims-team » est refusée sans qu'aucune PR ne soit préparée

  @error-case
  Scenario: S8_Ni un secret, ni une valeur masquée, ni un champ de mot de passe ne sont jamais proposés
    Given l'équipe de Claire tient le dictionnaire « passwords.csv », champ « password », avec changeme
    And le trafic de l'équipe de Claire montre « user.password » à « Sup3r-Secret » dans 12 appels
    And le trafic de l'équipe de Claire montre « order.status » à « *** » dans 12 appels
    And le trafic de l'équipe de Claire montre « order.status » à « ghp_abcdefghijklmnopqrstuvwxyz0123456789AB » dans 12 appels
    When Claire ouvre les propositions de dictionnaire
    Then aucune valeur n'est proposée au dictionnaire
