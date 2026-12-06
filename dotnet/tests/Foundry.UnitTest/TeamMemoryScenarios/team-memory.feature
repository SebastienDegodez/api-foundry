@team-memory
Feature: Promouvoir les valeurs apprises par PR

  Claire, QA de l'équipe paiements, voit les valeurs que son équipe a confirmées en corrigeant les propositions
  mémorisées par Foundry, puis promues dans le dépôt par PR, afin de ne plus ressaisir les valeurs déjà confirmées
  (E4.2, FR-402). La mémoire est hybride (H1) : apprise en base, promue dans `.foundry/memory/` par une PR que Claire
  ouvre elle-même (principe 1) ; seule la mémoire promue change une génération, au rang 4 du §9. Les scénarios entrent
  par les cas d'usage avec un journal de mémoire, un dossier d'équipe et une forge en mémoire ; le journal sur disque,
  les corrections par HTTP et la PR ouverte dans GitHub simulé par Microcks sont prouvés par les tests d'intégration de
  foundry-app (§11 Tests). L'équipe de Claire, « payments-team », a autorisé le dépôt « payments/order-api ».

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Claire voit CUS-20931 proposé à la promotion après l'avoir corrigé dans 3 propositions
    Given Claire a corrigé « customer.id » en « CUS-20931 » dans 3 propositions
    When Claire ouvre la mémoire de son équipe
    Then la valeur « CUS-20931 » de « customer.id » est proposée à la promotion avec 3 confirmations

  @AC-01 @edge-case
  Scenario: S2_Une valeur corrigée 2 fois seulement n'est pas encore proposée
    Given Claire a corrigé « customer.id » en « CUS-20931 » dans 2 propositions
    When Claire ouvre la mémoire de son équipe
    Then aucune valeur n'est proposée à la promotion

  @AC-01 @edge-case
  Scenario: S2b_Une valeur corrigée 3 fois dans la même proposition ne compte qu'une confirmation
    Given Claire a corrigé « customer.id » en « CUS-20931 » 3 fois dans la même proposition
    And Claire a corrigé « customer.id » en « CUS-20931 » dans 1 proposition
    When Claire ouvre la mémoire de son équipe
    Then aucune valeur n'est proposée à la promotion

  @AC-02 @happy-path
  Scenario: S3_Claire promeut CUS-20931 et une PR l'ajoute à .foundry/memory/customers.yaml
    Given le fichier « .foundry/memory/customers.yaml » de l'équipe de Claire, champ « customer.id », avec CUS-10001
    And Claire a corrigé « customer.id » en « CUS-20931 » dans 3 propositions
    When Claire promeut « CUS-20931 » de « customer.id » et ouvre la PR sur la branche « main » du dépôt « payments/order-api »
    Then la PR de promotion est ouverte sur « payments/order-api » avec le seul fichier « .foundry/memory/customers.yaml »
    And ce fichier de mémoire ajoute la seule ligne « - CUS-20931 » et n'en retire aucune

  @AC-02 @happy-path
  Scenario: S4_Une fois la PR fusionnée, la génération suivante prend CUS-20931 au rang 4
    Given Claire a corrigé « customer.id » en « CUS-20931 » dans 3 propositions
    And le fichier « .foundry/memory/customers.yaml » de l'équipe de Claire, champ « customer.id », avec CUS-20931
    And une API Customers dont « créer un client » reçoit un « customer.id » sans exemple
    When Claire génère les exemples de l'API Customers
    Then « customer.id » vaut « CUS-20931 » avec l'origine « memory customers.yaml »
    And la valeur « CUS-20931 » de « customer.id » n'est plus proposée à la promotion

  @AC-02 @edge-case
  Scenario: S5_Une valeur promue pour un champ sans fichier crée .foundry/memory/order.status.yaml
    Given Claire a corrigé « order.status » en « SHIPPED » dans 3 propositions
    When Claire promeut « SHIPPED » de « order.status » et prévisualise la PR
    Then la prévisualisation crée le fichier « .foundry/memory/order.status.yaml » avec les lignes « order.status: » et « - SHIPPED »

  @AC-03 @happy-path
  Scenario: S6_Claire rejette CUS-00000 et il n'est plus jamais proposé
    Given Claire a corrigé « customer.id » en « CUS-00000 » dans 3 propositions
    When Claire rejette « CUS-00000 » de « customer.id »
    And Claire corrige encore « customer.id » en « CUS-00000 »
    Then aucune valeur n'est proposée à la promotion
    And la promotion de « CUS-00000 » de « customer.id » est refusée sans qu'aucune PR ne soit préparée

  @AC-03 @isolation
  Scenario: S7_Les valeurs apprises par payments-team restent invisibles de claims-team
    Given Claire a corrigé « customer.id » en « CUS-20931 » dans 3 propositions
    And « claims-team » a autorisé le dépôt « claims/claims-api »
    When un membre de « claims-team » ouvre la mémoire de son équipe
    Then aucune valeur n'est proposée à la promotion
    And la promotion de « CUS-20931 » de « customer.id » par « claims-team » est refusée sans qu'aucune PR ne soit préparée

  @error-case
  Scenario: S8_Ni un secret, ni une valeur masquée, ni un champ de mot de passe ne sont jamais appris
    Given Claire a corrigé « customer.password » en « Sup3r-Secret » dans 3 propositions
    And Claire a corrigé « customer.id » en « *** » dans 3 propositions
    And Claire a corrigé « customer.token » en « ghp_abcdefghijklmnopqrstuvwxyz0123456789AB » dans 3 propositions
    When Claire ouvre la mémoire de son équipe
    Then aucune valeur n'est proposée à la promotion
