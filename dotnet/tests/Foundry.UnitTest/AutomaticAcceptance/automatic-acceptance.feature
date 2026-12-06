@automatic-acceptance
Feature: Fusionner automatiquement au-dessus du seuil

  Karim, développeur de l'Order API, laisse Foundry accepter seul les exemples dont le score de confiance atteint le
  seuil de son équipe, si son équipe l'autorise, afin de ne relire que les exemples douteux ; chaque acceptation
  automatique est journalisée au nom de la règle et annulable (E4.3, E1.13, §11 Audit). La règle s'écrit
  « autoAccept: true » dans « .foundry/config.yaml », avec un « confidenceThreshold » écrit ; sans elle, rien n'est
  accepté seul. Elle ne livre rien : la
  proposition part toujours par l'approbation, les contrôles d'E1.10 et la pull request qu'une personne ouvre. Les
  scénarios entrent par la soumission d'une proposition, telle qu'une génération la termine, puis par la commande
  d'annulation que l'écran Revue appelle, avec un entrepôt de propositions, un journal, une horloge et un dossier
  d'équipe en mémoire ; le HTTP et l'écran sont prouvés par les tests d'intégration de foundry-app.

  Background:
    Given il est 11:02

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Au-dessus du seuil autorisé, un exemple est accepté sans revue et journalisé au nom de la règle
    Given le fichier « .foundry/config.yaml » de « payments-team » écrit :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      """
    And une génération de « payments-team » propose « Order created » avec 3 valeurs « contract » et 1 valeur « dictionary customers.csv »
    And elle propose « Order at maximum » avec 2 valeurs « contract » et 3 valeurs « generators.format v1 »
    When la génération se termine
    Then « Order created » est accepté automatiquement
    And « Order at maximum » attend une décision
    And le journal de « payments-team » garde « Order created » accepté automatiquement par « team rule » à 11:02 pour « 0.95 ≥ 0.90 »
    And le journal de « payments-team » ne garde rien sur « Order at maximum »

  @AC-01 @edge-case
  Scenario: S2_Un exemple dont le score égale le seuil est accepté
    Given le fichier « .foundry/config.yaml » de « payments-team » écrit :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      """
    And une génération de « payments-team » propose « Order from the scenario » avec 2 valeurs « gherkin features/order.feature#create »
    When la génération se termine
    Then « Order from the scenario » est accepté automatiquement

  @AC-01 @edge-case
  Scenario: S3_Un exemple accepté automatiquement compte comme décidé pour l'approbation
    Given le fichier « .foundry/config.yaml » de « payments-team » écrit :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      """
    And une génération de « payments-team » propose « Order created » avec 3 valeurs « contract » et 1 valeur « dictionary customers.csv »
    When la génération se termine
    And Karim approuve la proposition de l'Order API
    Then la proposition est approuvée

  @AC-02 @happy-path
  Scenario: S4_Un exemple IA à 0.95 n'est jamais accepté automatiquement
    Given le fichier « .foundry/config.yaml » de « payments-team » écrit :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      """
    And une génération de « payments-team » propose « Order by AI » avec 11 valeurs « contract » et 1 valeur « ai copilot-cli gpt-4.1 »
    And elle propose « Order by a skill » avec 11 valeurs « contract » et 1 valeur « ai copilot-cli gpt-4.1 skill order-rules@a41f9c2 »
    When la génération se termine
    Then « Order by AI » a le score 0.95
    And « Order by AI » attend une décision
    And « Order by a skill » attend une décision
    And le journal de « payments-team » est vide

  @AC-02 @happy-path
  Scenario: S5_Une équipe sans autorisation n'a aucune fusion automatique
    Given le fichier « .foundry/config.yaml » de « claims-team » écrit :
      """
      confidenceThreshold: 0.90
      """
    And une génération de « claims-team » propose « Claim created » avec 4 valeurs « contract »
    When la génération se termine
    Then « Claim created » attend une décision
    And le journal de « claims-team » est vide

  @AC-02 @error-path
  Scenario Outline: S6_Seul « autoAccept: true » autorise la fusion automatique
    Given le fichier « .foundry/config.yaml » de « claims-team » écrit :
      """
      confidenceThreshold: 0.90
      <règle>
      """
    And une génération de « claims-team » propose « Claim created » avec 4 valeurs « contract »
    When la génération se termine
    Then « Claim created » attend une décision

    Examples:
      | règle              |
      | autoAccept: yes    |
      | autoAccept: false  |
      | autoAccept: "true" |
      | # autoAccept: true |

  @AC-02 @error-path
  Scenario: S7_Un seuil invalide ne décide rien, même autorisé
    Given le fichier « .foundry/config.yaml » de « payments-team » écrit :
      """
      confidenceThreshold: 0,90
      autoAccept: true
      """
    And une génération de « payments-team » propose « Order created » avec 4 valeurs « contract »
    When la génération se termine
    Then « Order created » attend une décision
    And la revue dit que la fusion automatique est autorisée et que le seuil est invalide

  @AC-02 @error-path
  Scenario: S8_Une configuration illisible n'autorise rien
    Given le fichier « .foundry/config.yaml » de « payments-team » ne se lit pas
    And une génération de « payments-team » propose « Order created » avec 4 valeurs « contract »
    When la génération se termine
    Then « Order created » attend une décision
    And la revue dit que la fusion automatique n'est pas autorisée

  @AC-02 @error-path
  Scenario: S9_Une valeur masquée, d'origine inconnue ou une note laisse l'exemple à une personne
    Given le fichier « .foundry/config.yaml » de « payments-team » écrit :
      """
      confidenceThreshold: 0.00
      autoAccept: true
      """
    And une génération de « payments-team » propose « Masked customer » avec 3 valeurs « contract » et 1 valeur « traffic masked »
    And elle propose « Unknown origin » avec 3 valeurs « contract » et 1 valeur « somewhere »
    And elle propose « Masked note » avec 4 valeurs « contract » et la note « MaskedValueToComplete »
    And elle propose « Template note » avec 4 valeurs « contract » et la note « ObservedTemplate »
    And elle propose « Untraced » sans valeur
    When la génération se termine
    Then « Masked customer » attend une décision
    And « Unknown origin » attend une décision
    And « Masked note » attend une décision
    And « Template note » attend une décision
    And « Untraced » attend une décision

  @AC-02 @error-path
  Scenario: S10_Un contrôle qui échoue, un secret par exemple, laisse tout à une personne
    Given le fichier « .foundry/config.yaml » de « payments-team » écrit :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      """
    And une génération de « payments-team » propose « Order created » avec 4 valeurs « contract »
    And le fichier proposé contient aussi la clé « AKIA2E0A8F3B244C9986 »
    When la génération se termine
    Then « Order created » attend une décision
    And le journal de « payments-team » est vide

  @AC-03 @happy-path
  Scenario: S11_Annulée avant l'approbation, la fusion automatique rend l'exemple à une personne
    Given le fichier « .foundry/config.yaml » de « payments-team » écrit :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      """
    And une génération de « payments-team » propose « Order created » avec 4 valeurs « contract »
    And la génération se termine
    And il est 11:20
    When Karim annule la fusion automatique de « Order created »
    Then « Order created » attend une décision
    And aucune PR de retrait n'est proposée
    And le journal de « payments-team » garde l'annulation de « Order created » par « Karim » à 11:20

  @AC-03 @happy-path
  Scenario: S12_Annulée après l'approbation, la fusion automatique propose une PR de retrait de l'exemple
    Given le fichier « .foundry/config.yaml » de « payments-team » écrit :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      """
    And une génération de « payments-team » propose « Order created » avec 4 valeurs « contract »
    And elle propose « Order cancelled » avec 4 valeurs « contract »
    And la génération se termine
    And Karim approuve la proposition de l'Order API
    When Karim annule la fusion automatique de « Order created »
    Then une PR de retrait est proposée dont les fichiers ne gardent que « Order cancelled »
    And la PR de retrait n'a aucun exemple à décider et note le retrait de « Order created »
    And la proposition approuvée reste telle qu'elle a été approuvée
    And le journal de « payments-team » garde l'annulation de « Order created » par « Karim » avec la PR de retrait

  @AC-03 @error-path
  Scenario: S13_Une fusion automatique ne s'annule qu'une fois
    Given le fichier « .foundry/config.yaml » de « payments-team » écrit :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      """
    And une génération de « payments-team » propose « Order created » avec 4 valeurs « contract »
    And la génération se termine
    And Karim approuve la proposition de l'Order API
    And Karim annule la fusion automatique de « Order created »
    When Karim annule la fusion automatique de « Order created »
    Then l'annulation est refusée : « Order created » n'est pas accepté automatiquement
    And le journal de « payments-team » garde une seule annulation

  @AC-03 @error-path
  Scenario: S14_Un exemple accepté par une personne n'a pas de fusion automatique à annuler
    Given le fichier « .foundry/config.yaml » de « claims-team » écrit :
      """
      confidenceThreshold: 0.90
      """
    And une génération de « claims-team » propose « Claim created » avec 4 valeurs « contract »
    And la génération se termine
    And Karim accepte « Claim created »
    When Karim annule la fusion automatique de « Claim created »
    Then l'annulation est refusée : « Claim created » n'est pas accepté automatiquement
    And « Claim created » reste accepté

  @AC-02 @error-path
  Scenario: S15_Sans seuil écrit, la règle n'accepte rien
    Given le fichier « .foundry/config.yaml » de « payments-team » écrit :
      """
      autoAccept: true
      """
    And une génération de « payments-team » propose « Order created » avec 4 valeurs « contract »
    When la génération se termine
    Then « Order created » attend une décision
    And le journal de « payments-team » est vide

  @AC-02 @error-path
  Scenario: S16_Un « autoAccept: false » plus bas l'emporte
    Given le fichier « .foundry/config.yaml » de « payments-team » écrit :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoAccept: false
      """
    And une génération de « payments-team » propose « Order created » avec 4 valeurs « contract »
    When la génération se termine
    Then « Order created » attend une décision

  @AC-02 @error-path
  Scenario: S17_Un second document YAML n'autorise rien
    Given le fichier « .foundry/config.yaml » de « payments-team » écrit :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      ---
      autoAccept: false
      """
    And une génération de « payments-team » propose « Order created » avec 4 valeurs « contract »
    When la génération se termine
    Then « Order created » attend une décision

  @AC-01 @error-path
  Scenario: S18_Une acceptation que le journal n'a pas gardée laisse son exemple et les suivants à une personne
    Given le fichier « .foundry/config.yaml » de « payments-team » écrit :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      """
    And une génération de « payments-team » propose « Order created » avec 4 valeurs « contract »
    And elle propose « Order cancelled » avec 4 valeurs « contract »
    And elle propose « Order paid » avec 4 valeurs « contract »
    And le journal de l'équipe refuse sa 2e écriture
    When la génération se termine
    Then « Order created » est accepté automatiquement
    And « Order cancelled » attend une décision
    And « Order paid » attend une décision
    And le journal de « payments-team » garde « Order created » accepté automatiquement par « team rule » à 11:02 pour « 1.00 ≥ 0.90 »
    And le journal de « payments-team » ne garde rien sur « Order cancelled »

  @AC-03 @error-path
  Scenario: S19_Chaque PR de retrait retire toutes les fusions automatiques annulées jusque-là
    Given le fichier « .foundry/config.yaml » de « payments-team » écrit :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      """
    And une génération de « payments-team » propose « Order created » avec 4 valeurs « contract »
    And elle propose « Order cancelled » avec 4 valeurs « contract »
    And elle propose « Order paid » avec 4 valeurs « contract »
    And la génération se termine
    And Karim approuve la proposition de l'Order API
    And Karim annule la fusion automatique de « Order created »
    When Karim annule la fusion automatique de « Order cancelled »
    Then une PR de retrait est proposée dont les fichiers ne gardent que « Order paid »
    And « Order created » est retiré
    And « Order cancelled » est retiré
    And « Order paid » est accepté automatiquement
