# language: fr
@personal-token-limits
Fonctionnalité: Borner un jeton personnel en durée, en débit et par la dernière connexion
  Un jeton perdu ou oublié ne sert ni longtemps ni sans limite : 90 jours au plus, jamais plus de 30 jours
  après la dernière connexion de sa personne à Foundry, et 600 appels par minute de l'horloge.

  Contexte:
    Étant donné que nous sommes le 2027-01-01 à 09:00:00
    Et que Karim est Contributeur de checkout

  Scénario: AC-01 Un jeton dure 90 jours au plus
    Quand Karim demande un jeton de 120 jours pour checkout
    Alors il lit « 90 jours au plus »
    Et aucun jeton n'est créé

  Plan du scénario: La durée demandée s'arrête à 90 jours
    Quand Karim demande un jeton de <jours> jours pour checkout
    Alors <issue>

    Exemples:
      | jours | issue                       |
      | 90    | le jeton est créé           |
      | 91    | il lit « 90 jours au plus » |

  Scénario: AC-02 Un jeton dort quand la personne ne se connecte plus
    Étant donné que Karim a créé, connecté à Foundry pour la dernière fois, un jeton de 90 jours pour checkout
    Quand il utilise son jeton le 2027-01-31 à 23:59:59
    Alors l'appel est accepté
    Quand il utilise son jeton le 2027-02-01 à 00:00:00
    Alors l'appel est refusé avec « Reconnectez-vous à Foundry pour réactiver ce jeton »

  Scénario: AC-03 Se reconnecter réveille le jeton, sur chaque réplique
    Étant donné que Karim a créé, connecté à Foundry pour la dernière fois, un jeton de 90 jours pour checkout
    Et qu'il utilise son jeton le 2027-02-01 à 10:00:00
    Et que l'appel est refusé avec « Reconnectez-vous à Foundry pour réactiver ce jeton »
    Quand Karim se connecte à Foundry
    Et qu'il utilise son jeton le 2027-02-01 à 10:00:01
    Alors l'appel est accepté
    Quand il utilise son jeton sur une autre réplique
    Alors l'appel est accepté

  Scénario: AC-04 Un jeton trop sollicité attend la prochaine minute de l'horloge
    Étant donné que Karim a créé, connecté à Foundry pour la dernière fois, un jeton de 90 jours pour checkout
    Et que ce jeton a servi à 600 appels, tous le 2027-01-02 à 10:15:40
    Quand il utilise son jeton le 2027-01-02 à 10:15:50
    Alors l'appel est refusé avec « Trop d'appels, réessayez dans une minute »
    Et il peut recommencer dans 10 secondes
    Quand il utilise son jeton le 2027-01-02 à 10:16:00
    Alors l'appel est accepté

  Scénario: Un jeton créé avant cette limite est ramené à 90 jours
    Étant donné que nous sommes le 2027-01-10 à 09:00:00
    Et que Karim avait créé, avant cette limite, un jeton de 200 jours
    Alors « Mes jetons » montre qu'il expire le 2027-04-10
    Et les jetons de l'instance montrent qu'il expire le 2027-04-10
    Étant donné que Karim se connecte à Foundry le 2027-04-01
    Quand il utilise son jeton le 2027-04-10 à 23:59:59
    Alors l'appel est accepté
    Quand il utilise son jeton le 2027-04-11 à 00:00:00
    Alors l'appel est refusé avec « Jeton expiré »

  Plan du scénario: Un jeton ramené à 90 jours reste listé 90 jours après sa nouvelle fin
    Étant donné que nous sommes le 2027-01-10 à 09:00:00
    Et que Karim avait créé, avant cette limite, un jeton de 200 jours
    Quand nous sommes le <jour> à 00:00:00
    Alors « Mes jetons » <montre> ce jeton

    Exemples:
      | jour       | montre         |
      | 2027-07-09 | montre encore  |
      | 2027-07-10 | ne montre plus |

  Scénario: Un jeton ne se tient pas éveillé par ses propres appels
    Étant donné que Karim a créé, connecté à Foundry pour la dernière fois, un jeton de 90 jours pour checkout
    Quand un script appelle Foundry avec ce jeton chaque jour jusqu'au 2027-01-31
    Et qu'il utilise son jeton le 2027-02-01 à 09:00:00
    Alors l'appel est refusé avec « Reconnectez-vous à Foundry pour réactiver ce jeton »

  Plan du scénario: Un jeton fini le dit, même quand sa personne ne se connecte plus
    Étant donné que Karim a créé, connecté à Foundry pour la dernière fois, un jeton de 30 jours pour checkout
    Et que ce jeton <fin>
    Quand il utilise son jeton le 2027-02-02 à 09:00:00
    Alors l'appel est refusé avec « <refus> »
    Et les jetons de l'instance ne le montrent pas en sommeil

    Exemples:
      | fin                  | refus         |
      | arrive à sa fin      | Jeton expiré  |
      | est révoqué par Nadia | Jeton révoqué |

  Scénario: Les listes disent qu'un jeton dort, et l'administratrice le révoque
    Étant donné que Karim a créé, connecté à Foundry pour la dernière fois, un jeton de 90 jours pour checkout
    Quand nous sommes le 2027-01-31 à 23:59:59
    Alors les jetons de l'instance ne le montrent pas en sommeil
    Quand nous sommes le 2027-02-01 à 00:00:00
    Alors les jetons de l'instance le montrent en sommeil
    Et « Mes jetons », tant que sa connexion n'est pas gardée, le montre en sommeil
    Quand Nadia révoque ce jeton
    Et que Karim se connecte à Foundry
    Et qu'il utilise son jeton le 2027-02-01 à 09:00:00
    Alors l'appel est refusé avec « Jeton révoqué »

  Scénario: Un appel refusé ne compte pas
    Étant donné que Karim a créé, connecté à Foundry pour la dernière fois, un jeton de 90 jours pour checkout
    Et que ce jeton qui dort est refusé à 600 appels, tous le 2027-02-01 à 10:15:40
    Quand Karim se connecte à Foundry
    Et qu'il utilise son jeton le 2027-02-01 à 10:15:50
    Alors l'appel est accepté

  Scénario: Le compte d'un jeton n'est pas celui d'un autre, ni celui d'une autre réplique
    Étant donné que Karim a créé, connecté à Foundry pour la dernière fois, un jeton de 90 jours pour checkout
    Et que ce jeton a servi à 600 appels, tous le 2027-01-02 à 10:15:40
    Quand il utilise son jeton sur une autre réplique
    Alors l'appel est accepté
    Quand Karim demande un jeton de 7 jours pour checkout
    Et qu'il utilise son jeton le 2027-01-02 à 10:15:50
    Alors l'appel est accepté

  Scénario: Un jeton trop sollicité ne fait plus lire le stockage
    Étant donné que Karim a créé, connecté à Foundry pour la dernière fois, un jeton de 90 jours pour checkout
    Et que ce jeton a servi à 600 appels, tous le 2027-01-02 à 10:15:40
    Et que le journal des jetons ne se lit plus
    Quand il utilise son jeton le 2027-01-02 à 10:15:50
    Alors l'appel est refusé avec « Trop d'appels, réessayez dans une minute »

  Scénario: De 700 appels au même instant, 600 passent
    Étant donné que Karim a créé, connecté à Foundry pour la dernière fois, un jeton de 90 jours pour checkout
    Quand 700 appels arrivent ensemble avec ce jeton
    Alors 600 sont acceptés

  Scénario: L'horloge qui recule d'un instant ne rend pas les appels déjà faits
    Étant donné que Karim a créé, connecté à Foundry pour la dernière fois, un jeton de 90 jours pour checkout
    Et que ce jeton a servi à 600 appels, tous le 2027-01-02 à 10:16:00
    Quand il utilise son jeton le 2027-01-02 à 10:15:59
    Alors l'appel est refusé avec « Trop d'appels, réessayez dans une minute »
    Et il peut recommencer dans 61 secondes
    Quand il utilise son jeton le 2027-01-02 à 10:16:01
    Alors l'appel est refusé avec « Trop d'appels, réessayez dans une minute »
    Quand il utilise son jeton le 2027-01-02 à 10:17:00
    Alors l'appel est accepté
