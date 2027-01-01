# language: fr
@closed-pull-requests
Fonctionnalité: Fermer une pull request que Foundry a ouverte
  Une pull request ouverte par Foundry se ferme là où elle a été demandée, tant qu'elle n'est pas fusionnée. Seule l'équipe
  qui l'a ouverte la ferme, avec le droit qu'il fallait pour l'ouvrir. La fermer deux fois donne la même réponse.

  @AC-02
  Scénario: Claire ferme une pull request ouverte par erreur
    Étant donné la pull request 7, ouverte par payments-team depuis une proposition de cart-api
    Quand Claire, Contributrice de payments-team, ferme la pull request 7 de payments-team
    Alors la forge ferme la pull request 7
    Et aucune fermeture n'est refusée

  @AC-02
  Scénario: La pull request de l'équipe se ferme parmi celles qu'elle a ouvertes
    Étant donné la pull request 7, ouverte par payments-team depuis une proposition de cart-api
    Et la pull request 8, ouverte par payments-team sur son dossier
    Quand Claire, Contributrice de payments-team, ferme la pull request 8 de payments-team
    Alors la forge ferme la pull request 8

  @AC-03
  Scénario: Fermer deux fois donne la même réponse
    Étant donné la pull request 7, ouverte par payments-team depuis une proposition de cart-api
    Quand Claire, Contributrice de payments-team, ferme la pull request 7 de payments-team
    Et Claire, Contributrice de payments-team, ferme la pull request 7 de payments-team
    Alors aucune fermeture n'est refusée

  @AC-02
  Scénario: Une pull request fusionnée ne se ferme plus
    Étant donné la pull request 7, ouverte par payments-team depuis une proposition de cart-api
    Et la pull request 7 fusionnée sur la forge
    Quand Claire, Contributrice de payments-team, ferme la pull request 7 de payments-team
    Alors la fermeture est refusée : la pull request 7 est fusionnée

  @AC-02
  Scénario: La pull request d'une autre équipe reste inconnue
    Étant donné la pull request 7, ouverte par payments-team depuis une proposition de cart-api
    Quand Léa, Contributrice de checkout-team, ferme la pull request 7 de checkout-team
    Alors la fermeture est refusée : checkout-team n'a pas ouvert la pull request 7
    Et la forge ne ferme rien

  @AC-02
  Scénario: Une pull request dont la forge n'a pas donné le numéro se ferme sur la forge
    Étant donné la pull request 7, ouverte par payments-team sans que la forge donne son numéro
    Quand Claire, Contributrice de payments-team, ferme la pull request 7 de payments-team
    Alors la fermeture est refusée : payments-team n'a pas ouvert la pull request 7
    Et la forge ne ferme rien

  @rights
  Scénario: Un lecteur à qui l'API est confiée ferme la pull request de cette API
    Étant donné la pull request 7, ouverte par payments-team depuis une proposition de cart-api
    Quand Karim, Lecteur à qui cart-api est confiée dans payments-team, ferme la pull request 7 de payments-team
    Alors la forge ferme la pull request 7

  @rights
  Scénario: Les réglages de l'équipe se ferment par qui les gère
    Étant donné la pull request 8, ouverte par payments-team sur ses réglages
    Quand Nadia, Administratrice de payments-team, ferme la pull request 8 de payments-team
    Alors la forge ferme la pull request 8

  @rights
  Scénario: Qui ne gère pas les réglages n'en ferme pas la pull request
    Étant donné la pull request 8, ouverte par payments-team sur ses réglages
    Quand Claire, Contributrice de payments-team, ferme la pull request 8 de payments-team
    Alors la fermeture est refusée : il manque « Contexte d'équipe : Gérer » dans payments-team
    Et la forge ne ferme rien

  @AC-02
  Scénario: Une pull request se ferme à l'adresse où elle a été demandée, pas à une autre
    Étant donné la pull request 8, ouverte par payments-team sur son dossier
    Quand Claire, Contributrice de payments-team, ferme la pull request 8 de payments-team à l'adresse des propositions
    Alors la fermeture est refusée : payments-team n'a pas ouvert la pull request 8
    Et la forge ne ferme rien

  @rights
  Scénario: L'API confiée à un lecteur ne lui donne pas le dossier de l'équipe
    Étant donné la pull request 8, ouverte par payments-team sur son dossier
    Quand Karim, Lecteur à qui cart-api est confiée dans payments-team, ferme la pull request 8 de payments-team
    Alors la fermeture est refusée : il manque « API : Modifier » dans payments-team
    Et la forge ne ferme rien

  @rights
  Plan du Scénario: Seul qui pouvait l'ouvrir la ferme
    Étant donné la pull request 7, ouverte par payments-team depuis une proposition de cart-api
    Quand <personne>, ferme la pull request <numéro> de payments-team
    Alors la fermeture est refusée : <raison>
    Et la forge ne ferme rien

    Exemples:
      | personne                                      | numéro | raison                                          |
      | Karim, Lecteur de payments-team               | 7      | il manque « API : Modifier » dans payments-team |
      | Léa, Contributrice de checkout-team           | 7      | payments-team n'est pas son espace              |
      | Léa, Contributrice de checkout-team           | 9      | payments-team n'est pas son espace              |
      | l'assistant de Claire, Agent de payments-team | 7      | une personne doit le faire                      |
