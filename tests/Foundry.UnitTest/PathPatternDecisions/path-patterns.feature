@path-patterns
Feature: Confirmer les paramètres de chemin nommés

  Karim, développeur de l'Order API, ouvre les motifs de chemin que Foundry reconnaît dans le trafic de son équipe. La
  partie variable d'un chemin porte un nom repris du contrat, sinon du dictionnaire de l'équipe, sinon du segment qui la
  précède, jamais un nom générique (E2.8, path.naming v2). Karim confirme un motif, ou le corrige une seule fois : la
  correction est tracée au journal et s'applique aux appels suivants, dans les motifs comme dans les exemples candidats
  du trafic (E2.12).

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Deux identifiants de commande donnent le motif /orders/{orderId} nommé d'après le contrat Order API 1.3
    Given Order API 1.3, avec « GET /orders/{orderId} », importée dans Microcks
    And payments-team a reçu les appels « GET /orders/C-1042 » et « GET /orders/C-1099 »
    When Karim ouvre les motifs proposés
    Then le motif « /orders/{orderId} » est proposé à confirmer, pour 2 appels
    And le paramètre orderId de « /orders/{orderId} » vient du contrat « Order API 1.3 »
    And les motifs citent l'algorithme « path.naming v2 »

  @AC-02 @happy-path
  Scenario: S2_Corrigé en chemin fixe, /orders/history n'est plus regroupé sous /orders/{orderId}, ni candidat de son opération
    Given Order API 1.3, avec « GET /orders/{orderId} », importée dans Microcks
    And payments-team a reçu les appels « GET /orders/C-1042 » et « GET /orders/history »
    And le motif « /orders/{orderId} » est proposé à confirmer, pour 2 appels
    When Karim corrige le motif « /orders/{orderId} » en « /orders/history »
    And payments-team reçoit ensuite 8 appels « GET /orders/history »
    Then le motif « /orders/{orderId} » est proposé à confirmer, pour 1 appel
    And le motif « /orders/history » est corrigé, pour 9 appels
    And le journal des motifs trace la correction de « /orders/{orderId} » en « /orders/history » par Karim
    And les candidats d'Order API 1.3 ne viennent que de « /orders/C-1042 »

  @AC-03 @edge-case
  Scenario: S3_Sans contrat ni dictionnaire, /carts/7f3a donne /carts/{cartId} d'après le segment précédent, jamais un nom générique
    Given payments-team a reçu les appels « GET /carts/7f3a » et « GET /carts/7f3a/order-lines/12 »
    When Karim ouvre les motifs proposés
    Then le motif « /carts/{cartId} » est proposé à confirmer, pour 1 appel
    And le paramètre cartId de « /carts/{cartId} » vient du segment précédent « carts »
    And le motif « /carts/{cartId}/order-lines/{orderLineId} » est proposé à confirmer, pour 1 appel
    And aucun motif ne porte de nom générique

  @AC-01 @edge-case
  Scenario: S4_Sans contrat, la place dont un identifiant figure dans un dictionnaire de l'équipe prend le nom de son champ
    Given le dictionnaire « customers.csv » de payments-team, pour le champ customerId, avec « C-1042 »
    And payments-team a reçu les appels « GET /clients/C-2077 » et « GET /clients/C-1042 »
    When Karim ouvre les motifs proposés
    Then le motif « /clients/{customerId} » est proposé à confirmer, pour 2 appels
    And le paramètre customerId de « /clients/{customerId} » vient du dictionnaire « customers.csv »

  @happy-path
  Scenario: S5_Karim confirme /carts/{cartId}, puis le renomme : les appels suivants prennent le nouveau nom
    Given payments-team a reçu les appels « GET /carts/7f3a » et « GET /carts/9b2c »
    When Karim confirme le motif « /carts/{cartId} »
    Then le motif « /carts/{cartId} » est confirmé, pour 2 appels
    When Karim corrige le motif « /carts/{cartId} » en « /carts/{basketId} »
    And payments-team reçoit ensuite 3 appels « GET /carts/5d1e »
    Then le motif « /carts/{basketId} » est corrigé, pour 5 appels
    And le journal des motifs trace la confirmation de « /carts/{cartId} » puis sa correction, la plus récente en premier

  @error-case
  Scenario Outline: S6_Une correction qui <change> est refusée et rien n'est tracé
    Given Order API 1.3, avec « GET /orders/{orderId} », importée dans Microcks
    And payments-team a reçu les appels « GET /orders/C-1042 » et « GET /orders/C-1099 »
    When Karim tente de corriger le motif « <motif> » en « <correction> »
    Then la décision est refusée : <refus>
    And le journal des motifs est vide

    Examples:
      | change                         | motif             | correction            | refus                 |
      | donne un nom générique         | /orders/{orderId} | /orders/{param1}      | PathCorrectionInvalid |
      | change un segment fixe         | /orders/{orderId} | /commandes/{orderId}  | PathCorrectionInvalid |
      | ajoute un segment              | /orders/{orderId} | /orders/{orderId}/x   | PathCorrectionInvalid |
      | n'est pas un motif             | /orders/{orderId} | orders/{orderId       | PathPatternInvalid    |
      | vise un motif absent du trafic | /payments/{id}    | /payments/{paymentId} | PathPatternNotFound   |

  @AC-02 @edge-case
  Scenario: S7_Un renommage annulé reste annulé, quelles que soient les décisions qui suivent
    Given payments-team a reçu les appels « GET /carts/7f3a » et « GET /orders/C-1042 »
    When Karim corrige le motif « /carts/{cartId} » en « /carts/{basketId} »
    And Karim corrige le motif « /carts/{basketId} » en « /carts/{cartId} »
    And Karim confirme le motif « /orders/{orderId} »
    Then le motif « /carts/{cartId} » est corrigé, pour 1 appel
    And le motif « /orders/{orderId} » est confirmé, pour 1 appel
    And le journal des motifs compte 3 décisions

  @edge-case
  Scenario: S8_Confirmer à nouveau un motif, ou le corriger en lui-même, ne trace rien
    Given payments-team a reçu les appels « GET /carts/7f3a » et « GET /carts/9b2c »
    When Karim confirme le motif « /carts/{cartId} »
    And Karim confirme le motif « /carts/{cartId} »
    And Karim corrige le motif « /carts/{cartId} » en « /carts/{cartId} »
    Then le motif « /carts/{cartId} » est confirmé, pour 2 appels
    And le journal des motifs compte 1 décision

  @error-case
  Scenario: S9_Un espace qui garde déjà 10000 décisions de chemin refuse la suivante
    Given payments-team a reçu les appels « GET /carts/7f3a » et « GET /carts/9b2c »
    And le journal des motifs de payments-team garde déjà 10000 décisions
    When Karim tente de confirmer le motif « /carts/{cartId} »
    Then la décision est refusée : PathDecisionsFull
    And le journal des motifs compte 10000 décisions

  @edge-case
  Scenario: S10_Au-delà de 500 motifs, les suivants sont comptés sans être listés
    Given payments-team a reçu des appels sur 502 chemins de forme différente
    When Karim ouvre les motifs proposés
    Then 500 motifs sont listés et 2 autres sont comptés

  @error-case
  Scenario Outline: S11_Une correction en <nom>, un mot générique suivi ou non de chiffres, est refusée et rien n'est tracé
    Given Order API 1.3, avec « GET /orders/{orderId} », importée dans Microcks
    And payments-team a reçu les appels « GET /orders/C-1042 » et « GET /orders/C-1099 »
    When Karim tente de corriger le motif « /orders/{orderId} » en « /orders/{<nom>} »
    Then la décision est refusée : PathCorrectionInvalid
    And le journal des motifs est vide

    Examples:
      | nom        |
      | parameter2 |
      | arg        |
      | argument3  |
      | var1       |
      | variable   |
      | p3         |

  @A2.2 @error-case
  Scenario Outline: Un Lecteur voit les motifs mais n'en décide pas
    Given payments-team a reçu les appels « GET /carts/7f3a » et « GET /carts/9b2c »
    When Noé, Lecteur de payments-team, <décide> le motif « /carts/{cartId} »
    Then il est refusé car il lui manque « Trafic : Modifier » dans payments-team
    And le journal des motifs est vide

    Examples:
      | décide   |
      | confirme |
      | corrige  |

  @A2.2 @error-case
  Scenario: Les motifs d'une équipe ne se lisent que par ses membres
    Given payments-team a reçu les appels « GET /carts/7f3a » et « GET /carts/9b2c »
    When Léa, Contributrice de checkout-team, ouvre les motifs de payments-team
    Then il est refusé car il n'est pas membre de payments-team
