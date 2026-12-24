# language: fr
@api-rights
Fonctionnalité: Un administrateur d'espace gère lui-même les droits de son espace
  L'administrateur de l'instance n'est plus sur le chemin de chaque droit. Le droit « Membres : Gérer » vient du rôle
  Administrateur d'espace, pour cet espace seulement ; les autres membres voient qui a quel droit.

  Contexte:
    Étant donné acme-payments et acme-refunds, API de payments-team, et acme-orders, API de checkout-team
    Et que ines@acme.example est Administrateur d'espace de payments-team

  Scénario: AC-01 L'administrateur d'espace gère les droits de son espace
    Quand ines@acme.example nomme karim@acme.example Contributeur de payments-team
    Et ines@acme.example donne « API : Gérer » sur acme-payments à karim@acme.example
    Et ines@acme.example ouvre les droits de payments-team
    Alors l'écran affiche karim@acme.example Contributeur, avec « Gérer » sur acme-payments, par ines@acme.example
    Et les droits de payments-team se changent

  Scénario: Il retire aussi un rôle et une exception
    Étant donné que karim@acme.example est Lecteur de payments-team
    Et que Thomas a donné « API : Gérer » sur acme-payments à karim@acme.example le 2026-12-23
    Quand ines@acme.example retire à karim@acme.example son rôle dans payments-team
    Et ines@acme.example retire à karim@acme.example son exception sur acme-payments
    Et ines@acme.example ouvre les droits de payments-team
    Alors karim@acme.example n'a plus aucun droit affiché

  Plan du Scénario: AC-02 Il ne touche à aucun autre espace, et n'apprend pas lesquels existent
    Quand ines@acme.example ouvre les droits de <espace>
    Alors rien ne s'affiche car ines@acme.example n'est pas membre de <espace>
    Quand ines@acme.example nomme karim@acme.example Contributeur de <espace>
    Alors la demande est refusée car ines@acme.example n'est pas membre de <espace>

    Exemples:
      | espace        |
      | checkout-team |
      | inconnue-team |

  Plan du Scénario: Administrer un espace ne donne rien dans celui où on n'a qu'un rôle plus faible
    Étant donné que ines@acme.example est <rôle> de checkout-team
    Quand ines@acme.example nomme karim@acme.example Contributeur de checkout-team
    Alors la demande est refusée car « Membres : Gérer » lui manque dans checkout-team

    Exemples:
      | rôle         |
      | Lecteur      |
      | Contributeur |

  Plan du Scénario: AC-03 Les autres membres voient sans changer
    Étant donné que lucas@acme.example est <rôle> de payments-team
    Quand lucas@acme.example ouvre les droits de payments-team
    Alors l'écran affiche les membres et les droits sur acme-payments
    Et les droits de payments-team ne se changent pas
    Quand lucas@acme.example nomme lucas@acme.example Administrateur d'espace de payments-team
    Alors la demande est refusée car « Membres : Gérer » lui manque dans payments-team
    Quand lucas@acme.example donne « API : Gérer » sur acme-payments à lucas@acme.example
    Alors la demande est refusée car « Membres : Gérer » lui manque dans payments-team

    Exemples:
      | rôle         |
      | Lecteur      |
      | Contributeur |

  Scénario: « API : Gérer » sur une API ne permet pas de la confier à d'autres
    Étant donné que karim@acme.example est Lecteur de payments-team
    Et que Thomas a donné « API : Gérer » sur acme-payments à karim@acme.example le 2026-12-23
    Quand karim@acme.example donne « API : Gérer » sur acme-payments à lucas@acme.example
    Alors la demande est refusée car « Membres : Gérer » lui manque dans payments-team

  Scénario: Un espace sans administrateur n'est jamais bloqué
    Quand ines@acme.example retire à ines@acme.example son rôle dans payments-team
    Et ines@acme.example nomme ines@acme.example Administrateur d'espace de payments-team
    Alors la demande est refusée car ines@acme.example n'est pas membre de payments-team
    Étant donné que lucas@acme.example est Administrateur d'espace de payments-team
    Quand lucas@acme.example nomme karim@acme.example Contributeur de payments-team
    Et lucas@acme.example ouvre les droits de payments-team
    Alors les droits de payments-team se changent
