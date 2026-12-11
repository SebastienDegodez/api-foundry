@proposal-accepted-by-microcks
Feature: Une proposition que Microcks accepte, ou qui dit ce qui reste à compléter

  Karim lance « foundry generate » dans la CI d'un dépôt de contrats. La proposition passe le test de Microcks, ou le
  rapport dit exactement ce qui reste à compléter, afin qu'aucune proposition que Microcks refuse ne sorte sans le dire
  (issue #615). Foundry n'invente aucune valeur métier : il ne résout seul que ce qui se déduit du contrat (les deux
  valeurs d'un booléen, un identifiant numéroté comme un paramètre de chemin, le code d'un statut, une clé de dispatch
  libre) et signale le reste. Chaque valeur qu'il déduit ainsi est signalée à relire, pour qu'un agent IA qui passe après lui
  ne la prenne pas pour définitive. Les contrats sont ceux du dépôt microcks-agentic-workflow.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim voit nommé le champ obligatoire que rien ne résout, sans valeur inventée
    Given le contrat « claims-and-contracts » et un espace d'équipe sans dictionnaire ni IA
    When Karim lance foundry generate
    Then le rapport nomme « type » comme valeur obligatoire à compléter dans « nominal » de « GET /customers/{customerId}/open-items »
    And la proposition ne contient aucune valeur pour « type » dans « nominal » de « GET /customers/{customerId}/open-items »
    And chaque champ obligatoire que le contrôle « Corps conformes au contrat » trouve absent de ce « nominal » est nommé par le rapport

  @AC-02 @error-case
  Scenario: S2_Karim voit les corps hors schéma listés par les contrôles, sans que l'écriture soit bloquée
    Given le contrat « customer-accounts » et une proposition où « nominal » n'a ni « customerId » ni « name » et où « declared-error-404 » a pour corps {}
    When Karim lance foundry generate
    Then le contrôle « Corps conformes au contrat » liste « nominal » (customerId, name) et « declared-error-404 » (code)
    And les fichiers de la proposition sont écrits

  @AC-02 @happy-path
  Scenario: S9_Karim voit le contrôle des corps ne lister que le nom d'entreprise laissé à compléter
    Given le contrat « customer-accounts » et un espace d'équipe sans dictionnaire ni IA
    When Karim lance foundry generate
    Then le contrôle « Corps conformes au contrat » liste seulement « nominal » (name)
    And les fichiers de la proposition générée sont écrits

  @AC-03 @happy-path
  Scenario: S3_Karim obtient l'en-tête Accept là où l'opération répond en plusieurs types de média
    Given le contrat « pastry » et un espace d'équipe sans dictionnaire ni IA
    When Karim lance foundry generate
    Then « nominal » de « GET /pastry/{name} » et de « PATCH /pastry/{name} » demande « application/json » par l'en-tête Accept
    And « nominal » de « GET /pastry », qui ne répond qu'en JSON, n'a pas d'en-tête Accept

  @AC-05 @happy-path
  Scenario: S4_Karim retrouve ses booléens requis, avec la même valeur d'une génération à l'autre, signalés à relire
    Given le contrat « claims-and-contracts » et un espace d'équipe sans dictionnaire ni IA
    When Karim lance foundry generate deux fois avec la même graine
    Then « litigation » et « pendingTermination » ont une valeur dans « nominal » de « GET /customers/{customerId}/open-items »
    And ces valeurs sont les mêmes aux deux générations
    And le rapport signale « litigation » et « pendingTermination » comme valeurs déduites à relire dans « nominal » de « GET /customers/{customerId}/open-items »

  @AC-06 @happy-path
  Scenario: S5_Karim obtient l'identifiant requis numéroté comme un paramètre de chemin, signalé comme valeur générique
    Given le contrat « claims-and-contracts » et un espace d'équipe sans dictionnaire ni IA
    When Karim lance foundry generate
    Then « claimId » vaut « claimId-1 » dans « nominal » de « GET /customers/{customerId}/open-items »
    And le rapport signale « claimId » comme valeur générique dans « nominal » de « GET /customers/{customerId}/open-items »

  @AC-07 @happy-path
  Scenario: S6_Karim obtient le code d'une erreur déclarée depuis son statut, signalé à relire
    Given le contrat « customer-accounts » et un espace d'équipe sans dictionnaire ni IA
    When Karim lance foundry generate
    Then « declared-error-404 » de « GET /customers/by-siren/{siren} » répond {"code": "NOT_FOUND"}
    And le rapport signale « code » comme valeur déduite à relire dans « declared-error-404 » de « GET /customers/by-siren/{siren} »

  @AC-08 @edge-case
  Scenario: S7_Karim obtient une clé de dispatch que les exemples du contrat ne prennent pas déjà
    Given le contrat « pastry » dont les exemples prennent déjà « name » = « Eclair Cafe » et « Millefeuille » pour « GET /pastry/{name} »
    When Karim lance foundry generate
    Then « nominal » de « GET /pastry/{name} » prend un autre « name » que ceux des exemples du contrat

  @AC-04 @happy-path
  Scenario Outline: S8_Karim livre à Microcks une proposition dont les corps suivent le contrat et dont chaque exemple a sa clé
    Given le contrat « <contrat> » et les dictionnaires d'équipe « <dictionnaires> »
    When Karim lance foundry generate
    Then le contrôle « Corps conformes au contrat » réussit
    And chaque exemple d'une opération qui répond en plusieurs types de média demande le sien par l'en-tête Accept
    And aucun exemple ne reprend la clé de dispatch d'un exemple du contrat

    Examples:
      | contrat              | dictionnaires                                            |
      | pastry               | aucun                                                    |
      | claims-and-contracts | claimId.csv = CLM-2026-0001, type.csv = water-damage     |
      | customer-accounts    | name.csv = Boulangerie Martin                            |
