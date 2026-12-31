@grpc-changes
Feature: Karim voit, avant la fusion, ce qu'un service gRPC change et ce qui casse pour son service

  Karim, développeur du service checkout, lit ce qu'une pull request change dans les fichiers .proto de RefundService, comme pour
  une API REST (FR-301, FR-303, FR-304, NFR-03) : même algorithme, diff.classifier v1, même page « Changements », mêmes guides et
  mêmes avis. Changer le numéro d'un champ casse les clients sans erreur : ils lisent une mauvaise valeur. La page répond donc à
  deux questions : les échanges continuent-ils avec le code déjà généré, et ce code doit-il changer. La version d'un service est
  dans son package : le service publié en v2 se compare à la v1. Ce que Foundry ne compare pas est nommé, jamais tu.

  Background:
    Given acme.payments.v1.RefundService, service gRPC de payments-team, importé dans Microcks

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim voit que le numéro d'un champ change, ce qui casse son client sans erreur
    Given une PR où le numéro de amount passe de 2 à 6
    When Karim ouvre la page « Changements » de RefundService
    Then la page compare la version v1 à la version v1
    And la page montre ces changements :
      | élément               | utilisé par  | changement                                | classement |
      | message RefundRequest | CreateRefund | champ amount : le numéro change (2 → 6)   | cassant    |
    And sous « champ amount : le numéro change (2 → 6) », la page dit « les échanges cassent · le code du client ne change pas »

  @AC-01 @happy-path
  Scenario Outline: S2_Karim lit les deux effets de chaque changement, sur ses échanges et sur son code
    Given une PR où <change>
    When Karim ouvre la page « Changements » de RefundService
    Then la page classe « <changement> » comme <classement>
    And sous « <changement> », la page dit « <effets> »

    Examples:
      | change                                      | changement                                                          | classement | effets                                                              |
      | reason est renommé cause                    | champ reason renommé cause, même numéro                             | risqué     | les échanges binaires continuent · le code du client doit changer   |
      | currency est ajouté                         | champ currency ajouté                                               | compatible | les échanges continuent · le code du client ne change pas           |
      | note est retiré, son numéro réservé         | champ note retiré                                                   | risqué     | les échanges binaires continuent · le code du client doit changer   |
      | CreateRefund envoie un flux                 | la réponse devient un flux                                          | cassant    | les échanges cassent · le code du client doit changer               |
      | size passe de int32 à int64                 | champ size : le type change (int32 → int64), compatible en binaire | risqué     | une valeur peut être mal lue · le code du client doit changer       |
      | size passe de int32 à string                | champ size : le type change (int32 → string)                        | cassant    | les échanges cassent · le code du client doit changer               |
      | PENDING est renommé WAITING                 | valeur PENDING renommée WAITING, même numéro                        | risqué     | les échanges binaires continuent · le code du client doit changer   |
      | LOST est ajouté à Status                    | valeur LOST ajoutée                                                 | risqué     | une valeur peut être mal lue · le code du client ne change pas      |
      | note entre dans destination                 | champ note entre dans le choix destination, avec d'autres champs    | cassant    | les échanges cassent · le code du client doit changer               |

  @AC-01 @edge-case
  Scenario: S3_Karim voit qu'un champ retiré sans réserver son numéro est risqué, car le numéro peut resservir
    Given une PR où note est retiré sans réserver son numéro
    When Karim ouvre la page « Changements » de RefundService
    Then la page montre ces changements :
      | élément               | utilisé par  | changement                                | classement |
      | message RefundRequest | CreateRefund | champ note retiré                         | risqué     |
      | message RefundRequest | CreateRefund | numéro 5 retiré sans être réservé : il peut resservir avec un autre sens | risqué     |

  @AC-01 @edge-case
  Scenario: S4_Karim voit qu'une méthode renommée casse ses appels
    Given une PR où WatchRefunds devient FollowRefunds
    When Karim ouvre la page « Changements » de RefundService
    Then la page montre ces changements :
      | élément               | utilisé par | changement        | classement |
      | méthode WatchRefunds  |             | opération retirée | cassant    |
      | méthode FollowRefunds |             | opération ajoutée | compatible |

  @AC-01 @edge-case
  Scenario: S5_Karim voit que le service lui-même a disparu
    Given une PR où RefundService devient PaybackService
    When Karim ouvre la page « Changements » de RefundService
    Then la page montre ces changements :
      | élément              | utilisé par | changement        | classement |
      | méthode CreateRefund |             | opération retirée | cassant    |
      | méthode WatchRefunds |             | opération retirée | cassant    |

  @AC-01 @edge-case
  Scenario: S6_Karim voit ce que change un fichier que le service importe
    Given une PR qui ne change que money.proto, où units passe de int64 à string
    When Karim ouvre la page « Changements » de RefundService
    Then la page montre ces changements :
      | élément                      | utilisé par  | changement                                     | classement |
      | message acme.common.v1.Money | CreateRefund | champ units : le type change (int64 → string)  | cassant    |

  @AC-02 @happy-path
  Scenario: S7_La v2 publiée dans un autre package se compare à la v1, comme deux versions de la même API
    Given une PR qui ajoute acme.payments.v2.RefundService, où reason est retiré
    When Karim ouvre la page « Changements » de RefundService
    Then la page compare la version v1 à la version v2
    And la page dit que la version v2 s'appelle acme.payments.v2.RefundService
    And la page classe « champ reason retiré » comme risqué
    And aucun message n'est annoncé renommé

  @AC-02 @happy-path
  Scenario: S8_Une fois la v2 importée, sa page montre aussi ce qui la sépare de la v1
    Given une PR qui ajoute acme.payments.v2.RefundService, où reason est retiré
    When la PR est fusionnée et Microcks importe la v2 à côté de la v1
    Then le catalogue garde deux services, chacun avec son équipe
    And la page de la v2 compare la version v1 à la version v2
    And la page de la v1 compare la version v1 à la version v2, fusionnée

  @AC-02 @edge-case
  Scenario Outline: S9_Deux services qui ne sont pas le même ne sont jamais comparés
    Given une PR qui ajoute <service>, où reason est retiré
    When Karim ouvre la page « Changements » de RefundService
    Then la page n'annonce aucun changement

    Examples:
      | service                          |
      | acme.payments.v2.PayoutService   |
      | acme.billing.v2.RefundService    |
      | acme.payments.v0.RefundService   |

  @AC-02 @edge-case
  Scenario: S10_Une v2 privée d'une autre équipe ne se lit pas sur la page de la v1
    Given une PR qui ajoute acme.payments.v2.RefundService, où reason est retiré
    And la v2 est importée, privée à treasury-team
    When Karim ouvre la page « Changements » de RefundService
    Then la page n'annonce aucun changement

  @AC-03 @happy-path
  Scenario: S11_Le catalogue porte l'alerte, et l'équipe propriétaire publie un guide que Karim lit
    Given une PR où CreateRefund envoie un flux
    When payments-team publie le guide « Lisez chaque réponse du flux. » pour ce changement
    And Karim ouvre la page « Changements » de RefundService
    Then au catalogue, la carte de RefundService porte « changement cassant »
    And sous « la réponse devient un flux », la page montre le guide « Lisez chaque réponse du flux. », relu par payments-team

  @AC-03 @happy-path
  Scenario Outline: S12_Les équipes abonnées à une méthode qui atteint le message changé sont prévenues
    Given checkout-team abonnée à <abonnement>
    And stock-team abonnée à WatchRefunds
    When une PR change le numéro de amount
    Then l'espace de checkout-team montre l'avis de RefundService v1 → v1 sur RefundRequest
    And stock-team ne reçoit aucun avis

    Examples:
      | abonnement     |
      | toute l'API    |
      | CreateRefund   |

  @AC-01 @happy-path
  Scenario: S13_Karim ne voit aucun changement quand seuls l'ordre, les commentaires et la mise en forme changent
    Given une PR où refund.proto est réécrit sans rien changer
    When Karim ouvre la page « Changements » de RefundService
    Then la page n'annonce aucun changement

  @AC-01 @edge-case
  Scenario: S14_Karim lit ce que Foundry n'a pas comparé plutôt que « rien ne casse »
    Given une PR où card est d'un type que les fichiers ne déclarent pas
    When Karim ouvre la page « Changements » de RefundService
    Then la page dit que Foundry n'a pas comparé le message acme.vault.v1.Card

  @AC-01 @error-case
  Scenario Outline: S15_Karim lit que des fichiers illisibles n'ont pas pu être comparés
    Given une PR où <fichier>
    When Karim ouvre la page « Changements » de RefundService
    Then la page dit que Foundry n'a pas pu classer les changements

    Examples:
      | fichier                                 |
      | refund.proto est mal écrit              |
      | refund.proto est écrit en édition 2024  |
      | refund.proto est trop grand             |

  @AC-01 @edge-case
  Scenario Outline: S16_Un message que le client envoie et reçoit est jugé dans les deux sens, le pire l'emporte
    Given ConfirmRefund envoie et renvoie le même message RefundReply, en proto2
    And une PR où <change>
    When Karim ouvre la page « Changements » de RefundService
    Then la page classe « <changement> » comme cassant
    And sous « <changement> », la page dit « les échanges cassent · le code du client doit changer »

    Examples:
      | change                                               | changement                                          |
      | le champ obligatoire motive est ajouté à RefundReply | champ motive ajouté, obligatoire                    |
      | refund_id devient obligatoire                        | champ refund_id : il devient obligatoire (required) |

  @AC-02 @edge-case
  Scenario: S17_Une équipe qui ne voit pas la v2 privée ne reçoit pas d'avis qui en parle
    Given une PR qui ajoute acme.payments.v2.RefundService, où le numéro de amount change
    And la v2 est importée, privée à treasury-team
    When checkout-team et treasury-team s'abonnent à toute l'API et le catalogue est vérifié à nouveau
    Then checkout-team ne reçoit aucun avis
    And l'espace de treasury-team montre l'avis de RefundService v1 → v2 sur RefundRequest

  @AC-02 @edge-case
  Scenario: S18_L'agent de Karim, qui utilise la v1, demande à la v2 ce qui a changé depuis
    Given une PR qui ajoute acme.payments.v2.RefundService, où reason est retiré
    And la PR est fusionnée et Microcks importe la v2 à côté de la v1
    When l'agent demande les changements de la v2 depuis v1
    Then la page compare la version v1 à la version v2
    And la page classe « champ reason retiré » comme risqué

  @AC-02 @edge-case
  Scenario: S19_Karim lit qu'une pull request qui casse la v1 ajoute aussi une v2, que la page ne montre pas
    Given une PR où le numéro de amount passe de 2 à 6
    And la même PR ajoute acme.payments.v2.RefundService
    When Karim ouvre la page « Changements » de RefundService
    Then la page compare la version v1 à la version v1
    And la page dit que la même PR touche aussi acme.payments.v2.RefundService, sans montrer cette comparaison

  @AC-03 @edge-case
  Scenario: S20_Le guide publié pour la v1 se lit aussi sur la page de la v2
    Given une PR qui ajoute acme.payments.v2.RefundService, où CreateRefund envoie un flux
    When payments-team publie le guide « Lisez chaque réponse du flux. » pour ce changement
    And la PR est fusionnée et Microcks importe la v2 à côté de la v1
    Then la page de la v2 compare la version v1 à la version v2
    And sous « la réponse devient un flux », la page montre le guide « Lisez chaque réponse du flux. », relu par payments-team
