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

  Plan du scénario: Un programme qui a le jeton d'une personne n'administre pas, même si rien ne dit que c'est un agent
    Étant donné <personne>
    Et aucun client déclaré comme celui d'une page
    Quand un programme présente son jeton, du client « foundry-mcp »
    Alors ce jeton <refus>
    Et ce jeton n'est pas la personne connectée

    Exemples:
      | personne                                            | refus                                    |
      | Nadia, administratrice de l'instance par son groupe | n'administre pas l'instance              |
      | Nadia, administratrice de l'instance par son e-mail | n'administre pas l'instance              |
      | Inès, administratrice de l'espace payments-team     | n'administre aucun espace                |
      | Karim, à qui on a confié la gestion de cart-api     | ne gère l'API cart-api pour aucun espace |

  Scénario: Un programme garde ce que fait un contributeur
    Étant donné Inès, administratrice de l'espace payments-team
    Et aucun client déclaré comme celui d'une page
    Quand un programme présente son jeton, du client « foundry-mcp »
    Alors ce jeton lit et change l'espace payments-team, et l'API cart-api

  Plan du scénario: Seul le client déclaré d'une page garde l'administration de la personne
    Étant donné Nadia, administratrice de l'instance par son groupe
    Et les clients « microcks-app-js, portail » déclarés comme ceux d'une page
    Quand un programme présente son jeton, du client « <client> » nommé par « <revendication> »
    Alors ce jeton <résultat>

    Exemples:
      | client          | revendication | résultat                    |
      | microcks-app-js | azp           | administre l'instance       |
      | portail         | client_id     | administre l'instance       |
      | portail         | appid         | administre l'instance       |
      | foundry-mcp     | azp           | n'administre pas l'instance |
      | Portail         | azp           | n'administre pas l'instance |
      | portail         | autre         | n'administre pas l'instance |

  Scénario: Le premier nom du client fait foi
    Étant donné Nadia, administratrice de l'instance par son groupe
    Et les clients « portail » déclarés comme ceux d'une page
    Et un jeton qui porte aussi « client_id » à « portail »
    Quand un programme présente son jeton, du client « foundry-mcp »
    Alors ce jeton n'administre pas l'instance

  Scénario: Un agent reste un agent, même par le client d'une page
    Étant donné Nadia, administratrice de l'instance par son groupe
    Et les clients « portail » déclarés comme ceux d'une page
    Et un jeton qui porte aussi « foundry_space » à « payments-team »
    Quand un programme présente son jeton, du client « portail »
    Alors ce jeton n'administre pas l'instance

  Scénario: La marque de Foundry ne vient jamais du jeton
    Étant donné Nadia, administratrice de l'instance par son groupe
    Et les clients « portail » déclarés comme ceux d'une page
    Et un jeton qui porte aussi « Foundry_Program » à « true »
    Quand un programme présente son jeton, du client « portail »
    Alors ce jeton administre l'instance

  Scénario: Une marque écrite par le fournisseur ne retire rien à la personne connectée à la page web
    Étant donné Nadia, administratrice de l'instance par son groupe
    Et un jeton qui porte aussi « Foundry_Program » à « true »
    Quand elle se connecte à la page web
    Alors la page web administre l'instance
