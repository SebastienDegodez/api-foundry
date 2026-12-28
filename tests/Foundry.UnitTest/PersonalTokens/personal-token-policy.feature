# language: fr
@personal-token-policy
Fonctionnalité: Limiter les jetons personnels de l'instance, ou les désactiver
  L'administratrice baisse la durée des jetons à créer, retire une permission à tous, ou les refuse tous. Sans décision de sa part, un
  jeton dure 90 jours au plus et a l'une des trois permissions. Chaque changement garde qui l'a fait et quand.
  Nadia administre l'instance ; Karim est Contributeur de checkout et se connecte chaque jour.

  Contexte:
    Étant donné que nous sommes le 2027-01-01 à 09:00:00
    Et que Karim est Contributeur de checkout

  Scénario: AC-01 La durée baissée compte pour les nouveaux jetons, pas pour ceux déjà créés
    Étant donné que Karim a créé un jeton de 90 jours en Proposition
    Et que nous sommes le 2027-01-11 à 09:00:00
    Quand Nadia fixe la durée maximale à 30 jours
    Et que Karim demande un jeton de 60 jours en Lecture
    Alors il lit « 30 jours au plus »
    Et « Mes jetons » montre un seul jeton, qui expire le 2027-04-01
    Et ce jeton est accepté

  Plan du scénario: La durée demandée s'arrête à celle que l'administratrice a fixée
    Quand Nadia fixe la durée maximale à 30 jours
    Et que Karim demande un jeton de <jours> jours en Lecture
    Alors <issue>

    Exemples:
      | jours | issue                       |
      | 30    | le jeton est créé           |
      | 31    | il lit « 30 jours au plus » |
      | 120   | il lit « 30 jours au plus » |
      | 0     | il lit « 30 jours au plus » |

  Scénario: AC-02 Une permission retirée ne sert plus aux jetons déjà créés
    Étant donné que Karim a créé un jeton de 90 jours en Proposition
    Quand Nadia retire la permission Proposition
    Alors ce jeton ne permet plus de proposer, et permet encore de générer
    Et ce jeton reste limité ainsi sur une autre réplique

  Plan du scénario: Une permission retirée ne se choisit plus, et retire celles qui la comprennent
    Quand Nadia retire la permission <retirée>
    Alors « Mes jetons » propose « <restent> »
    Quand Karim demande un jeton de 30 jours en <choisie>
    Alors <issue>

    Exemples:
      | retirée     | restent             | choisie     | issue                           |
      | Proposition | Lecture, Génération | Proposition | il lit « n'autorise plus cette » |
      | Proposition | Lecture, Génération | Génération  | le jeton est créé               |
      | Génération  | Lecture             | Génération  | il lit « n'autorise plus cette » |
      | Génération  | Lecture             | Lecture     | le jeton est créé               |

  Scénario: Une permission rendue sert de nouveau aux jetons qui l'avaient
    Étant donné que Karim a créé un jeton de 90 jours en Proposition
    Et que Nadia retire la permission Génération
    Quand Nadia rend la permission Proposition
    Alors ce jeton permet de proposer

  Scénario: Un jeton plus faible que la limite ne gagne rien
    Étant donné que Karim a créé un jeton de 90 jours en Lecture
    Quand Nadia retire la permission Proposition
    Alors ce jeton ne permet pas de générer

  Scénario: AC-03 Les jetons se désactivent d'un coup, puis reprennent
    Étant donné que Karim a créé un jeton de 90 jours en Proposition
    Quand Nadia désactive les jetons personnels
    Alors ce jeton est refusé avec « Les jetons personnels sont désactivés par l'administrateur »
    Et « Mes jetons » les dit désactivés
    Quand Karim demande un jeton de 30 jours en Lecture
    Alors il lit « Les jetons personnels sont désactivés par l'administrateur »
    Quand Nadia réactive les jetons personnels
    Alors ce jeton est accepté
    Et « Mes jetons » les dit activés

  Scénario: Réactiver les jetons ne ranime pas celui qui a expiré entre-temps
    Étant donné que Karim a créé un jeton de 30 jours en Lecture
    Et que Nadia désactive les jetons personnels
    Quand nous sommes le 2027-02-01 à 00:00:00
    Alors ce jeton est refusé avec « Jeton expiré »
    Quand Nadia réactive les jetons personnels
    Alors ce jeton est refusé avec « Jeton expiré »

  Scénario: Un jeton désactivé n'invite pas à se reconnecter
    Étant donné que Karim a créé un jeton de 90 jours en Lecture
    Et que Nadia désactive les jetons personnels
    Quand nous sommes le 2027-02-15 à 09:00:00, sans que Karim se reconnecte
    Alors ce jeton est refusé avec « Les jetons personnels sont désactivés par l'administrateur »

  Scénario: Un changement ne touche que ce que l'administratrice a changé
    Étant donné que Nadia fixe la durée maximale à 30 jours
    Et que Nadia désactive les jetons personnels
    Quand Thomas retire la permission Proposition
    Alors l'instance refuse les jetons, limités à 30 jours et à « Lecture, Génération »

  Scénario: Chaque changement garde qui l'a fait et quand, un changement sans effet n'en est pas un
    Étant donné que Nadia fixe la durée maximale à 30 jours
    Et que nous sommes le 2027-01-11 à 09:00:00
    Quand Thomas désactive les jetons personnels
    Et que Thomas fixe la durée maximale à 30 jours
    Alors le journal montre
      | qui    | quand      | activés | durée | permissions                      |
      | Thomas | 2027-01-11 | non     | 30    | Lecture, Génération, Proposition |
      | Nadia  | 2027-01-01 | oui     | 30    | Lecture, Génération, Proposition |

  Scénario: Une décision prise sur des limites changées depuis ne les écrase pas
    Étant donné que Nadia a lu les limites
    Et que Thomas fixe la durée maximale à 30 jours
    Quand Nadia désactive les jetons personnels d'après ce qu'elle a lu
    Alors c'est refusé : limites changées depuis
    Et « Mes jetons » les dit activés
    Quand Nadia relit les limites
    Et Nadia désactive les jetons personnels d'après ce qu'elle a lu
    Alors l'instance refuse les jetons, limités à 30 jours et à « Lecture, Génération, Proposition »

  Plan du scénario: Une limite que Foundry ne connaît pas ne change rien
    Quand Nadia tente de fixer <limite>
    Alors elle lit « <refus> »
    Et rien n'est changé

    Exemples:
      | limite                       | refus               |
      | la durée maximale à 0 jours  | 90 jours au plus    |
      | la durée maximale à 91 jours | 90 jours au plus    |
      | la permission « écriture »   | Lecture, Génération |

  Plan du scénario: Seul un administrateur de l'instance connecté à la page web limite les jetons, ou lit ces limites
    Quand <qui> tente de désactiver les jetons personnels
    Alors c'est refusé : <refus>
    Et rien n'est changé
    Quand <qui> tente de lire les limites
    Alors c'est refusé : <refus>

    Exemples:
      | qui                             | refus                      |
      | Karim                           | administrateur requis      |
      | Nadia, avec un jeton personnel  | administrateur requis      |
      | un agent de Nadia               | connexion à la page requise |
      | Nadia, hors de la page web      | connexion à la page requise |

  Scénario: Des limites illisibles ferment tous les jetons
    Étant donné que Karim a créé un jeton de 90 jours en Lecture
    Et que Nadia fixe la durée maximale à 30 jours
    Quand les limites ne se lisent plus
    Alors ce jeton est refusé avec « Foundry ne peut pas lire les jetons personnels »
    Quand Karim demande un jeton de 30 jours en Lecture
    Alors il lit « Foundry ne peut pas lire les jetons personnels »
