# language: fr
@personal-token-revocation
Fonctionnalité: Voir ses jetons personnels, leur dernier usage, et les révoquer
  Une personne voit ses jetons et coupe tout de suite un jeton perdu. L'administrateur d'un espace fait de même
  pour les jetons de son espace, l'administrateur de l'instance pour tous. Une révocation dit qui l'a décidée.

  Contexte:
    Étant donné que nous sommes le 2027-01-12 à 09:00
    Et que Karim est Contributeur de checkout et de paiements
    Et que Paul est Administrateur de checkout
    Et que Nadia administre l'instance
    Et que Karim a créé le jeton « poste de Karim » pour checkout, en Lecture, pour 30 jours
    Et que Karim a créé le jeton « paie » pour paiements, en Lecture, pour 30 jours

  Scénario: AC-01 Mes jetons montrent leur dernier usage
    Étant donné que le jeton « poste de Karim » sert le 2027-01-14 à 10:15
    Quand Karim ouvre « Mes jetons »
    Alors il lit
      | nom            | espace    | permission | expire le  | dernier usage    | révoqué par |
      | paie           | paiements | Lecture    | 2027-02-11 |                  |             |
      | poste de Karim | checkout  | Lecture    | 2027-02-11 | 2027-01-14 10:15 |             |

  Scénario: AC-02 Un jeton révoqué ne sert plus
    Étant donné que le jeton « poste de Karim » sert le 2027-01-14 à 10:15
    Quand Karim révoque « poste de Karim »
    Alors l'appel suivant avec « poste de Karim » est refusé, sur chaque réplique, car le jeton est révoqué
    Et « paie » sert encore

  Scénario: AC-03 Un administrateur d'espace ne voit que les jetons de son espace
    Quand Paul ouvre les jetons de checkout
    Alors il lit seulement « poste de Karim », de karim
    Quand Paul révoque « poste de Karim »
    Alors l'appel suivant avec « poste de Karim » est refusé, sur chaque réplique, car le jeton est révoqué

  Scénario: AC-04 Une révocation par un administrateur se lit
    Étant donné que nous sommes le 2027-01-15 à 08:30
    Quand Nadia révoque « paie »
    Et que Karim ouvre « Mes jetons »
    Alors il lit
      | nom            | espace    | permission | expire le  | dernier usage | révoqué par               |
      | paie           | paiements | Lecture    | 2027-02-11 |               | Nadia le 2027-01-15 08:30 |
      | poste de Karim | checkout  | Lecture    | 2027-02-11 |               |                           |

  Scénario: L'administratrice de l'instance voit tous les jetons
    Quand Nadia ouvre les jetons de l'instance
    Alors elle lit « paie » de karim, puis « poste de Karim » de karim

  Plan du scénario: Un jeton se montre par l'identifiant de sa personne quand Foundry ne sait plus la nommer
    Étant donné que ce que Foundry a lu de Karim <état>
    Quand Paul ouvre les jetons de checkout
    Alors il lit seulement « poste de Karim », de karim

    Exemples:
      | état           |
      | ne se lit plus |
      | n'est plus là  |

  Plan du scénario: Les jetons d'un espace ne se montrent qu'à ses administrateurs
    Quand <personne> ouvre les jetons de <espace>
    Alors la liste est refusée car <raison>

    Exemples:
      | personne | espace    | raison                                          |
      | Paul     | paiements | cette personne n'est pas membre de l'espace     |
      | Karim    | checkout  | cette personne ne gère pas les membres          |
      | Paul     | l'instance | cette personne n'administre pas l'instance     |

  Plan du scénario: Un agent ne lit aucun jeton, même autorisé par une administratrice
    Quand l'agent de Nadia ouvre les jetons de <espace>
    Alors la liste est refusée car cette personne <raison>

    Exemples:
      | espace     | raison                       |
      | checkout   | n'est pas membre de l'espace |
      | l'instance | n'administre pas l'instance  |

  Plan du scénario: Hors de la page web, une administratrice ne lit aucun jeton
    Quand Nadia, hors de la page web, ouvre les jetons de <espace>
    Alors la liste est refusée car elle se lit sur la page web

    Exemples:
      | espace     |
      | checkout   |
      | l'instance |

  Scénario: Le jeton d'un autre espace ne se devine pas, même par son identifiant
    Quand Paul révoque « paie »
    Alors il lit la même réponse que pour un jeton qui n'existe pas
    Et « paie » sert encore

  Scénario: Un membre de l'espace ne révoque pas le jeton d'une autre personne
    Étant donné que Lina est Contributeur de checkout
    Quand Lina révoque « poste de Karim »
    Alors elle lit la même réponse que pour un jeton qui n'existe pas
    Et « poste de Karim » sert encore

  Scénario: Une personne sans rôle voit encore ses jetons et les révoque
    Étant donné que Nadia retire à Karim ses rôles
    Quand Karim révoque « poste de Karim »
    Et que Karim ouvre « Mes jetons »
    Alors « poste de Karim » y est révoqué par karim

  Scénario: Un jeton ne révoque aucun jeton
    Quand Karim révoque « poste de Karim » avec le jeton « paie »
    Alors la révocation est refusée car elle se fait sur la page web
    Et « poste de Karim » sert encore

  Scénario: La première révocation reste
    Étant donné que Paul révoque « poste de Karim »
    Et que nous sommes le 2027-01-20 à 09:00
    Quand Nadia révoque « poste de Karim »
    Et que Karim ouvre « Mes jetons »
    Alors « poste de Karim » y est révoqué par Paul

  Scénario: De deux révocations à la même seconde, une seule est gardée
    Quand Paul et Nadia révoquent « poste de Karim » en même temps
    Et que Karim ouvre « Mes jetons »
    Alors « poste de Karim » y est révoqué par un seul des deux
    Et le journal des jetons ne garde qu'une révocation

  Scénario: Un jeton expiré ne se révoque plus
    Étant donné que nous sommes le 2027-02-12 à 00:00
    Quand Karim révoque « poste de Karim »
    Et que Karim ouvre « Mes jetons »
    Alors « poste de Karim » y est expiré, et révoqué par personne

  Scénario: Le dernier usage s'écrit au plus une fois par heure, toutes répliques confondues
    Étant donné que le jeton « poste de Karim » sert le 2027-01-14 à 10:15
    Quand le jeton « poste de Karim » sert sur une autre réplique le 2027-01-14 à 11:14
    Alors le dernier usage de « poste de Karim » est 2027-01-14 10:15
    Quand le jeton « poste de Karim » sert le 2027-01-14 à 11:15
    Alors le dernier usage de « poste de Karim » est 2027-01-14 11:15

  Plan du scénario: Un jeton révoqué reste listé 90 jours
    Étant donné que Karim révoque « poste de Karim »
    Quand nous sommes le <jour> à 08:59
    Alors « Mes jetons » <montre> « poste de Karim »

    Exemples:
      | jour       | montre           |
      | 2027-04-12 | montre encore    |
      | 2027-04-13 | ne montre plus   |

  Plan du scénario: Un jeton expiré reste listé 90 jours
    Quand nous sommes le <jour> à 00:00
    Alors « Mes jetons » <montre> « poste de Karim »

    Exemples:
      | jour       | montre           |
      | 2027-05-12 | montre encore    |
      | 2027-05-13 | ne montre plus   |

  Scénario: Un journal illisible refuse tout, et ne prend aucune révocation
    Étant donné que Karim révoque « paie »
    Et une révocation illisible dans le journal des jetons
    Quand Karim révoque « poste de Karim »
    Alors la révocation est refusée car Foundry ne peut pas lire les jetons
    Et l'appel suivant avec « poste de Karim » est refusé car Foundry ne peut pas lire les jetons

  Scénario: Un dernier usage illisible ne ferme aucune liste et n'empêche aucune révocation
    Étant donné que le jeton « poste de Karim » sert le 2027-01-14 à 10:15
    Et que le jeton « paie » sert le 2027-01-14 à 10:15
    Et un dernier usage illisible de « poste de Karim »
    Quand Karim ouvre « Mes jetons »
    Alors il lit
      | nom            | espace    | permission | expire le  | dernier usage    | révoqué par |
      | paie           | paiements | Lecture    | 2027-02-11 | 2027-01-14 10:15 |             |
      | poste de Karim | checkout  | Lecture    | 2027-02-11 | inconnu          |             |
    Quand Paul ouvre les jetons de checkout
    Alors il lit seulement « poste de Karim », de karim
    Quand Paul révoque « poste de Karim »
    Alors l'appel suivant avec « poste de Karim » est refusé, sur chaque réplique, car le jeton est révoqué
