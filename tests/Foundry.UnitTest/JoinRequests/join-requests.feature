# language: fr
@join-requests
Fonctionnalité: Demander à rejoindre un espace
  Une personne demande à rejoindre un espace ; son administrateur accepte ou refuse. La demande porte l'adresse vérifiée de
  la personne, et l'acceptation est une décision du journal des rôles, comme un rôle donné directement.

  Contexte:
    Étant donné les espaces paiements, affiché « Équipe Paiements », et checkout, affiché « Équipe Checkout »
    Et qu'Inès est Administratrice d'espace de paiements
    Et que Paul est Administrateur d'espace de checkout

  # AC-01
  Scénario: Une personne sans espace peut en demander un
    Quand Claire ouvre la liste des espaces à rejoindre
    Alors elle y lit « Équipe Checkout, Équipe Paiements »
    Quand Claire demande à rejoindre paiements
    Alors Claire lit « Demande en attente » pour paiements
    Et Inès voit la demande de Claire pour paiements, avec le rôle Contributeur proposé

  # AC-02
  Scénario: Une demande acceptée ouvre l'espace
    Étant donné la demande de Claire en attente pour paiements
    Quand Inès l'accepte le 2026-12-26 sans changer le rôle proposé
    Alors Claire est Contributeur de paiements
    Et le journal des rôles de paiements affiche « Inès · 2026-12-26 · claire@acme.example : aucun → Contributeur »
    Et Inès ne voit aucune demande

  Scénario: L'administrateur choisit un autre rôle en acceptant
    Étant donné la demande de Claire en attente pour paiements
    Quand Inès l'accepte avec le rôle Lecteur
    Alors Claire est Lecteur de paiements

  # AC-03
  Scénario: Une demande refusée se lit et n'ouvre rien
    Étant donné la demande de Karim en attente pour paiements
    Quand Inès la refuse
    Alors Karim lit « Demande refusée » pour paiements
    Et Karim n'a aucun rôle dans paiements
    Et Inès ne voit aucune demande
    Quand Karim demande à rejoindre paiements
    Alors Karim lit « Demande en attente » pour paiements

  # AC-04
  Scénario: Une seule demande en cours par espace
    Étant donné la demande de Claire en attente pour paiements
    Quand Claire tente encore de demander à rejoindre paiements
    Alors sa demande est refusée car une autre est déjà en attente
    Et Claire lit « Demande en attente » pour paiements
    Et Inès voit 1 demande

  # AC-05
  Plan du Scénario: Un autre espace ne voit pas la demande, même par son identifiant
    Étant donné la demande de Claire en attente pour paiements
    Alors Paul ne voit aucune demande
    Quand Paul tente de <répondre>
    Alors Paul lit que cette demande n'attend plus de réponse
    Et Claire lit « Demande en attente » pour paiements
    Et Claire n'a aucun rôle dans paiements

    Exemples:
      | répondre   |
      | l'accepter |
      | la refuser |

  Scénario: Un membre sans la gestion des membres ne voit pas les demandes de son espace
    Étant donné la demande de Claire en attente pour paiements
    Et que Lucas est Contributeur de paiements
    Alors Lucas ne voit aucune demande et ne peut répondre à aucune
    Quand Lucas tente de l'accepter
    Alors Lucas lit que cette demande n'attend plus de réponse

  # Exemple 6
  Plan du Scénario: Une adresse que le fournisseur n'a pas vérifiée ne demande rien
    Étant donné que l'adresse de Marc est <état>
    Quand Marc ouvre la liste des espaces à rejoindre
    Alors il lit que son adresse n'est pas vérifiée, et aucun espace
    Quand Marc tente de demander à rejoindre paiements
    Alors sa demande est refusée car son adresse n'est pas vérifiée

    Exemples:
      | état                |
      | non vérifiée        |
      | passée sous silence |

  # Exemple 7
  Scénario: L'administratrice de l'instance répond pour un espace sans administrateur
    Étant donné l'espace livraison, affiché « Livraison », sans administrateur
    Quand Claire demande à rejoindre livraison
    Alors Nadia voit la demande de Claire pour livraison, signalée sans administrateur
    Quand Nadia l'accepte le 2026-12-26 sans changer le rôle proposé
    Alors Claire est Contributeur de livraison

  Scénario: Un groupe administrateur suffit à un espace, et l'administratrice de l'instance voit tout
    Étant donné l'espace livraison, affiché « Livraison », sans administrateur
    Et que le groupe GRP-LIVRAISON est Administrateur d'espace de livraison
    Quand Claire demande à rejoindre livraison
    Alors Nadia voit la demande de Claire pour livraison

  # Exemple 8
  Scénario: Une demande retirée ne se voit plus et peut être refaite
    Étant donné la demande de Claire en attente pour paiements
    Quand Claire retire sa demande pour paiements
    Alors Inès ne voit aucune demande
    Et Claire ne lit plus de demande pour paiements
    Quand Claire demande à rejoindre paiements
    Alors Inès voit 1 demande

  Scénario: Une demande n'est retirée que par la personne qui l'a faite, elle-même
    Étant donné la demande de Claire en attente pour paiements
    Quand Karim tente de retirer la demande de Claire
    Alors Karim lit que cette demande n'attend plus de réponse
    Quand Claire tente de retirer sa demande pour une entreprise partenaire
    Alors le retrait est refusé car un partenaire n'est pas une personne de l'instance
    Et Claire lit « Demande en attente » pour paiements

  Scénario: La demande la plus ancienne se lit d'abord, une demande refaite comptant du jour où elle l'est
    Étant donné la demande de Claire en attente pour paiements
    Quand Karim demande à rejoindre paiements le 2026-12-26
    Et Claire retire sa demande pour paiements
    Et Claire demande à rejoindre paiements le 2026-12-27
    Alors Inès lit la demande de Karim, puis celle de Claire

  # Exemple 9
  Scénario: Un rôle donné directement clôt la demande
    Étant donné la demande de Claire en attente pour paiements
    Quand Inès donne directement à Claire le rôle Contributeur de paiements
    Alors Inès ne voit aucune demande
    Et Claire est Contributeur de paiements
    Quand Inès retire à Claire son rôle dans paiements
    Alors Inès ne voit aucune demande
    Et Claire ne lit plus de demande pour paiements

  Scénario: Le second de deux administrateurs lit que la demande n'attend plus
    Étant donné la demande de Claire en attente pour paiements
    Quand Inès l'accepte le 2026-12-26 sans changer le rôle proposé
    Et Nadia tente de la refuser
    Alors Nadia lit que cette demande n'attend plus de réponse
    Et Claire est Contributeur de paiements

  Scénario: Une personne ne demande que ce qu'elle n'a pas, parmi ce que Foundry connaît
    Étant donné que Claire est Lecteur de checkout
    Et que des exemples sont gardés pour l'espace foundry-admins
    Quand Claire ouvre la liste des espaces à rejoindre
    Alors elle y lit « Équipe Paiements »
    Quand Claire tente de demander à rejoindre checkout
    Alors sa demande est refusée car elle est déjà dans cet espace
    Quand Claire tente de demander à rejoindre inconnu
    Alors sa demande est refusée car Foundry ne connaît pas cet espace
    Quand Claire tente de demander à rejoindre foundry-admins
    Alors sa demande est refusée car Foundry ne connaît pas cet espace

  Scénario: Une personne déjà dans l'espace par son groupe ne le demande pas
    Étant donné que Lina est du groupe checkout
    Quand Lina tente de demander à rejoindre checkout
    Alors sa demande est refusée car elle est déjà dans cet espace

  Scénario: Un espace disparu ne s'ouvre plus, et sa demande peut être refusée
    Étant donné que des exemples sont gardés pour l'espace ephemere
    Et la demande de Claire en attente pour ephemere
    Et que plus rien n'est gardé pour l'espace ephemere
    Quand Nadia tente de l'accepter
    Alors sa demande est refusée car Foundry ne connaît pas cet espace
    Et Claire lit « Demande en attente » pour ephemere
    Quand Nadia la refuse
    Alors Nadia ne voit aucune demande
    Et Claire ne voit plus l'espace ephemere

  Scénario: Dix demandes par jour au plus, retirées comprises
    Étant donné que Claire a fait puis retiré 10 demandes pour paiements le 2026-12-26
    Quand Claire tente de demander à rejoindre checkout
    Alors sa demande est refusée car elle en a fait 10 en un jour
    Quand Karim demande à rejoindre paiements
    Alors Inès voit 1 demande
    Quand Claire demande à rejoindre checkout le 2026-12-27
    Alors Claire lit « Demande en attente » pour checkout

  Scénario: Ni un jeton personnel, ni un agent, ni un partenaire ne demande
    Quand Claire tente de demander à rejoindre paiements avec un jeton personnel
    Alors sa demande est refusée car elle doit se connecter à la page web
    Quand Claire tente de demander à rejoindre paiements par un agent
    Alors sa demande est refusée car elle doit se connecter à la page web
    Quand Claire tente de demander à rejoindre paiements pour une entreprise partenaire
    Alors sa demande est refusée car elle doit se connecter à la page web
    Et Inès ne voit aucune demande

  Plan du Scénario: Ni un jeton personnel, ni un agent, ni un compte de service ne répond, même avec les droits d'une administratrice
    Étant donné la demande de Claire en attente pour paiements
    Quand Inès tente de <répondre> avec un jeton personnel
    Alors la réponse est refusée car il faut se connecter à la page web
    Quand Inès tente de <répondre> par un agent
    Alors la réponse est refusée car il faut se connecter à la page web
    Quand un compte de service des administrateurs de l'instance tente de <répondre>
    Alors la réponse est refusée car aucune adresse vérifiée ne dit qui répond
    Et Claire lit « Demande en attente » pour paiements
    Et Claire n'a aucun rôle dans paiements

    Exemples:
      | répondre   |
      | l'accepter |
      | la refuser |
