# language: fr
@reader-rights
Fonctionnalité: Un Lecteur voit l'espace et n'y change rien
  Le rôle donné à un groupe décide de ce que ses membres peuvent faire dans l'espace. Un Lecteur voit tout ;
  changer demande le droit « API : Modifier », que le Contributeur et l'Administrateur d'espace ont.

  Contexte:
    Étant donné une proposition d'acme-payments à relire dans payments-team

  Scénario: Une équipe dont rien n'est réglé garde ses droits
    Quand Inès, du groupe payments-team, accepte l'exemple proposé
    Alors l'exemple est accepté

  Scénario: Un Lecteur voit l'espace, et sa décision est refusée
    Étant donné que GRP-SEC-AUDIT est Lecteur de payments-team
    Quand Karim, du groupe GRP-SEC-AUDIT, tente d'accepter l'exemple proposé
    Alors payments-team est un espace de Karim
    Et la demande est refusée car Karim est Lecteur de payments-team
    Et l'exemple reste à relire

  Scénario: Le rôle le plus fort gagne
    Étant donné que payments-team est Lecteur de payments-team
    Et que GRP-SEC-LEADS est Administrateur d'espace de payments-team
    Quand Karim, du groupe payments-team, tente d'accepter l'exemple proposé
    Alors la demande est refusée car Karim est Lecteur de payments-team
    Quand Inès, des groupes payments-team et GRP-SEC-LEADS, accepte l'exemple proposé
    Alors l'exemple est accepté

  Scénario: Un rôle retiré ne sert plus dès la demande suivante
    Étant donné que GRP-SEC-AUDIT est Contributeur de payments-team
    Et que le rôle de GRP-SEC-AUDIT dans payments-team est retiré
    Quand Karim, du groupe GRP-SEC-AUDIT, tente d'accepter l'exemple proposé
    Alors la demande est refusée car Karim n'est pas membre de payments-team
    Et payments-team n'est pas un espace de Karim

  Plan du Scénario: Un rôle donné par e-mail avant la première connexion demande une adresse vérifiée
    Étant donné que karim@acme.example est Contributeur de payments-team
    Quand Karim, connecté·e avec l'adresse <état> <adresse>, tente d'accepter l'exemple proposé
    Alors <résultat>

    Exemples:
      | état                        | adresse            | résultat                                                             |
      | vérifiée                    | Karim@ACME.example | l'exemple est accepté                                                |
      | non vérifiée                | karim@acme.example | la demande est refusée car Karim n'est pas membre de payments-team   |
      | à la vérification inconnue  | karim@acme.example | la demande est refusée car Karim n'est pas membre de payments-team   |
      | vérifiée                    | nora@acme.example  | la demande est refusée car Karim n'est pas membre de payments-team   |

  Scénario: Une personne choisit parmi ses espaces et sait où elle ne fait que lire
    Étant donné que GRP-SEC-AUDIT est Lecteur de payments-team
    Quand Karim, des groupes GRP-SEC-AUDIT et checkout-team, ouvre ses espaces
    Alors ses espaces sont « checkout-team : lire et modifier, payments-team : lire »
    Étant donné que GRP-SEC-LEADS est Administrateur d'espace de payments-team
    Quand Inès, des groupes checkout-team et GRP-SEC-LEADS, ouvre ses espaces
    Alors ses espaces sont « checkout-team : lire et modifier, payments-team : administrer »
    Quand Nora, du groupe GRP-SEC-OTHER, ouvre ses espaces
    Alors aucun espace ne lui est proposé

  Scénario: Seul l'Administrateur d'espace gère les API de l'équipe
    Étant donné que GRP-SEC-LEADS est Administrateur d'espace de payments-team
    Et que GRP-SEC-AUDIT est Lecteur de payments-team
    Alors Inès, des groupes payments-team et GRP-SEC-LEADS, gère les API de payments-team
    Et Lucas, du groupe payments-team, ne gère les API d'aucun espace
    Et Karim, du groupe GRP-SEC-AUDIT, ne gère les API d'aucun espace
    Et Thomas, du groupe foundry-admins, ne gère les API d'aucun espace

  Scénario: Le groupe des administrateurs de l'instance n'est jamais un espace
    Étant donné que foundry-admins est Contributeur de payments-team
    Quand Thomas, du groupe foundry-admins, accepte l'exemple proposé
    Alors l'exemple est accepté
    Et foundry-admins n'est pas un espace de Thomas
