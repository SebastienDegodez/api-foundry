@automatic-merge
Feature: Fusionner automatiquement la pull request au-dessus du seuil

  Karim, développeur de l'Order API, laisse Foundry fusionner seul, sur la forge, la pull request que Foundry a ouverte
  pour une proposition dont la règle d'équipe a accepté chaque exemple, si son équipe l'autorise : il ne relit que les
  exemples douteux, et toute fusion automatique est journalisée au nom de la règle et annulable (E4.3, E1.13, §11
  Audit). La règle s'écrit « autoMerge: true » dans « .foundry/config.yaml », à côté de « autoAccept: true » et d'un
  « confidenceThreshold » valide ; le dépôt doit être celui que l'administrateur a lié à l'équipe, et à elle seule.
  Foundry fusionne seulement la PR du numéro que la forge lui a donné, à la tête qu'il a poussée, quand la forge la dit
  fusionnable avec ses contrôles requis au vert, sans jamais contourner une protection. Les scénarios entrent par la
  soumission d'une proposition, l'ouverture de sa pull request et les relances de la fusion, avec une forge, un
  entrepôt, un journal, une horloge et un dossier d'équipe en mémoire ; GitHub et Azure DevOps sont prouvés contre
  Microcks dans foundry-app.

  Background:
    Given l'heure de la fusion est 11:02
    And l'administrateur a lié « payments/order-api » à l'équipe « payments-team »

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Une PR dont chaque exemple est accepté par la règle est fusionnée sans revue et journalisée
    Given « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoMerge: true
      repositories:
        github:
          - payments/order-api
      """
    And « payments-team » génère « Order created » avec 4 valeurs « contract »
    And la forge dira la PR prête, de tête « a1b2c3d »
    When Karim ouvre la PR sur « payments/order-api »
    Then la forge a fusionné la PR en attendant la tête « a1b2c3d »
    And la fusion automatique est « merged »
    And le journal de fusion de « payments-team » garde « Order created » « automatically_merged » par « team rule » à 11:02 pour « https://github.com/payments/order-api/pull/42 · 9f8e7d6 »

  @AC-01 @happy-path
  Scenario: S2_Une PR dont les contrôles tournent attend, puis est fusionnée à la relance
    Given « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoMerge: true
      repositories:
        github:
          - payments/order-api
      """
    And « payments-team » génère « Order created » avec 4 valeurs « contract »
    And la forge dira la PR en attente : « required checks are running »
    When Karim ouvre la PR sur « payments/order-api »
    Then la forge n'a fusionné aucune PR
    And la fusion automatique est « awaiting »
    And le journal de fusion de « payments-team » ne garde aucune fusion
    Given l'heure de la fusion est 11:07
    And la forge dira la PR prête, de tête « a1b2c3d »
    When Foundry relance les fusions en attente
    Then la forge a fusionné la PR en attendant la tête « a1b2c3d »
    And le journal de fusion de « payments-team » garde « Order created » « automatically_merged » par « team rule » à 11:07 pour « https://github.com/payments/order-api/pull/42 · 9f8e7d6 »

  @AC-01 @edge-case
  Scenario Outline: S3_<cas> : la fusion s'arrête pour de bon, rien d'autre que ce que Foundry a poussé n'est fusionné
    Given « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoMerge: true
      repositories:
        github:
          - payments/order-api
      """
    And « payments-team » génère « Order created » avec 4 valeurs « contract »
    And la forge dira <forge>
    When Karim ouvre la PR sur « payments/order-api »
    Then la forge n'a fusionné aucune PR
    And la fusion automatique est « stopped »
    And le journal de fusion de « payments-team » garde « Order created » « automatic_merge_stopped » par « team rule » à 11:02 pour « <raison> »
    Given la forge dira la PR prête, de tête « a1b2c3d »
    When Foundry relance les fusions en attente
    Then la forge n'a fusionné aucune PR

    Examples:
      | cas                                          | forge                                                                            | raison                                    |
      | Un commit poussé sur la branche               | la PR prête, de tête « e4f5a6b »                                                  | head-changed · #42 · e4f5a6b              |
      | Une PR rouverte ou ouverte à nouveau          | la PR #43 prête, de tête « a1b2c3d »                                               | head-changed · #43 · a1b2c3d              |

  @AC-02 @happy-path
  Scenario: S4_Sans autoMerge, la PR attend une personne et la forge n'est pas sollicitée
    Given « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      repositories:
        github:
          - payments/order-api
      """
    And « payments-team » génère « Order created » avec 4 valeurs « contract »
    And la forge dira la PR prête, de tête « a1b2c3d »
    When Karim ouvre la PR sur « payments/order-api »
    Then la forge n'a été interrogée sur aucune PR
    And la fusion automatique est « none »
    And la fusion automatique n'est pas autorisée
    And le journal de fusion de « payments-team » ne garde aucune fusion

  @AC-02 @happy-path
  Scenario: S5_Un exemple IA, accepté par une personne, n'est jamais fusionné automatiquement
    Given « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoMerge: true
      repositories:
        github:
          - payments/order-api
      """
    And « payments-team » génère « Order created » avec 4 valeurs « contract »
    And la génération propose aussi « Order by AI » avec 4 valeurs « ai »
    And Karim accepte lui-même « Order by AI »
    And la forge dira la PR prête, de tête « a1b2c3d »
    When Karim ouvre la PR sur « payments/order-api »
    Then la forge n'a été interrogée sur aucune PR
    And la fusion automatique est « none »

  @AC-02 @edge-case
  Scenario: S6_Un dépôt commun, lié à aucune équipe, n'est jamais fusionné automatiquement
    Given « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoMerge: true
      repositories:
        github:
          - payments/order-api
          - payments/common-api
      """
    And « payments-team » génère « Order created » avec 4 valeurs « contract »
    And la forge dira la PR prête, de tête « a1b2c3d »
    Then Karim ne peut pas ouvrir la PR sur « payments/common-api », qu'aucun administrateur n'a liée à son équipe
    And la forge n'a été interrogée sur aucune PR
    And la fusion automatique est « none »

  @AC-02 @edge-case
  Scenario Outline: S7_<cas> : la fusion s'arrête pour de bon, la PR reste ouverte, le journal dit pourquoi
    Given « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoMerge: true
      repositories:
        github:
          - payments/order-api
      """
    And « payments-team » génère « Order created » avec 4 valeurs « contract »
    And la forge dira <forge>
    When Karim ouvre la PR sur « payments/order-api »
    Then la forge n'a fusionné aucune PR
    And la fusion automatique est « stopped »
    And le journal de fusion de « payments-team » garde « Order created » « automatic_merge_stopped » par « team rule » à 11:02 pour « <raison> »
    Given la forge dira la PR prête, de tête « a1b2c3d »
    When Foundry relance les fusions en attente
    Then la forge n'a fusionné aucune PR

    Examples:
      | cas                         | forge                                                              | raison                                         |
      | Conflits sur la forge        | la PR en conflit : « merge conflict »                               | forge-conflict · merge conflict                |
      | Une revue requise manque     | la PR prête, de tête « a1b2c3d », puis refusera : « Review required » | forge-refused · Review required                |
      | La PR fermée par une personne | la PR fermée : « closed »                                          | pull-request-closed · closed                   |
      | La PR reciblée par une personne | la PR reciblée sur « release/1.x », de tête « a1b2c3d »          | base-changed · release/1.x                     |

  @AC-02 @edge-case
  Scenario: S8_La règle retirée avant la relance arrête la fusion sans solliciter la forge
    Given « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoMerge: true
      repositories:
        github:
          - payments/order-api
      """
    And « payments-team » génère « Order created » avec 4 valeurs « contract »
    And la forge dira la PR en attente : « required checks are running »
    When Karim ouvre la PR sur « payments/order-api »
    And « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoMerge: false
      repositories:
        github:
          - payments/order-api
      """
    And Foundry relance les fusions en attente
    Then la forge a été interrogée 1 fois
    And la fusion automatique est « stopped »
    And le journal de fusion de « payments-team » garde « Order created » « automatic_merge_stopped » par « team rule » à 11:02 pour « rule-off »

  @AC-02 @edge-case
  Scenario: S9_Un contrôle qui échoue désormais arrête la fusion
    Given « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoMerge: true
      repositories:
        github:
          - payments/order-api
      """
    And « payments-team » génère « Order created » avec 4 valeurs « contract »
    And la forge dira la PR en attente : « required checks are running »
    When Karim ouvre la PR sur « payments/order-api »
    And un contrôle d'E1.10 échoue désormais sur la proposition
    And Foundry relance les fusions en attente
    Then la forge n'a fusionné aucune PR
    And le journal de fusion de « payments-team » garde « Order created » « automatic_merge_stopped » par « team rule » à 11:02 pour « check-failed »

  @AC-03 @happy-path
  Scenario: S10_Karim annule une fusion automatique : une PR de retrait est proposée, rien n'est fusionné seul
    Given « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoMerge: true
      repositories:
        github:
          - payments/order-api
      """
    And « payments-team » génère « Order created » avec 4 valeurs « contract »
    And la forge dira la PR prête, de tête « a1b2c3d »
    And Karim ouvre la PR sur « payments/order-api »
    When Karim annule l'acceptation fusionnée de « Order created »
    Then une PR de retrait de « Order created » est proposée
    And le journal de fusion de « payments-team » garde l'annulation de « Order created » par « Karim »
    And la forge a fusionné 1 PR

  @AC-01 @edge-case
  Scenario: S11_La forge dit la tête déplacée pendant la fusion : arrêtée pour de bon, jamais relancée
    Given « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoMerge: true
      repositories:
        github:
          - payments/order-api
      """
    And « payments-team » génère « Order created » avec 4 valeurs « contract »
    And la forge dira la PR prête, de tête « a1b2c3d »
    And la forge dira que la tête a bougé pendant la fusion
    When Karim ouvre la PR sur « payments/order-api »
    Then la forge n'a fusionné aucune PR
    And la fusion automatique est « stopped »
    And le journal de fusion de « payments-team » garde « Order created » « automatic_merge_stopped » par « team rule » à 11:02 pour « head-changed · Head branch was modified »
    When Foundry relance les fusions en attente
    Then la forge n'a fusionné aucune PR

  @AC-03 @edge-case
  Scenario: S12_Une annulation arrivée pendant que la forge répond arrête la fusion avant qu'elle parte
    Given « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoMerge: true
      repositories:
        github:
          - payments/order-api
      """
    And « payments-team » génère « Order created » avec 4 valeurs « contract »
    And la forge dira la PR prête, de tête « a1b2c3d »
    And Karim annule l'acceptation de « Order created » pendant que Foundry lit la PR
    When Karim ouvre la PR sur « payments/order-api »
    Then la forge n'a fusionné aucune PR
    And la fusion automatique est « stopped »
    And le journal de fusion de « payments-team » garde « Order created » « automatic_merge_stopped » par « team rule » à 11:02 pour « not-accepted-by-rule »

  @AC-03 @edge-case
  Scenario: S13_Une annulation depuis un autre poste attend la fin de la fusion, puis propose le retrait
    Given « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoMerge: true
      repositories:
        github:
          - payments/order-api
      """
    And « payments-team » génère « Order created » avec 4 valeurs « contract »
    And la forge dira la PR prête, de tête « a1b2c3d »
    And Karim annule l'acceptation de « Order created » depuis un autre poste pendant que Foundry lit la PR
    When Karim ouvre la PR sur « payments/order-api »
    Then l'annulation a attendu la fin de la fusion
    And la forge a fusionné 1 PR
    And une PR de retrait de « Order created » est proposée

  @AC-02 @edge-case
  Scenario: S14_Une fusion qui attend la forge plus de 7 jours est abandonnée et journalisée
    Given « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoMerge: true
      repositories:
        github:
          - payments/order-api
      """
    And « payments-team » génère « Order created » avec 4 valeurs « contract »
    And la forge dira la PR en attente : « required checks are running »
    When Karim ouvre la PR sur « payments/order-api »
    And l'heure de la fusion est 11:03, 7 jours plus tard
    And Foundry relance les fusions en attente
    Then la forge n'a fusionné aucune PR
    And la fusion automatique est « stopped »
    And le journal de fusion de « payments-team » garde « Order created » « automatic_merge_stopped » par « team rule » à 11:03, 7 jours plus tard pour « expired · PT168H »

  @AC-02 @edge-case
  Scenario: S15_Un dépôt lié aussi à une autre équipe n'est plus fusionné automatiquement
    Given « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoMerge: true
      repositories:
        github:
          - payments/order-api
      """
    And « payments-team » génère « Order created » avec 4 valeurs « contract »
    And la forge dira la PR en attente : « required checks are running »
    When Karim ouvre la PR sur « payments/order-api »
    And l'administrateur lie aussi « payments/order-api » à l'équipe « orders-team »
    And Foundry relance les fusions en attente
    Then la forge a été interrogée 1 fois
    And la fusion automatique est « stopped »
    And le journal de fusion de « payments-team » garde « Order created » « automatic_merge_stopped » par « team rule » à 11:02 pour « shared-repository »

  @AC-01 @edge-case
  Scenario: S16_Une fusion dont le journal a manqué se rattrape à la lecture suivante, et ne se refait jamais
    Given « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoMerge: true
      repositories:
        github:
          - payments/order-api
      """
    And « payments-team » génère « Order created » avec 4 valeurs « contract »
    And la forge dira la PR prête, de tête « a1b2c3d »
    And le journal de fusion manquera sa 1re écriture
    When Karim ouvre la PR sur « payments/order-api »
    Then la forge a fusionné la PR en attendant la tête « a1b2c3d »
    And la fusion automatique est « merging »
    When Foundry relance les fusions en attente
    Then la fusion automatique est « merged »
    And le journal de fusion de « payments-team » garde « Order created » « automatically_merged » par « team rule » à 11:02 pour « https://github.com/payments/order-api/pull/42 · 9f8e7d6 »
    When Foundry reçoit de nouveau la PR ouverte
    Then la fusion automatique est « merged »
    And la forge a été interrogée 2 fois
    And la forge a fusionné 1 PR

  @AC-01 @edge-case
  Scenario: S17_Une PR fusionnée à la main n'est jamais journalisée comme la fusion de la règle
    Given « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoMerge: true
      repositories:
        github:
          - payments/order-api
      """
    And « payments-team » génère « Order created » avec 4 valeurs « contract »
    And la forge dira la PR déjà fusionnée dans « 9f8e7d6 », de tête « a1b2c3d »
    When Karim ouvre la PR sur « payments/order-api »
    Then la forge n'a fusionné aucune PR
    And la fusion automatique est « stopped »
    And le journal de fusion de « payments-team » garde « Order created » « automatic_merge_stopped » par « team rule » à 11:02 pour « merged-by-person · 9f8e7d6 »

  @AC-01 @edge-case
  Scenario: S18_Un journal manqué à moitié se complète sans rien journaliser deux fois
    Given « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoMerge: true
      repositories:
        github:
          - payments/order-api
      """
    And « payments-team » génère « Order created » avec 4 valeurs « contract »
    And la génération propose aussi « Order cancelled » avec 4 valeurs « contract »
    And la forge dira la PR prête, de tête « a1b2c3d »
    And le journal de fusion manquera sa 2e écriture
    When Karim ouvre la PR sur « payments/order-api »
    And Foundry relance les fusions en attente
    Then la fusion automatique est « merged »
    And la forge a fusionné 1 PR
    And le journal de fusion de « payments-team » garde « Order created » « automatically_merged » par « team rule » à 11:02 pour « https://github.com/payments/order-api/pull/42 · 9f8e7d6 »
    And le journal de fusion de « payments-team » garde « Order cancelled » « automatically_merged » par « team rule » à 11:02 pour « https://github.com/payments/order-api/pull/42 · 9f8e7d6 »

  @AC-03 @edge-case
  Scenario: S19_Une annulation pendant que la forge achève la fusion attend la parole de la forge
    Given « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoMerge: true
      repositories:
        github:
          - payments/order-api
      """
    And « payments-team » génère « Order created » avec 4 valeurs « contract »
    And la forge dira la PR prête, de tête « a1b2c3d »
    And la forge dira que l'achèvement de la fusion est en cours
    When Karim ouvre la PR sur « payments/order-api »
    Then la fusion automatique est « merging »
    When Karim annule l'acceptation fusionnée de « Order created »
    And la forge dira la PR déjà fusionnée dans « 9f8e7d6 », de tête « a1b2c3d »
    And Foundry relance les fusions en attente
    Then la fusion automatique est « merged »
    And le journal de fusion de « payments-team » garde « Order created » « automatically_merged » par « team rule » à 11:02 pour « https://github.com/payments/order-api/pull/42 · 9f8e7d6 »

  @AC-02 @edge-case
  Scenario: S20_Une API affectée depuis à une autre équipe n'est plus fusionnée automatiquement
    Given « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoMerge: true
      repositories:
        github:
          - payments/order-api
      """
    And « payments-team » génère « Order created » avec 4 valeurs « contract »
    And la forge dira la PR en attente : « required checks are running »
    When Karim ouvre la PR sur « payments/order-api »
    And l'administrateur affecte l'API de la proposition à l'équipe « orders-team »
    And Foundry relance les fusions en attente
    Then la forge a été interrogée 1 fois
    And la fusion automatique est « stopped »
    And le journal de fusion de « payments-team » garde « Order created » « automatic_merge_stopped » par « team rule » à 11:02 pour « not-team-api »

  @AC-03 @edge-case
  Scenario: S21_Une API affectée à une autre équipe pendant que la forge achève la fusion l'arrête aussitôt
    Given « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoMerge: true
      repositories:
        github:
          - payments/order-api
      """
    And « payments-team » génère « Order created » avec 4 valeurs « contract »
    And la forge dira la PR prête, de tête « a1b2c3d »
    And la forge dira que l'achèvement de la fusion est en cours
    When Karim ouvre la PR sur « payments/order-api »
    Then la fusion automatique est « merging »
    When l'administrateur affecte l'API de la proposition à l'équipe « orders-team »
    And Foundry relance les fusions en attente
    Then la fusion automatique est « stopped »

  @AC-02 @edge-case
  Scenario: S22_Une API qui n'a plus de propriétaire n'est plus fusionnée automatiquement
    Given « payments-team » écrit dans son config.yaml :
      """
      confidenceThreshold: 0.90
      autoAccept: true
      autoMerge: true
      repositories:
        github:
          - payments/order-api
      """
    And « payments-team » génère « Order created » avec 4 valeurs « contract »
    And la forge dira la PR en attente : « required checks are running »
    When Karim ouvre la PR sur « payments/order-api »
    And l'API de la proposition n'a plus de propriétaire
    And Foundry relance les fusions en attente
    Then la forge a été interrogée 1 fois
    And la fusion automatique est « stopped »
    And le journal de fusion de « payments-team » garde « Order created » « automatic_merge_stopped » par « team rule » à 11:02 pour « not-team-api »
