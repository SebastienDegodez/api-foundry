# language: fr
@space-roles
Fonctionnalité: Donner un rôle à un groupe dans un espace
  Un administrateur de l'instance dit ce que les membres d'un groupe peuvent faire dans un espace :
  Lecteur, Contributeur ou Administrateur d'espace. Chaque décision est tracée.

  Scénario: Une équipe dont rien n'est réglé est Contributeur de son espace
    Quand Thomas, administrateur, ouvre les rôles de payments-team
    Alors les rôles affichés sont « payments-team : Contributeur »
    Et le journal des rôles de payments-team est vide

  Scénario: Un administrateur donne un rôle à un groupe de l'entreprise
    Quand Thomas, administrateur, nomme le groupe GRP-SEC-AUDIT Lecteur de payments-team le 2026-12-23
    Alors les rôles affichés sont « payments-team : Contributeur, GRP-SEC-AUDIT : Lecteur »
    Et le journal des rôles de payments-team affiche « Thomas · 2026-12-23 · GRP-SEC-AUDIT : aucun → Lecteur »

  Scénario: L'équipe vient en premier, puis les autres groupes par nom
    Étant donné que Thomas, administrateur, a nommé le groupe GRP-SEC-LEADS Administrateur d'espace de payments-team le 2026-12-21
    Quand Thomas, administrateur, nomme le groupe GRP-SEC-AUDIT Lecteur de payments-team le 2026-12-22
    Alors les rôles affichés sont « payments-team : Contributeur, GRP-SEC-AUDIT : Lecteur, GRP-SEC-LEADS : Administrateur d'espace »

  Scénario: Un administrateur donne un rôle à une personne par son e-mail, puis le retire
    Étant donné que Thomas, administrateur, a nommé Karim@acme.example Lecteur de payments-team le 2026-12-21
    Quand Thomas, administrateur, nomme le groupe zz-audit Lecteur de payments-team le 2026-12-22
    Alors les rôles affichés sont « payments-team : Contributeur, zz-audit : Lecteur, karim@acme.example : Lecteur »
    Quand Thomas, administrateur, retire son rôle à karim@acme.example dans payments-team le 2026-12-23
    Alors les rôles affichés sont « payments-team : Contributeur, zz-audit : Lecteur »
    Et le journal des rôles de payments-team affiche « Thomas · 2026-12-23 · karim@acme.example : Lecteur → aucun »

  Scénario: Le rôle de l'équipe elle-même se change
    Quand Thomas, administrateur, nomme le groupe payments-team Lecteur de payments-team le 2026-12-23
    Alors les rôles affichés sont « payments-team : Lecteur »
    Et le journal des rôles de payments-team affiche « Thomas · 2026-12-23 · payments-team : Contributeur → Lecteur »

  Scénario: Un rôle retiré n'est plus affiché, et reste au journal
    Étant donné que Thomas, administrateur, a nommé le groupe GRP-SEC-AUDIT Lecteur de payments-team le 2026-12-22
    Quand Thomas, administrateur, retire son rôle au groupe GRP-SEC-AUDIT dans payments-team le 2026-12-23
    Alors les rôles affichés sont « payments-team : Contributeur »
    Et le journal des rôles de payments-team affiche « Thomas · 2026-12-23 · GRP-SEC-AUDIT : Lecteur → aucun »

  Scénario: Une équipe à qui on retire son rôle n'en a plus
    Quand Thomas, administrateur, retire son rôle au groupe payments-team dans payments-team le 2026-12-23
    Alors aucun rôle n'est affiché

  Scénario: Un rôle ne vaut que pour son espace
    Quand Thomas, administrateur, nomme le groupe GRP-SEC-AUDIT Lecteur de payments-team le 2026-12-23
    Et Thomas, administrateur, ouvre les rôles de checkout-team
    Alors les rôles affichés sont « checkout-team : Contributeur »

  Scénario: Donner le rôle déjà en vigueur n'ajoute rien au journal
    Quand Thomas, administrateur, nomme le groupe payments-team Contributeur de payments-team le 2026-12-23
    Alors le journal des rôles de payments-team est vide

  Plan du Scénario: Le rôle le plus fort gagne
    Étant donné que Thomas, administrateur, a nommé le groupe GRP-SEC-LEADS Administrateur d'espace de payments-team le 2026-12-21
    Et que Thomas, administrateur, a nommé le groupe payments-team Lecteur de payments-team le 2026-12-22
    Alors une personne des groupes « <groupes> » est <rôle> de payments-team

    Exemples:
      | groupes                      | rôle                    |
      | payments-team                | Lecteur                 |
      | payments-team, GRP-SEC-LEADS | Administrateur d'espace |
      | GRP-SEC-LEADS, payments-team | Administrateur d'espace |
      | checkout-team                | sans rôle               |

  Scénario: Un administrateur choisit parmi les espaces connus de Foundry
    Étant donné que l'instance lie des dépôts à payments-team et à checkout-team
    Et que Thomas, administrateur, a nommé le groupe GRP-SEC-AUDIT Lecteur de payments-team le 2026-12-22
    Et que Thomas, administrateur, a nommé le groupe GRP-SEC-AUDIT Lecteur de audit-team le 2026-12-22
    Et que Thomas est aussi membre de orders-team
    Quand Thomas, administrateur, ouvre la liste des espaces
    Alors les espaces proposés sont « audit-team, checkout-team, orders-team, payments-team »

  Scénario: Seul un administrateur de l'instance donne ou lit les rôles
    Quand Karim, membre de payments-team, tente de nommer le groupe payments-team Administrateur d'espace de payments-team
    Alors la demande est refusée car réservée à un administrateur
    Quand Karim, membre de payments-team, tente d'ouvrir les rôles de payments-team
    Alors la demande est refusée car réservée à un administrateur
    Quand Karim, membre de payments-team, tente d'ouvrir la liste des espaces
    Alors la demande est refusée car réservée à un administrateur
    Et le journal des rôles de payments-team est vide
