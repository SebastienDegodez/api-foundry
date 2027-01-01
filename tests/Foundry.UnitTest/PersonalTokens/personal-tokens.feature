# language: fr
@personal-tokens
Fonctionnalité: Créer un jeton personnel pour la CLI
  Une personne crée un jeton pour un de ses espaces, avec une permission et une fin. Il ne donne jamais plus
  que ce qu'elle peut faire elle-même au moment de l'appel. Foundry n'en garde que l'empreinte.

  Contexte:
    Étant donné que nous sommes le 2027-01-12
    Et cart-api et orders-api, API de checkout, et payments-api, API de paiements
    Et que Karim est Contributeur de checkout, rôle donné à son nom
    Et que Karim est membre de paiements par son groupe

  Scénario: AC-01 Un jeton n'est montré qu'une fois
    Quand Karim crée le jeton « poste de Karim » pour checkout, en Lecture, pour 30 jours
    Alors Karim voit le jeton, qui commence par « foundry_pat_ »
    Et « Mes jetons » montre
      | nom            | espace   | permission | expire le  | expiré |
      | poste de Karim | checkout | Lecture    | 2027-02-11 | non    |
    Et ni « Mes jetons » ni ce que Foundry garde ne contiennent le jeton

  Scénario: AC-02 La CLI lit avec le jeton
    Étant donné que Karim a créé le jeton « poste de Karim » pour checkout, en Lecture, pour 30 jours
    Quand Karim liste les API de son équipe avec ce jeton
    Alors il lit cart-api et orders-api
    Et il ne lit pas payments-api

  Scénario: AC-03 Une permission absente est refusée
    Étant donné que Karim a créé le jeton « poste de Karim » pour checkout, en Lecture, pour 30 jours
    Et une proposition d'exemples de checkout, relue par Karim
    Quand Karim ouvre une PR d'exemples avec ce jeton
    Alors la demande est refusée car le jeton ne permet pas de proposer
    Et aucune PR n'est ouverte

  Scénario: AC-04 Un rôle retiré coupe le jeton
    Étant donné que Karim a créé le jeton « poste de Karim » pour checkout, en Lecture, pour 30 jours
    Et que Karim liste les API de son équipe avec ce jeton
    Quand Nadia retire à Karim son rôle dans checkout
    Et que Karim liste les API de son équipe avec ce jeton
    Alors le jeton est refusé

  Scénario: AC-05 Un jeton expiré ne sert plus
    Étant donné que Karim a créé le jeton « poste de Karim » pour checkout, en Lecture, pour 30 jours
    Quand Karim liste les API de son équipe avec ce jeton le 2027-02-11 à 23:59:59
    Alors il lit cart-api et orders-api
    Quand Karim liste les API de son équipe avec ce jeton le 2027-02-12 à 00:00:00
    Alors le jeton est refusé car il a expiré
    Et « Mes jetons » montre
      | nom            | espace   | permission | expire le  | expiré |
      | poste de Karim | checkout | Lecture    | 2027-02-11 | oui    |

  Scénario: Un jeton en Génération produit des exemples et n'ouvre pas de PR
    Étant donné que Karim a créé le jeton « intégration » pour checkout, en Génération, pour 30 jours
    Quand Karim génère les exemples de cart-api avec ce jeton
    Alors les exemples sont produits
    Étant donné une proposition d'exemples de checkout, relue par Karim
    Quand Karim ouvre une PR d'exemples avec ce jeton
    Alors la demande est refusée car le jeton ne permet pas de proposer
    Et aucune PR n'est ouverte

  Scénario: Un jeton en Proposition ouvre la PR
    Étant donné que Karim a créé le jeton « livraison » pour checkout, en Proposition, pour 30 jours
    Et une proposition d'exemples de checkout, relue par Karim
    Quand Karim ouvre une PR d'exemples avec ce jeton
    Alors la PR est ouverte

  Plan du scénario: Un jeton en Proposition ouvre la PR d'un contrat
    Étant donné que Karim a créé le jeton « livraison » pour checkout, en Proposition, pour 30 jours
    Quand Karim ouvre une PR <changement> avec ce jeton
    Alors la PR est ouverte
    Et Foundry annonce la PR

    Exemples:
      | changement                                       |
      | qui corrige le contrat de cart-api               |
      | qui aligne le contrat de cart-api sur son trafic |

  Plan du scénario: Un jeton en Génération n'ouvre aucune PR, ni d'un contrat ni du dossier d'équipe
    Étant donné que Karim a créé le jeton « intégration » pour checkout, en Génération, pour 30 jours
    Quand Karim ouvre une PR <changement> avec ce jeton
    Alors la demande est refusée car le jeton ne permet pas de proposer
    Et aucune PR n'est ouverte

    Exemples:
      | changement                                       |
      | qui corrige le contrat de cart-api               |
      | qui aligne le contrat de cart-api sur son trafic |
      | qui change un dictionnaire de checkout           |

  Scénario: Un jeton en Génération n'essaie pas non plus la PR d'un dictionnaire
    Étant donné que Karim a créé le jeton « intégration » pour checkout, en Génération, pour 30 jours
    Quand Karim essaie une PR qui change un dictionnaire de checkout avec ce jeton
    Alors la demande est refusée car le jeton ne permet pas de proposer

  Scénario: Un jeton ne dit rien des propositions d'un autre espace, même un espace de sa personne
    Étant donné que Karim a créé le jeton « livraison » pour checkout, en Proposition, pour 30 jours
    Quand Karim accepte avec ce jeton un exemple d'une proposition de paiements qui n'existe pas
    Alors la demande est refusée car paiements n'est pas ouvert à Karim

  Scénario: Un jeton ne propose rien pour une API affectée à un autre espace, même un espace de sa personne
    Étant donné que Karim a créé le jeton « livraison » pour checkout, en Proposition, pour 30 jours
    Et une proposition d'exemples de checkout, relue par Karim
    Et cart-api, affectée à paiements
    Quand Karim ouvre une PR d'exemples avec ce jeton
    Alors la demande est refusée car cart-api appartient à paiements
    Et aucune PR n'est ouverte

  Scénario: Un jeton ne donne pas plus que le rôle de sa personne
    Étant donné que Karim a créé le jeton « livraison » pour checkout, en Proposition, pour 30 jours
    Et que Nadia fait de Karim un Lecteur de checkout
    Quand Karim génère les exemples de cart-api avec ce jeton
    Alors la demande est refusée car Karim ne fait que lire checkout

  Scénario: Un jeton s'appuie sur les groupes lus à la dernière connexion
    Étant donné que Karim a créé le jeton « paie » pour paiements, en Lecture, pour 30 jours
    Quand Karim, sorti du groupe paiements, se reconnecte à la page web le 2027-01-20
    Et que Karim liste les API de son équipe avec ce jeton
    Alors le jeton est refusé
    Et « Mes jetons » date ses groupes du 2027-01-20

  Scénario: La lecture la plus récente des groupes gagne, même faite avant le premier jeton
    Étant donné que nous sommes le 2027-01-20
    Et que Karim, sorti du groupe paiements, ouvre la page web sur une session du 2027-01-20
    Quand Karim, sur une session du 2027-01-12 où il était de paiements, crée un jeton pour paiements
    Et que Karim ouvre encore la page web sur sa session du 2027-01-20
    Et que Karim liste les API de son équipe avec ce jeton
    Alors le jeton est refusé
    Et « Mes jetons » date ses groupes du 2027-01-20

  Scénario: Un journal qui ne se lit pas en entier ne prend aucun jeton
    Étant donné que Karim a créé le jeton « poste de Karim » pour checkout, en Lecture, pour 30 jours
    Et une ligne illisible dans le journal des jetons
    Et nous sommes le 2027-01-20
    Quand Karim tente de créer le jeton « intégration » pour checkout, en Lecture, pour 30 jours
    Alors la demande est refusée car Foundry ne peut pas lire les jetons
    Et Foundry n'a rien écrit

  Scénario: Personne ne crée un jeton avec un jeton
    Étant donné que Karim a créé le jeton « livraison » pour checkout, en Proposition, pour 30 jours
    Quand Karim crée un autre jeton avec ce jeton
    Alors la demande est refusée car Karim doit se connecter à la page web

  Plan du scénario: Un jeton se crée dans un de ses espaces
    Quand Karim tente de créer le jeton « ailleurs » pour <espace>, en Lecture, pour 30 jours
    Alors la demande est refusée car <espace> n'est pas ouvert à Karim

    Exemples:
      | espace     |
      | livraison  |
      | Livraison! |

  Scénario: Un jeton se crée pour un espace
    Quand Karim tente de créer un jeton sans dire l'espace
    Alors la demande est refusée car aucun espace n'est nommé

  Scénario: « Mes jetons » montre d'abord le dernier créé
    Étant donné que Karim a créé le jeton « poste de Karim » pour checkout, en Lecture, pour 30 jours
    Et que Karim a créé le jeton « livraison » pour checkout, en Proposition, pour 1 jours
    Alors « Mes jetons » montre
      | nom            | espace   | permission  | expire le  | expiré |
      | livraison      | checkout | Proposition | 2027-01-13 | non    |
      | poste de Karim | checkout | Lecture     | 2027-02-11 | non    |
