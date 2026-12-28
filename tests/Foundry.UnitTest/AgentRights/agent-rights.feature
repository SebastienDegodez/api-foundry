# language: fr
@agent-rights
Fonctionnalité: Un agent n'hérite pas des droits d'administration de la personne
  Un agent agit au nom de la personne qui l'a connecté, pour un espace. Administrer est un droit qu'on lui donne exprès, jamais un effet
  de bord : ce que la personne administre reste à elle seule.
  Nadia administre l'instance. Inès administre l'espace payments-team. Karim est contributeur de payments-team, où on lui a confié la
  gestion de l'API cart-api.

  # AC-01
  Plan du scénario: L'agent d'un administrateur n'administre pas l'instance
    Étant donné Nadia, administratrice de l'instance par son <moyen>
    Alors elle administre l'instance
    Et son agent n'administre pas l'instance

    Exemples:
      | moyen  |
      | groupe |
      | e-mail |

  # AC-02
  Scénario: L'agent d'Inès n'administre pas son espace
    Étant donné Inès, administratrice de l'espace payments-team
    Alors elle administre les espaces « payments-team »
    Et son agent n'administre aucun espace

  # AC-03
  Plan du scénario: Un agent ne gère pas une API
    Étant donné <personne>
    Alors elle gère l'API cart-api pour les espaces « payments-team »
    Et son agent ne gère l'API cart-api pour aucun espace

    Exemples:
      | personne                                      |
      | Inès, administratrice de l'espace payments-team |
      | Karim, à qui on a confié la gestion de cart-api |

  # AC-04
  Plan du scénario: L'agent garde ce que fait un contributeur
    Étant donné <personne>
    Alors son agent lit et change l'espace payments-team, et l'API cart-api
    Et son agent est autorisé pour l'espace payments-team

    Exemples:
      | personne                                      |
      | Inès, administratrice de l'espace payments-team |
      | Karim, à qui on a confié la gestion de cart-api |

  Plan du scénario: Un agent dont l'espace est mal écrit reste un agent
    Étant donné <personne>
    Et un agent autorisé pour « Pas Un Espace »
    Alors son agent <refus>

    Exemples:
      | personne                                          | refus                                      |
      | Nadia, administratrice de l'instance par son groupe | n'administre pas l'instance                |
      | Inès, administratrice de l'espace payments-team   | n'administre aucun espace                  |
      | Karim, à qui on a confié la gestion de cart-api   | ne gère l'API cart-api pour aucun espace   |
