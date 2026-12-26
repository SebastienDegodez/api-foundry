@sdk-regeneration
Feature: Régénérer le SDK par une PR de la CI du dépôt quand un nouveau contrat est en vigueur

  Inès, propriétaire de l'API acme-payments dans payments-team, merge un nouveau contrat dans payments-team/acme-payments-api.
  Quand Foundry l'importe et qu'il est en vigueur, il déclenche la CI du dépôt SDK en nommant le dépôt et le commit du contrat,
  une seule fois par version. La CI, qui présente le jeton signé par sa forge, lit alors dans Foundry le contrat à ce commit,
  octet pour octet, et rien d'autre : ni le contrat d'une autre API, ni un commit que Foundry n'a pas importé. Elle régénère
  Generated/, le contrat et le manifeste, monte la version du SDK, et laisse le reste à l'équipe. Un déclenchement perdu n'empêche jamais un import : la
  vérification planifiée le rattrape.

  Background:
    Given l'API acme-payments en version 2.3.0, propriété de payments-team, importée de payments-team/acme-payments-api
    And payments-team/acme-payments-sdk-dotnet donné comme dépôt SDK .NET d'acme-payments, autonome sur le contrat 2.3.0
    And Foundry a déjà suivi le contrat 2.3.0

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Le contrat 2.4.0 importé déclenche la CI du dépôt SDK avec son dépôt et son commit
    Given le contrat 2.4.0 mergé dans payments-team/acme-payments-api au commit 3f9c2a1
    When Foundry importe acme-payments 2.4.0
    Then Foundry déclenche une fois la CI de payments-team/acme-payments-sdk-dotnet pour acme-payments 2.4.0 avec « payments-team/acme-payments-api @ 3f9c2a1 »

  @AC-01 @edge-case
  Scenario: S2_Une version déjà suivie ne déclenche pas une seconde fois
    Given le contrat 2.4.0 mergé dans payments-team/acme-payments-api au commit 3f9c2a1
    And Foundry importe acme-payments 2.4.0
    When Foundry relit les APIs importées
    Then Foundry n'a déclenché la CI de payments-team/acme-payments-sdk-dotnet qu'une fois

  @Q4 @edge-case
  Scenario: S3_Une version seulement proposée ne déclenche rien
    Given le contrat 2.4.0 seulement proposé par une PR et servi par le mock
    When Foundry relit les APIs importées
    Then Foundry ne déclenche aucune CI
    And la dernière version importée d'acme-payments reste 2.3.0

  @AC-03 @error-case
  Scenario: S4_Un déclenchement perdu n'empêche pas l'import, et la CI lit quand même la nouvelle version
    Given le contrat 2.4.0 mergé dans payments-team/acme-payments-api au commit 3f9c2a1
    And GitHub refuse les déclenchements
    When Foundry importe acme-payments 2.4.0
    Then l'import n'échoue pas
    And la CI du dépôt SDK, sur sa branche par défaut, lit que la dernière version importée est 2.4.0, de payments-team/acme-payments-api @ 3f9c2a1

  @AC-01 @error-case
  Scenario: S5_Quand le dépôt du contrat ne répond pas, l'import suivant reprend
    Given le contrat 2.4.0 mergé dans payments-team/acme-payments-api au commit 3f9c2a1
    And payments-team/acme-payments-api ne répond pas
    And Foundry importe acme-payments 2.4.0
    When payments-team/acme-payments-api répond de nouveau et Foundry relit les APIs importées
    Then Foundry déclenche une fois la CI de payments-team/acme-payments-sdk-dotnet pour acme-payments 2.4.0 avec « payments-team/acme-payments-api @ 3f9c2a1 »

  @AC-01 @edge-case
  Scenario Outline: S6_Un dépôt SDK qui n'a rien à régénérer n'est pas déclenché
    Given le dépôt SDK est <état>
    And le contrat 2.4.0 mergé dans payments-team/acme-payments-api au commit 3f9c2a1
    When Foundry importe acme-payments 2.4.0
    Then Foundry ne déclenche aucune CI

    Examples:
      | état                            |
      | à initialiser                   |
      | en cours d'initialisation       |
      | déjà autonome sur le contrat 2.4.0 |
      | dans un état inconnu            |

  @AC-01 @happy-path
  Scenario: S7_La CI du dépôt SDK reçoit le contrat du commit octet pour octet
    Given Foundry a suivi le contrat 2.4.0 de payments-team/acme-payments-api au commit 3f9c2a1
    When la CI du dépôt SDK, sur sa branche par défaut, demande le contrat de payments-team/acme-payments-api au commit 3f9c2a1
    Then elle reçoit les octets du fichier de ce commit

  @AC-01 @edge-case
  Scenario: S8_Une ancienne version suivie reste lisible à son commit
    Given Foundry a suivi le contrat 2.4.0 de payments-team/acme-payments-api au commit 3f9c2a1
    When la CI du dépôt SDK, sur sa branche par défaut, demande le contrat de payments-team/acme-payments-api au commit de la version 2.3.0
    Then elle reçoit les octets du fichier de ce commit

  @Q3 @error-case
  Scenario Outline: S9_Une CI qui n'est pas celle du dépôt SDK sur sa branche par défaut est refusée
    Given Foundry a suivi le contrat 2.4.0 de payments-team/acme-payments-api au commit 3f9c2a1
    When <CI> demande la dernière version importée d'acme-payments
    Then Foundry refuse : le contrat d'acme-payments est réservé à la CI de son dépôt SDK et à son équipe

    Examples:
      | CI                                                          |
      | la CI d'un fork du dépôt SDK                                |
      | la CI du dépôt SDK, sur une autre branche                   |
      | la CI du dépôt SDK, sur un tag du nom de la branche par défaut |
      | la CI du dépôt SDK, pour une pull request                   |
      | la CI du dépôt SDK, pour une pull request vers sa branche par défaut |
      | la CI du dépôt SDK, pour un commentaire                     |

  @Q3 @error-case
  Scenario Outline: S10_La CI d'un dépôt SDK ne lit pas le contrat d'une autre API, connue ou non
    When la CI du dépôt SDK, sur sa branche par défaut, demande la dernière version importée d'<api>
    Then Foundry refuse : le contrat d'<api> est réservé à la CI de son dépôt SDK et à son équipe

    Examples:
      | api          |
      | acme-ledger  |
      | acme-unknown |

  @AC-01 @error-case
  Scenario Outline: S11_Un commit ou un dépôt que Foundry n'a pas importé pour l'API est refusé de la même façon
    When la CI du dépôt SDK, sur sa branche par défaut, demande le contrat de <dépôt> au commit <commit>
    Then Foundry refuse : ce contrat d'acme-payments n'a pas été importé

    Examples:
      | dépôt                            | commit  |
      | payments-team/acme-payments-api  | 9999999 |
      | payments-team/acme-ledger-api    | 2.3.0   |

  @AC-01 @happy-path
  Scenario: S12_Inès lit la dernière version importée, pas Karim
    When Inès, membre de payments-team, demande la dernière version importée d'acme-payments
    Then elle lit que la dernière version importée est 2.3.0
    When Karim, membre de checkout-team, demande la dernière version importée d'acme-payments
    Then Foundry refuse : le contrat d'acme-payments est réservé à la CI de son dépôt SDK et à son équipe
    When un partenaire de globex demande la dernière version importée d'acme-payments
    Then Foundry refuse : le contrat d'un SDK n'est pas lu par une entreprise partenaire

  @AC-01 @AC-02 @happy-path
  Scenario: S13_Le mode projet régénère Generated/, le contrat et le manifeste, dit sa version, et rien d'autre
    Given le dépôt SDK récupéré, avec le csproj modifié par Lucas et Custom/RefundsExtensions.cs ajouté
    And Foundry a suivi le contrat 2.4.0 de payments-team/acme-payments-api au commit 3f9c2a1
    When la CI lance « foundry client generate acme-payments --project »
    Then Generated/ est ce que Kiota écrit depuis le contrat 2.4.0, dont le seul serveur est le mock
    And le manifeste dit 2.4.0, de payments-team/acme-payments-api @ 3f9c2a1, et garde ses autres champs
    And le projet garde ce que Lucas y a écrit et passe en version 1.0.1, que le CHANGELOG raconte
    And rien d'autre n'a changé

  @AC-03 @edge-case
  Scenario: S14_Un manifeste déjà sur la dernière version importée ne régénère rien
    Given le dépôt SDK récupéré, avec le csproj modifié par Lucas et Custom/RefundsExtensions.cs ajouté
    When la CI lance « foundry client generate acme-payments --project »
    Then le SDK est déjà sur 2.3.0 et aucun fichier n'a changé

  @Q3 @error-case
  Scenario: S15_Un dépôt SDK recréé sous le même nom ne lit rien et n'est pas déclenché
    Given Foundry a suivi le contrat 2.4.0 de payments-team/acme-payments-api au commit 3f9c2a1
    And payments-team/acme-payments-sdk-dotnet est supprimé, puis recréé sous le même nom
    When la CI du nouveau dépôt demande la dernière version importée d'acme-payments
    Then Foundry refuse : le contrat d'acme-payments est réservé à la CI de son dépôt SDK et à son équipe
    Given le contrat 2.5.0 mergé dans payments-team/acme-payments-api au commit 4a0d3b2
    When Foundry importe acme-payments 2.5.0
    Then Foundry signale que payments-team/acme-payments-sdk-dotnet n'est plus le dépôt qu'il connaissait
    And Foundry n'a déclenché la CI de payments-team/acme-payments-sdk-dotnet qu'une fois

  @AC-01 @error-case
  Scenario: S16_Une version dont le commit est introuvable est signalée une fois, puis cherchée de loin en loin
    When Foundry importe acme-payments 2.4.0
    And Foundry relit les APIs importées
    Then Foundry a signalé une fois qu'acme-payments 2.4.0 n'est pas suivie
    And Foundry n'a cherché son commit qu'une fois
    And la dernière version importée d'acme-payments reste 2.3.0
    Given le contrat 2.4.0 mergé dans payments-team/acme-payments-api au commit 3f9c2a1
    When 6 heures passent et Foundry relit les APIs importées
    Then Foundry déclenche une fois la CI de payments-team/acme-payments-sdk-dotnet pour acme-payments 2.4.0 avec « payments-team/acme-payments-api @ 3f9c2a1 »

  @AC-01 @error-case
  Scenario: S17_Foundry qui s'arrête juste après avoir noté une version la dit quand même
    Given le contrat 2.4.0 mergé dans payments-team/acme-payments-api au commit 3f9c2a1
    And Foundry s'arrête dès qu'il a noté une version
    When Foundry importe acme-payments 2.4.0
    Then Foundry déclenche une fois la CI de payments-team/acme-payments-sdk-dotnet pour acme-payments 2.4.0 avec « payments-team/acme-payments-api @ 3f9c2a1 »

  @Q3 @error-case
  Scenario: S18_Un fork du dépôt SDK ne reçoit pas le contrat, même en nommant un commit suivi
    Given Foundry a suivi le contrat 2.4.0 de payments-team/acme-payments-api au commit 3f9c2a1
    When la CI d'un fork du dépôt SDK demande le contrat de payments-team/acme-payments-api au commit 3f9c2a1
    Then Foundry refuse : le contrat d'acme-payments est réservé à la CI de son dépôt SDK et à son équipe
    And elle ne reçoit aucun octet du contrat

  @AC-02 @AC-04 @edge-case
  Scenario: S19_La CI lit quels changements de la version ont un guide de migration publié
    Given Foundry a suivi le contrat 2.4.0 de payments-team/acme-payments-api au commit 3f9c2a1
    And la version 2.4.0 a retiré refundId puis status de la réponse de refunds.create
    And payments-team a publié le guide de migration du retrait de refundId, pas celui de status
    When la CI du dépôt SDK, sur sa branche par défaut, demande la dernière version importée d'acme-payments
    Then elle lit que seul le retrait de refundId a un guide publié

  @Q3 @error-case
  Scenario: S20_Le pipeline révoqué du dépôt SDK ne lit rien et n'est pas déclenché, jusqu'à ce qu'il soit autorisé de nouveau
    Given Foundry a suivi le contrat 2.4.0 de payments-team/acme-payments-api au commit 3f9c2a1
    And Inès a révoqué le pipeline de payments-team/acme-payments-sdk-dotnet pour acme-payments
    When la CI du dépôt SDK, sur sa branche par défaut, demande la dernière version importée d'acme-payments
    Then Foundry refuse : le contrat d'acme-payments est réservé à la CI de son dépôt SDK et à son équipe
    When la CI du dépôt SDK, sur sa branche par défaut, demande le contrat de payments-team/acme-payments-api au commit 3f9c2a1
    Then Foundry refuse : le contrat d'acme-payments est réservé à la CI de son dépôt SDK et à son équipe
    And elle ne reçoit aucun octet du contrat
    Given le contrat 2.5.0 mergé dans payments-team/acme-payments-api au commit 4a0d3b2
    When Foundry importe acme-payments 2.5.0
    Then l'import n'échoue pas
    And Foundry n'a déclenché la CI de payments-team/acme-payments-sdk-dotnet qu'une fois
    Given Inès a autorisé de nouveau le pipeline de payments-team/acme-payments-sdk-dotnet pour acme-payments
    When Foundry relit les APIs importées
    Then la CI du dépôt SDK, sur sa branche par défaut, lit que la dernière version importée est 2.5.0, de payments-team/acme-payments-api @ 4a0d3b2
