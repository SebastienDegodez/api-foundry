@space-settings
Feature: Régler sorties, langue, rétention et Microcks de l'espace

  Karim, responsable de l'espace paiements, voit et change dans les Réglages la langue des PR et la rétention du
  trafic de son espace, afin de ne plus éditer .foundry/config.yaml à la main (PRD §19 Réglages zones 3 à 6, §10).
  Toute modification repart en PR sur le dossier d'équipe, comme une édition des dictionnaires (E5.3) : Foundry
  n'écrit rien sans qu'une personne ouvre la PR (principe 1). La langue de l'IHM reste celle que chacun choisit dans
  le shell (§11 Langues). Les scénarios entrent par les cas d'usage avec un dossier d'équipe et une forge en mémoire ;
  les sorties, Microcks injoignable, les fichiers lus sur disque et la PR ouverte dans GitHub simulé par Microcks
  sont prouvés par les tests d'intégration de foundry-app (§11 Tests).
  L'équipe de Karim, « payments-team », a autorisé le dépôt « payments/order-api » dans ses réglages.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim ouvre les Réglages et voit la langue des PR et la rétention de son espace
    Given la configuration de l'espace de Karim avec la langue « fr » et une rétention de 30 jours
    When Karim ouvre les Réglages
    Then la langue des PR et rapports affichée est « fr »
    And la rétention affichée est de 30 jours, valide, entre 1 et 30 jours

  @AC-01 @happy-path
  Scenario: S2_Un espace sans langue ni rétention écrites affiche l'anglais et 7 jours
    Given la configuration de l'espace de Karim sans langue ni rétention
    When Karim ouvre les Réglages
    Then la langue des PR et rapports affichée est « en »
    And la rétention affichée est de 7 jours, valide, entre 1 et 30 jours

  @AC-01 @error-case
  Scenario: S3_Une rétention écrite hors bornes s'affiche telle quelle, marquée invalide
    Given la configuration de l'espace de Karim avec la langue « fr » et une rétention de 90 jours
    When Karim ouvre les Réglages
    Then la rétention affichée est de 90 jours, invalide, entre 1 et 30 jours

  @AC-02 @happy-path
  Scenario: S4_Karim passe la rétention de 30 à 14 jours et une PR ne modifie que cette ligne de config.yaml
    Given la configuration de l'espace de Karim avec la langue « fr » et une rétention de 30 jours
    When Karim passe la rétention à « 14 » et prévisualise la PR
    Then la prévisualisation des réglages modifie le seul fichier « .foundry/config.yaml »
    And elle retire la seule ligne «   retentionDays: 30 » et ajoute la seule ligne «   retentionDays: 14 »
    And rien n'est écrit tant que Karim n'ouvre pas la PR

  @AC-02 @happy-path
  Scenario: S5_Karim passe la langue en anglais et la rétention à 14 jours et ouvre une seule PR
    Given la configuration de l'espace de Karim avec la langue « fr » et une rétention de 30 jours
    When Karim passe la langue à « en » et la rétention à « 14 » et ouvre la PR sur la branche « main » du dépôt « payments/order-api »
    Then une PR des réglages est ouverte sur « payments/order-api » avec le seul fichier « .foundry/config.yaml »
    And ce fichier porte « prLanguage: en » et «   retentionDays: 14 », ses autres lignes inchangées

  @AC-02 @happy-path
  Scenario: S6_Une rétention fixée dans un espace qui n'en écrit pas ajoute le bloc traffic à la fin du fichier
    Given la configuration de l'espace de Karim sans langue ni rétention
    When Karim passe la rétention à « 14 » et prévisualise la PR
    Then la prévisualisation des réglages modifie le seul fichier « .foundry/config.yaml »
    And elle ajoute les seules lignes « traffic: » et «   retentionDays: 14 » à la fin du fichier

  @AC-03 @error-case
  Scenario Outline: S7_Une rétention hors bornes est refusée en nommant la borne et aucune PR des réglages n'est préparée
    Given la configuration de l'espace de Karim avec la langue « fr » et une rétention de 30 jours
    When Karim passe la rétention à « <rétention> » et ouvre la PR sur la branche « main » du dépôt « payments/order-api »
    Then la rétention « <rétention> » est refusée en nommant la borne « <borne> »
    And aucune PR des réglages n'est préparée

    Examples:
      | rétention | borne         |
      | 45        | au plus 30    |
      | 0         | au moins 1    |
      | deux      | de 1 à 30     |

  @AC-03 @error-case
  Scenario: S8_Une langue que Foundry ne parle pas est refusée et aucune PR des réglages n'est préparée
    Given la configuration de l'espace de Karim avec la langue « fr » et une rétention de 30 jours
    When Karim passe la langue à « de » et ouvre la PR sur la branche « main » du dépôt « payments/order-api »
    Then la langue « de » est refusée
    And aucune PR des réglages n'est préparée

  @isolation @error-case
  Scenario: S9_Karim n'ouvre pas la PR de ses réglages dans un dépôt que son équipe n'a pas autorisé
    Given la configuration de l'espace de Karim avec la langue « fr » et une rétention de 30 jours
    When Karim passe la rétention à « 14 » et ouvre la PR sur la branche « main » du dépôt « claims/claims-api »
    Then le dépôt « claims/claims-api » n'est pas atteint
    And aucune PR des réglages n'est préparée
