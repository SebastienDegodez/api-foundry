# language: fr
@agent-administration
Fonctionnalité: Un agent administre une API ou les rôles d'un espace, quand sa personne le lui donne exprès
  Administrer ne vient jamais avec un autre droit : la personne le donne à part, sur une seule API ou sur les rôles de l'espace de l'agent,
  pour 30 jours au plus, et le reprend quand elle veut.
  Inès administre payments-team et checkout. Karim est contributeur de payments-team, où on lui a confié la gestion de refunds-api.
  Payments-team possède cart-api et refunds-api. Checkout possède orders-api. Nadia administre l'instance, et contribue à payments-team.
  On est le 2027-01-12.

  Contexte:
    Étant donné l'agent « claude-code » d'Inès, connecté pour lire payments-team

  # AC-01
  Scénario: Rien n'est donné sans le dire
    Alors l'agent n'administre rien

  Scénario: Proposer ne donne rien à administrer
    Quand Inès donne à l'agent le droit de proposer
    Alors l'agent n'administre rien

  # AC-02
  Scénario: Gérer une seule API
    Quand Inès lui donne à gérer « cart-api » pour 7 jours
    Alors l'agent gère « cart-api » pour payments-team
    Et l'agent ne gère pas « refunds-api »
    Et l'agent n'administre ni les rôles de l'espace, ni l'instance
    Et l'agent ne propose toujours pas

  Scénario: Gérer les rôles de l'espace
    Quand Inès lui donne à gérer les rôles pour 7 jours
    Alors l'agent administre les rôles de payments-team seul
    Et l'agent ne gère pas « cart-api »
    Et l'agent n'administre pas l'instance
    Et Inès lit que l'agent gère les rôles jusqu'au « 2027-01-19 »

  Plan du scénario: Lire une administration demande de l'avoir reçue
    Quand Inès lui donne à gérer <quoi> pour 7 jours
    Alors l'agent <API> l'administration de « cart-api »
    Et l'agent ne lit pas l'administration de « refunds-api »
    Et l'agent <rôles> l'administration des rôles
    Et une personne lit toute administration

    Exemples:
      | quoi         | API       | rôles     |
      | « cart-api » | lit       | ne lit pas |
      | les rôles    | ne lit pas | lit       |

  Scénario: Sans rien à administrer, il ne lit aucune administration
    Alors l'agent ne lit pas l'administration des rôles
    Et l'agent ne lit pas l'administration de « cart-api »

  Plan du scénario: Ce qu'il n'a pas reçu, il ne le change pas, et sait que sa personne peut le donner
    Quand Inès lui donne à gérer <reçu> pour 7 jours
    Et l'agent veut <changement>
    Alors c'est refusé avec « AgentMayNotAdminister »

    Exemples:
      | reçu         | changement                               |
      | les rôles    | rendre privée « cart-api »               |
      | les rôles    | annoncer la fin d'une version de « cart-api » |
      | « cart-api » | rendre privée « refunds-api »            |
      | « cart-api » | annoncer la fin d'une version de « refunds-api » |
      | « cart-api » | donner un rôle dans payments-team        |

  Scénario: Reconnecté, il n'administre plus rien
    Étant donné Inès lui donne à gérer les rôles pour 7 jours
    Et Inès déconnecte l'agent
    Quand l'agent attend de nouveau, et Inès le connecte pour lire payments-team
    Alors l'agent n'administre rien

  Scénario: Donner deux fois le même droit le même jour ne garde rien de plus
    Étant donné Inès lui donne à gérer « cart-api » pour 7 jours
    Et le journal est relu
    Quand Inès lui donne à gérer « cart-api » pour 7 jours
    Alors le journal ne garde rien de plus

  Scénario: Un droit remplace l'autre
    Étant donné Inès lui donne à gérer les rôles pour 7 jours
    Quand Inès lui donne à gérer « cart-api » pour 7 jours
    Alors l'agent gère « cart-api » pour payments-team
    Et l'agent n'administre ni les rôles de l'espace, ni l'instance

  Scénario: Donné dès la connexion
    Étant donné l'agent « assistant » d'Inès, qui attend
    Quand Inès le connecte pour lire payments-team et gérer « cart-api » 7 jours
    Alors l'agent gère « cart-api » pour payments-team

  Scénario: Une API d'un autre espace de la personne
    Quand Inès lui donne à gérer « orders-api » pour 7 jours
    Alors c'est refusé avec « ApiNotOwnedBySpace »
    Et l'agent n'administre rien

  # AC-03
  Scénario: Jusqu'à la fin du dernier jour, en UTC
    Étant donné Inès lui donne à gérer « cart-api » pour 7 jours
    Quand on est le « 2027-01-19 23:59:59 »
    Alors l'agent gère « cart-api » pour payments-team
    Et Inès lit que l'agent gère « cart-api » jusqu'au « 2027-01-19 »
    Quand on est le « 2027-01-20 00:00:00 »
    Alors l'agent n'administre rien
    Et l'agent lit toujours payments-team
    Et Inès lit que l'agent n'administre rien

  Plan du scénario: Entre un jour et 30
    Quand Inès lui donne à gérer les rôles pour <jours> jours
    Alors <résultat>

    Exemples:
      | jours | résultat                                          |
      | 1     | l'agent administre les rôles de payments-team seul |
      | 30    | l'agent administre les rôles de payments-team seul |
      | 0     | c'est refusé avec « AgentAdministrationTooLong »  |
      | -1    | c'est refusé avec « AgentAdministrationTooLong »  |
      | 31    | c'est refusé avec « AgentAdministrationTooLong »  |

  Scénario: Donner de nouveau repart d'aujourd'hui
    Étant donné Inès lui donne à gérer « cart-api » pour 7 jours
    Quand on est le « 2027-01-15 10:00:00 »
    Et Inès lui donne à gérer « cart-api » pour 7 jours
    Alors Inès lit que l'agent gère « cart-api » jusqu'au « 2027-01-22 »

  # AC-04
  Plan du scénario: Jamais plus que la personne
    Étant donné l'agent « claude-code » de <personne>, connecté pour lire payments-team
    Quand <personne> lui donne à gérer <quoi> pour 7 jours
    Alors c'est refusé avec « <refus> »
    Et l'agent n'administre rien

    Exemples:
      | personne | quoi         | refus                    |
      | Karim    | « cart-api » | ApiManagementMissing     |
      | Karim    | les rôles    | MembersManagementMissing |
      | Nadia    | « cart-api » | ApiManagementMissing     |
      | Nadia    | les rôles    | MembersManagementMissing |

  Scénario: Karim donne la seule API qu'il gère
    Étant donné l'agent « claude-code » de Karim, connecté pour lire payments-team
    Quand Karim lui donne à gérer « refunds-api » pour 7 jours
    Alors l'agent gère « refunds-api » pour payments-team
    Et l'agent ne gère pas « cart-api »

  Scénario: Ni plus que la personne à la connexion
    Étant donné l'agent « assistant » de Karim, qui attend
    Quand Karim le connecte pour lire payments-team et gérer « cart-api » 7 jours
    Alors c'est refusé avec « ApiManagementMissing »

  Plan du scénario: La personne perd son droit, l'agent aussi
    Étant donné Inès lui donne à gérer <quoi> pour 7 jours
    Quand Inès n'administre plus payments-team
    Alors l'agent n'administre rien, même si la page l'écrit encore

    Exemples:
      | quoi         |
      | « cart-api » |
      | les rôles    |

  Scénario: Partie de l'espace, la personne ne donne plus rien, et reprend encore
    Étant donné Inès lui donne à gérer « cart-api » pour 7 jours
    Et Inès quitte payments-team
    Quand Inès lui donne à gérer les rôles pour 7 jours
    Alors c'est refusé avec « NotATeamSpaceMember »
    Quand Inès lui retire l'administration
    Alors Inès lit que l'agent n'administre rien

  # Retirer
  Scénario: Retirer compte dès l'appel suivant
    Étant donné Inès lui donne à gérer « cart-api » pour 7 jours
    Quand Inès lui retire l'administration
    Alors l'agent n'administre rien
    Et l'agent lit toujours payments-team

  Scénario: Retirer deux fois ne garde rien de plus
    Étant donné Inès lui donne à gérer « cart-api » pour 7 jours
    Et Inès lui retire l'administration
    Quand Inès lui retire l'administration
    Alors le journal ne garde rien de plus

  Scénario: Changer le droit de proposer ne touche pas l'administration
    Étant donné Inès lui donne à gérer « cart-api » pour 7 jours
    Quand Inès donne à l'agent le droit de proposer
    Et Inès retire à l'agent le droit de proposer
    Alors l'agent gère « cart-api » pour payments-team

  Plan du scénario: Seule sa personne, depuis la page web
    Étant donné Inès lui donne à gérer « cart-api » pour 7 jours
    Quand <geste>
    Alors c'est refusé avec « <refus> »
    Et l'agent gère « cart-api » pour payments-team

    Exemples:
      | geste                                        | refus             |
      | l'agent se donne à gérer les rôles           | WebSignInRequired |
      | l'agent se retire l'administration           | WebSignInRequired |
      | Karim change l'administration de cet agent   | AgentNotFound     |
      | Karim retire l'administration de cet agent   | AgentNotFound     |

  Scénario: Un agent déconnecté ne reçoit rien et ne perd rien
    Étant donné Inès déconnecte l'agent
    Quand Inès lui donne à gérer « cart-api » pour 7 jours
    Alors c'est refusé avec « AgentNotFound »
    Quand Inès lui retire l'administration
    Alors c'est refusé avec « AgentNotFound »

  # Ce que la page propose
  Plan du scénario: La page ne propose que ce que la personne gère
    Alors la page propose à <personne> pour payments-team les API « <API> » et <rôles>

    Exemples:
      | personne | API                   | rôles          |
      | Inès     | cart-api, refunds-api | les rôles      |
      | Karim    | refunds-api           | pas les rôles  |
      | Nadia    |                       | pas les rôles  |

  # AC-05
  Scénario: Un agent qui administre ne touche à aucun jeton et ne valide rien
    Quand Inès lui donne à gérer les rôles pour 7 jours
    Alors l'agent ne crée, ne liste et ne révoque aucun jeton
    Et l'agent ne valide rien

  Scénario: Ce que le jeton de la personne prétend ne donne rien
    Étant donné le jeton d'Inès prétend « Foundry_Agent_Administers » à « roles »
    Alors l'agent n'administre rien

  Scénario: Ce qu'un agent a fait garde le droit qu'il a utilisé
    Quand Inès lui donne à gérer « cart-api » pour 7 jours
    Alors un appel qui administre est gardé avec le droit « administration »
    Et un appel qui propose est gardé sans droit
