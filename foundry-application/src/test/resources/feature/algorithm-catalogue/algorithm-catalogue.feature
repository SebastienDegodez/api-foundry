@algorithm-catalogue
Feature: Voir le catalogue d'algorithmes de son espace

  Karim ouvre Contexte pour savoir quels algorithmes Foundry utilise pour son équipe : chacun est listé avec sa version
  et son état, activé sauf si l'équipe l'a désactivé dans .foundry/config.yaml (E1.12, §19 Contexte, zone 2). Le
  catalogue est celui que Foundry a chargé au démarrage ; la liste ne change rien.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim voit chaque algorithme du catalogue avec sa version, tous activés
    Given le catalogue des algorithmes « boundary.values v1 » et « equivalence.partitions v1 »
    And l'espace « payments-team » sans algorithme désactivé
    When Karim ouvre Contexte dans « payments-team »
    Then la zone des algorithmes liste :
      | algorithme              | version | état     |
      | boundary.values         | 1       | activé   |
      | equivalence.partitions  | 1       | activé   |

  @AC-01 @happy-path
  Scenario: S2_Un algorithme que l'équipe a désactivé est listé comme désactivé
    Given le catalogue des algorithmes « boundary.values v1 » et « equivalence.partitions v1 »
    And l'espace « payments-team » dont .foundry/config.yaml désactive « boundary.values »
    When Karim ouvre Contexte dans « payments-team »
    Then la zone des algorithmes liste :
      | algorithme              | version | état       |
      | boundary.values         | 1       | désactivé  |
      | equivalence.partitions  | 1       | activé     |

  @isolation @edge-case
  Scenario: S3_La désactivation d'une équipe ne change pas l'état dans l'espace d'une autre
    Given le catalogue des algorithmes « boundary.values v1 » et « equivalence.partitions v1 »
    And l'espace « payments-team » dont .foundry/config.yaml désactive « boundary.values »
    And l'espace « claims-team » sans algorithme désactivé
    When Karim ouvre Contexte dans « claims-team »
    Then la zone des algorithmes liste :
      | algorithme              | version | état     |
      | boundary.values         | 1       | activé   |
      | equivalence.partitions  | 1       | activé   |

  @edge-case
  Scenario: S4_Un fichier de configuration illisible ne désactive rien
    Given le catalogue des algorithmes « boundary.values v1 » et « equivalence.partitions v1 »
    And l'espace « payments-team » dont .foundry/config.yaml n'est pas un texte UTF-8
    When Karim ouvre Contexte dans « payments-team »
    Then la zone des algorithmes liste :
      | algorithme              | version | état     |
      | boundary.values         | 1       | activé   |
      | equivalence.partitions  | 1       | activé   |
