@sdk-freshness
Feature: Voir dans l'onglet « SDK » si le SDK est à jour du contrat en vigueur

  Karim, développeur de checkout-team et consommateur d'acme-payments, veut savoir s'il peut se servir du SDK .NET pour la
  nouvelle opération dont il a besoin. L'onglet « SDK » compare le contrat dont est tiré le code de la branche par défaut du
  dépôt SDK au contrat en vigueur, et montre la PR de régénération quand elle est ouverte. Le dépôt est autonome : Foundry lit
  son état sur la forge et ne le pilote pas. Cet état est gardé 5 minutes. Un dépôt illisible est « état inconnu », et le reste
  de la page s'affiche.

  Background:
    Given payments-team/acme-payments-sdk-dotnet donné comme dépôt SDK .NET d'acme-payments, généré sur le contrat 2.4.0

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Un SDK généré sur le contrat en vigueur est à jour
    Given acme-payments 2.4.0 en vigueur
    When Karim ouvre l'onglet « SDK » d'acme-payments
    Then il lit « .NET · à jour · contrat 2.4.0 »
    And aucune PR n'est montrée

  @AC-02 @happy-path
  Scenario: S2_Une régénération en relecture est montrée avec le lien de sa PR
    Given acme-payments 2.5.0 en vigueur
    And la PR de régénération 2.5.0 ouverte dans le dépôt SDK
    When Karim ouvre l'onglet « SDK » d'acme-payments
    Then il lit « .NET · contrat 2.4.0 · régénération 2.5.0 en relecture »
    And le lien mène à la PR de régénération

  @AC-02 @edge-case
  Scenario: S3_La PR encore ouverte sur une version dépassée montre la version qu'elle propose vraiment
    Given acme-payments 2.6.0 en vigueur
    And la PR de régénération 2.5.0 ouverte dans le dépôt SDK
    When Karim ouvre l'onglet « SDK » d'acme-payments
    Then il lit « .NET · contrat 2.4.0 · régénération 2.5.0 en relecture »

  @AC-03 @error-case
  Scenario: S4_L'application Foundry retirée du dépôt laisse l'état inconnu, sans erreur
    Given acme-payments 2.4.0 en vigueur
    And l'application Foundry retirée du dépôt SDK
    When Karim ouvre l'onglet « SDK » d'acme-payments
    Then il lit « .NET · état inconnu »
    And le dépôt reste un lien vers https://github.com/payments-team/acme-payments-sdk-dotnet

  @AC-04 @happy-path
  Scenario: S5_Un SDK en retard sans PR ouverte dit la régénération attendue
    Given acme-payments 2.5.0 en vigueur
    When Karim ouvre l'onglet « SDK » d'acme-payments
    Then il lit « .NET · contrat 2.4.0 · régénération 2.5.0 attendue »
    And aucune PR n'est montrée

  @AC-01 @edge-case
  Scenario: S6_Sans contrat en vigueur, rien à comparer : l'onglet dit seulement le contrat du SDK
    Given acme-payments sans contrat en vigueur
    When Karim ouvre l'onglet « SDK » d'acme-payments
    Then il lit « .NET · autonome · contrat 2.4.0 »

  @AC-04 @edge-case
  Scenario: S7_L'état lu sur la forge est gardé 5 minutes
    Given acme-payments 2.5.0 en vigueur
    And Karim a ouvert l'onglet « SDK » d'acme-payments
    And la PR de régénération 2.5.0 ouverte dans le dépôt SDK
    When Karim ouvre l'onglet « SDK » d'acme-payments 4 minutes plus tard
    Then il lit « .NET · contrat 2.4.0 · régénération 2.5.0 attendue »
    And la forge n'a été lue qu'une fois
    When Karim ouvre l'onglet « SDK » d'acme-payments 1 minute plus tard
    Then il lit « .NET · contrat 2.4.0 · régénération 2.5.0 en relecture »

  @AC-03 @edge-case
  Scenario: S8_Un état inconnu n'est pas gardé : le dépôt est relu dès l'affichage suivant
    Given acme-payments 2.4.0 en vigueur
    And l'application Foundry retirée du dépôt SDK
    And Karim a ouvert l'onglet « SDK » d'acme-payments
    And l'application Foundry de nouveau installée sur le dépôt SDK
    When Karim ouvre l'onglet « SDK » d'acme-payments
    Then il lit « .NET · à jour · contrat 2.4.0 »

  @AC-01 @edge-case
  Scenario: S9_Une version seulement proposée, déjà servie par le mock, ne met pas le SDK en retard
    Given acme-payments 2.4.0 en vigueur
    And le mock d'acme-payments sert 2.5.0, qu'une PR de contrat propose encore
    When Karim ouvre l'onglet « SDK » d'acme-payments
    Then il lit « .NET · à jour · contrat 2.4.0 »

  @AC-02 @edge-case
  Scenario: S10_Un SDK en retard garde le lien de sa régénération pendant qu'une autre version est proposée
    Given acme-payments 2.5.0 en vigueur
    And le mock d'acme-payments sert 2.6.0, qu'une PR de contrat propose encore
    And la PR de régénération 2.5.0 ouverte dans le dépôt SDK
    When Karim ouvre l'onglet « SDK » d'acme-payments
    Then il lit « .NET · contrat 2.4.0 · régénération 2.5.0 en relecture »
    And le lien mène à la PR de régénération
