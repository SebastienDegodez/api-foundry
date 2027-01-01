@team-folder-editing
Feature: Éditer les dictionnaires et le seuil de confiance

  Claire, QA de l'équipe paiements, modifie dans l'IHM les dictionnaires et le seuil de confiance de son équipe, afin
  d'adapter les valeurs et le seuil sans éditer de fichier (E5.3, FR-503). Toute modification repart en PR, que
  Claire ouvre elle-même (principe 1) : Foundry n'écrit jamais dans le dossier .foundry de l'équipe. Les scénarios
  entrent par les cas d'usage avec un dossier d'équipe et une forge en mémoire ; les fichiers lus sur disque et la PR
  ouverte dans GitHub simulé par Microcks sont prouvés par les tests d'intégration de foundry-app (§11 Tests).
  L'équipe de Claire, « payments-team », a autorisé le dépôt « payments/order-api » dans ses réglages.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Claire ajoute Paris-Brest à pastry-names.csv et la prévisualisation de PR ne modifie que cette ligne
    Given le dictionnaire « pastry-names.csv » de l'équipe de Claire, champ « name », avec Millefeuille, Eclair, Religieuse
    When Claire y ajoute la valeur « Paris-Brest » et prévisualise la PR
    Then la prévisualisation modifie le seul fichier « .foundry/dictionaries/pastry-names.csv »
    And elle ajoute la seule ligne « Paris-Brest » et n'en retire aucune
    And le dictionnaire passe de 3 à 4 valeurs

  @AC-02 @happy-path
  Scenario: S2_Claire passe le seuil de confiance de 0.80 à 0.90 et une PR modifie la configuration de l'équipe
    Given la configuration de l'équipe de Claire avec le seuil de confiance « 0.80 »
    When Claire passe le seuil à « 0.90 » et ouvre la PR sur la branche « main » du dépôt « payments/order-api »
    Then une PR est ouverte sur « payments/order-api » avec le seul fichier « .foundry/config.yaml »
    And ce fichier porte « confidenceThreshold: 0.90 » à la place de « confidenceThreshold: 0.80 », ses autres lignes inchangées

  @AC-03 @error-case
  Scenario: S3_Claire valide une ligne vide ajoutée au dictionnaire et l'édition est refusée en nommant la ligne 14
    Given le dictionnaire « pastry-names.csv » de l'équipe de Claire, champ « name », avec 12 valeurs
    When Claire y ajoute une ligne vide en 14 puis la valeur « Paris-Brest » et valide
    Then l'édition est refusée avec la ligne vide 14 de « pastry-names.csv »
    And aucune PR n'est préparée

  @isolation @error-case
  Scenario: S4_Claire n'ouvre pas la PR de son seuil dans un dépôt que son équipe n'a pas autorisé
    Given la configuration de l'équipe de Claire avec le seuil de confiance « 0.80 »
    When Claire passe le seuil à « 0.90 » et ouvre la PR sur la branche « main » du dépôt « claims/claims-api »
    Then le dépôt « claims/claims-api » n'est pas atteint, comme un dépôt où la GitHub App n'est pas installée
    And aucune PR n'est préparée

  @isolation @error-case
  Scenario: S5_Claire n'ouvre pas la PR de son seuil dans un dépôt qu'un lien plus précis donne à une autre équipe
    Given la configuration de l'équipe de Claire avec le seuil de confiance « 0.80 »
    And l'administrateur a lié « payments/* » à l'équipe de Claire et « payments/order-api » à l'équipe « orders-team »
    When Claire passe le seuil à « 0.90 » et ouvre la PR sur la branche « main » du dépôt « payments/order-api »
    Then le dépôt « payments/order-api » est refusé comme celui de l'équipe « orders-team »
    And aucune PR n'est préparée

  @AC-01 @happy-path
  Scenario: S6_Claire essaie la PR de son seuil et lit ce qu'elle ferait sans que rien ne soit ouvert
    Given la configuration de l'équipe de Claire avec le seuil de confiance « 0.80 »
    When Claire passe le seuil à « 0.90 » et essaie la PR sur la branche « main » du dépôt « payments/order-api »
    Then l'essai annonce le seul fichier « .foundry/config.yaml », sa branche et le titre « Modifier .foundry/config.yaml »
    And aucune PR n'est ouverte

  @AC-02 @isolation @error-case
  Scenario: S7_Claire essaie la PR de son seuil dans un dépôt que son équipe n'a pas autorisé et l'essai est refusé comme la PR
    Given la configuration de l'équipe de Claire avec le seuil de confiance « 0.80 »
    When Claire passe le seuil à « 0.90 » et essaie la PR sur la branche « main » du dépôt « claims/claims-api »
    Then le dépôt « claims/claims-api » n'est pas atteint, comme un dépôt où la GitHub App n'est pas installée

  @AC-02 @isolation @error-case
  Scenario: S8_Claire essaie la PR de son seuil dans le dépôt d'une autre équipe et l'essai est refusé comme la PR
    Given la configuration de l'équipe de Claire avec le seuil de confiance « 0.80 »
    And l'administrateur a lié « payments/* » à l'équipe de Claire et « payments/order-api » à l'équipe « orders-team »
    When Claire passe le seuil à « 0.90 » et essaie la PR sur la branche « main » du dépôt « payments/order-api »
    Then le dépôt « payments/order-api » est refusé comme celui de l'équipe « orders-team »

  @AC-02 @error-case
  Scenario: S9_Claire essaie la PR d'un seuil qui n'en est pas un et l'essai est refusé comme la PR
    Given la configuration de l'équipe de Claire avec le seuil de confiance « 0.80 »
    When Claire passe le seuil à « beaucoup » et essaie la PR sur la branche « main » du dépôt « payments/order-api »
    Then l'essai est refusé parce que « beaucoup » n'est pas un seuil
