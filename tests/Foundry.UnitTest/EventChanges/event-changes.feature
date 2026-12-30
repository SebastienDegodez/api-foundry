@event-changes
Feature: Karim voit, avant sa fusion, ce qu'une nouvelle version d'une API d'événements change et ce qui casse pour son service

  Karim, développeur du service checkout, voit ce qu'une version proposée d'orders-events change, canal par canal, comme
  pour une API REST (FR-301, FR-303, FR-304, NFR-03) : même algorithme, diff.classifier v1, même page « Changements »,
  mêmes guides de migration et mêmes avis aux équipes consommatrices. Le sens du message décide de ce qui casse : retirer
  un champ d'un message que l'API envoie casse ceux qui l'écoutent ; exiger un champ de plus dans un message que l'API
  reçoit casse ceux qui l'envoient. Un contrat réécrit d'AsyncAPI 2 en AsyncAPI 3 sans autre changement ne change rien. Ce
  que Foundry ne compare pas, un contenu écrit en Avro par exemple, est nommé sur la page, jamais tu.

  Background:
    Given orders-events v1.4.0, API d'événements d'orders-team, importée dans Microcks

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim voit qu'un champ retiré d'un message que l'API envoie est cassant
    Given une PR qui propose orders-events v2.0.0, où amount est retiré d'OrderCreated
    When Karim ouvre la page « Changements » d'orders-events
    Then la page montre ces changements :
      | canal          | sens                 | message      | changement          | classement |
      | orders/created | envoyé par l'API     | OrderCreated | champ amount retiré | cassant    |

  @AC-01 @happy-path
  Scenario: S2_Karim voit qu'un champ facultatif ajouté à ce même message ne casse rien
    Given une PR qui propose orders-events v1.5.0, où currency, facultatif, est ajouté à OrderCreated
    When Karim ouvre la page « Changements » d'orders-events
    Then la page montre ces changements :
      | canal          | sens             | message      | changement            | classement |
      | orders/created | envoyé par l'API | OrderCreated | champ currency ajouté | compatible |

  @AC-01 @happy-path
  Scenario Outline: S3_Karim voit qu'un champ rendu obligatoire casse ou non selon le sens du message
    Given une PR qui propose orders-events v<version>, où reason devient obligatoire dans <message>
    When Karim ouvre la page « Changements » d'orders-events
    Then la page montre ces changements :
      | canal   | sens   | message   | changement                      | classement   |
      | <canal> | <sens> | <message> | champ reason devenu obligatoire | <classement> |

    Examples:
      | version | message        | canal            | sens             | classement |
      | 2.0.0   | CancelOrder    | orders/cancel    | reçu par l'API   | cassant    |
      | 1.5.0   | OrderCancelled | orders/cancelled | envoyé par l'API | compatible |

  @AC-01 @AC-02 @happy-path
  Scenario: S4_Karim voit qu'un canal retiré est cassant, sur la page et sur la carte du catalogue
    Given une PR qui propose orders-events v2.0.0, où le canal orders/legacy est retiré
    When Karim ouvre la page « Changements » d'orders-events
    Then la page montre ces changements :
      | canal         | sens             | message | changement   | classement |
      | orders/legacy | envoyé par l'API |         | canal retiré | cassant    |
    And au catalogue, la carte d'orders-events porte « changement cassant »

  @AC-02 @edge-case
  Scenario: S5_La carte du catalogue ne porte pas « changement cassant » quand rien ne casse
    Given une PR qui propose orders-events v1.5.0, où currency, facultatif, est ajouté à OrderCreated
    When Karim ouvre la page « Changements » d'orders-events
    Then au catalogue, la carte d'orders-events ne porte pas « changement cassant »

  @AC-03 @happy-path
  Scenario: S6_L'équipe propriétaire écrit un guide de migration, que Karim lit sous le changement cassant
    Given une PR qui propose orders-events v2.0.0, où amount est retiré d'OrderCreated
    When orders-team publie le guide « Lisez amount dans l'API orders. » pour amount retiré d'OrderCreated
    And Karim ouvre la page « Changements » d'orders-events
    Then sous « champ amount retiré », la page montre le guide « Lisez amount dans l'API orders. », relu par orders-team

  @AC-03 @happy-path
  Scenario Outline: S7_Les équipes abonnées sont prévenues, comme pour une API REST
    Given checkout-team abonnée à <abonnement>
    And stock-team abonnée à SUBSCRIBE orders/cancelled d'orders-events
    When une PR propose orders-events v2.0.0, où amount est retiré d'OrderCreated
    Then l'espace de checkout-team montre l'avis d'orders-events v1.4.0 → v2.0.0 sur SUBSCRIBE orders/created
    And stock-team ne reçoit aucun avis

    Examples:
      | abonnement                               |
      | toute l'API orders-events                |
      | SUBSCRIBE orders/created d'orders-events |

  @AC-04 @edge-case
  Scenario Outline: S8_Karim ne voit aucun changement quand le contrat passe d'AsyncAPI 2 à AsyncAPI 3 sans autre changement
    Given une PR qui propose orders-events v<version>, où le contrat est réécrit en AsyncAPI 3
    When Karim ouvre la page « Changements » d'orders-events
    Then la page n'annonce aucun changement

    Examples:
      | version |
      | 1.4.0   |
      | 2.0.0   |

  @AC-01 @edge-case
  Scenario: S9_Karim lit ce que Foundry n'a pas comparé plutôt que « rien ne casse »
    Given orders-events v1.4.0 dont le contenu d'OrderCreated est écrit en Avro
    And une PR qui propose orders-events v2.0.0, où le contenu Avro d'OrderCreated change
    When Karim ouvre la page « Changements » d'orders-events
    Then la page n'annonce aucun changement
    And la page dit que Foundry n'a pas comparé le contenu Avro d'OrderCreated sur orders/created

  @AC-01 @error-case
  Scenario: S10_Karim lit qu'un contrat sans fin n'a pas pu être comparé
    Given une PR qui propose orders-events v2.0.0, où le contenu d'OrderCreated se déplie sans fin
    When Karim ouvre la page « Changements » d'orders-events
    Then la page dit que Foundry n'a pas pu classer les changements

  @AC-01 @AC-04 @edge-case
  Scenario: S11_Karim voit qu'un message renommé est cassant : son service le reconnaît à ce nom
    Given une PR qui propose orders-events v2.0.0, où OrderCreated devient order.created
    When Karim ouvre la page « Changements » d'orders-events
    Then la page montre ces changements :
      | canal          | sens             | message       | changement     | classement |
      | orders/created | envoyé par l'API | OrderCreated  | message retiré | cassant    |
      | orders/created | envoyé par l'API | order.created | message ajouté | risqué     |

  @AC-01 @edge-case
  Scenario: S12_Karim voit que retirer un canal qu'aucune opération n'utilise est cassant
    Given orders-events v1.4.0 dont aucune opération n'utilise le canal orders/legacy
    And une PR qui propose orders-events v2.0.0, où ce canal sans opération est retiré
    When Karim ouvre la page « Changements » d'orders-events
    Then la page montre ces changements :
      | canal         | sens    | message | changement   | classement |
      | orders/legacy | non dit |         | canal retiré | cassant    |

  @AC-01 @edge-case
  Scenario: S13_Karim lit qu'un contenu Avro partagé, changé là où il est écrit, n'a pas été comparé
    Given orders-events v1.4.0 dont le contenu Avro d'OrderCreated renvoie à un schéma partagé
    And une PR qui propose orders-events v2.0.0, où ce schéma Avro partagé change
    When Karim ouvre la page « Changements » d'orders-events
    Then la page n'annonce aucun changement
    And la page dit que Foundry n'a pas comparé le contenu Avro d'OrderCreated sur orders/created

  @AC-01 @edge-case
  Scenario: S14_Karim ne lit aucune réserve quand le contenu Avro partagé est resté le même
    Given orders-events v1.4.0 dont le contenu Avro d'OrderCreated renvoie à un schéma partagé
    And une PR qui propose orders-events v2.0.0, où ce schéma Avro partagé reste le même
    When Karim ouvre la page « Changements » d'orders-events
    Then la page n'annonce aucun changement
    And la page ne dit d'aucune partie qu'elle n'a pas été comparée
