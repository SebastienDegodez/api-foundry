# language: fr
@personal-token-administration
Fonctionnalité: Administrer un espace avec un jeton personnel
  Un script doit parfois administrer. C'est possible, déconseillé, et absent par défaut : l'administratrice de l'instance l'autorise d'abord.
  Le jeton administre un seul espace, au plus 30 jours, tant que sa personne l'administre elle-même, et ne gère aucun jeton.
  Nadia administre l'instance ; Inès administre payments-team et checkout ; Karim est Contributeur de payments-team.

  Contexte:
    Étant donné qu'Inès administre payments-team et checkout
    Et que Karim est Contributeur de payments-team

  Scénario: AC-01 Personne ne choisit Administration tant que rien n'est décidé
    Quand Inès ouvre « Mes jetons »
    Alors les permissions proposées sont « Lecture, Génération, Proposition »
    Quand Inès demande un jeton Administration de 7 jours pour payments-team
    Alors c'est refusé : l'instance n'autorise pas cette permission

  Scénario: Une fois autorisée, Administration s'ajoute aux trois autres
    Étant donné que Nadia autorise Administration
    Quand Inès ouvre « Mes jetons »
    Alors les permissions proposées sont « Lecture, Génération, Proposition, Administration »

  Scénario: AC-03 Un jeton Administration donne un rôle dans son espace
    Étant donné que Nadia autorise Administration
    Et qu'Inès a créé un jeton Administration de 7 jours pour payments-team
    Quand son script donne à Karim le rôle Lecteur dans payments-team
    Alors Karim est Lecteur de payments-team

  Scénario: AC-03 Il n'administre ni un autre espace de sa personne, ni l'instance
    Étant donné que Nadia autorise Administration
    Et qu'Inès a créé un jeton Administration de 7 jours pour payments-team
    Quand son script donne à Karim le rôle Lecteur dans checkout
    Alors c'est refusé : cet espace n'est pas ouvert au jeton
    Quand son script crée un espace
    Alors c'est refusé : administrateur de l'instance requis

  Scénario: AC-03 Même le jeton d'une administratrice de l'instance n'administre pas l'instance
    Étant donné que Nadia autorise Administration
    Et que Nadia administre aussi payments-team
    Et que Nadia a créé un jeton Administration de 7 jours pour payments-team
    Quand son script crée un espace
    Alors c'est refusé : administrateur de l'instance requis

  Plan du scénario: AC-03 Il n'administre plus rien dès que sa personne perd ce rôle
    Étant donné que Nadia autorise Administration
    Et qu'Inès a créé un jeton Administration de 7 jours pour payments-team
    Quand Nadia fait d'Inès un membre <rôle> de payments-team
    Et que son script donne à Karim le rôle Lecteur dans payments-team
    Alors c'est refusé : Inès n'administre pas payments-team
    Et Karim est Contributeur de payments-team

    Exemples:
      | rôle         |
      | Contributeur |
      | Lecteur      |

  Scénario: Un jeton en Proposition n'administre pas, même celui d'une administratrice
    Étant donné qu'Inès a créé un jeton Proposition de 7 jours pour payments-team
    Quand son script donne à Karim le rôle Lecteur dans payments-team
    Alors c'est refusé : Inès n'administre pas payments-team

  Scénario: Retirer Administration compte dès l'appel suivant
    Étant donné que Nadia autorise Administration
    Et qu'Inès a créé un jeton Administration de 7 jours pour payments-team
    Quand Nadia limite les jetons à Proposition
    Et que son script donne à Karim le rôle Lecteur dans payments-team
    Alors c'est refusé : Inès n'administre pas payments-team

  Plan du scénario: AC-04 Un jeton ne gère aucun jeton
    Étant donné que Nadia autorise Administration
    Et qu'Inès a créé un jeton Administration de 7 jours pour payments-team
    Quand son script <geste>
    Alors c'est refusé : connexion à la page web requise

    Exemples:
      | geste                                     |
      | crée un jeton                             |
      | liste les jetons d'Inès                   |
      | liste les jetons de payments-team         |
      | révoque ce jeton                          |

  Plan du scénario: AC-05 Un jeton Administration dure 30 jours au plus
    Étant donné que Nadia autorise Administration
    Quand Inès demande un jeton Administration de <jours> jours pour payments-team
    Alors <issue>

    Exemples:
      | jours | issue                           |
      | 1     | le jeton est créé               |
      | 30    | le jeton est créé               |
      | 31    | c'est refusé : 30 jours au plus |
      | 0     | c'est refusé : 30 jours au plus |

  Scénario: AC-05 Les autres permissions gardent la durée de l'instance
    Étant donné que Nadia autorise Administration
    Quand Inès demande un jeton Proposition de 90 jours pour payments-team
    Alors le jeton est créé

  Scénario: AC-05 Une instance plus stricte que 30 jours l'est aussi pour Administration
    Étant donné que Nadia autorise Administration
    Et que Nadia fixe la durée maximale à 10 jours
    Quand Inès demande un jeton Administration de 11 jours pour payments-team
    Alors c'est refusé : 10 jours au plus

  Plan du scénario: Seul un administrateur de l'espace crée un jeton Administration pour lui
    Étant donné que Nadia autorise Administration
    Quand <qui> demande un jeton Administration de 7 jours pour payments-team
    Alors c'est refusé : <refus>

    Exemples:
      | qui   | refus                                  |
      | Karim | il faut administrer payments-team      |
      | Nadia | cet espace n'est pas ouvert à la personne |
