# language: fr
@trusted-pipelines
Fonctionnalité: Autoriser et révoquer les pipelines de confiance qui lisent le contrat d'une API
  Qui gère une API autorise le pipeline GitHub d'un dépôt de son équipe à lire le contrat de cette API, et d'elle seule, puis le révoque.
  Le pipeline présente le jeton que sa forge signe : aucun secret n'est créé. Les dépôts SDK donnés à Foundry sont déjà dans la liste.
  acme-payments appartient à payments-team, order-api à checkout-team. Thomas administre l'instance, Inès gère acme-payments, Karim la lit
  sans la gérer, Olga est de checkout-team. payments-team/acme-payments-docs est lié à payments-team, checkout-team/order-web à checkout-team.

  # AC-01
  Scénario: Un dépôt SDK donné à Foundry est déjà dans la liste
    Étant donné payments-team/acme-payments-sdk-dotnet donné par Thomas le 2026-12-20 comme dépôt SDK d'acme-payments
    Quand Thomas ouvre « Pipelines de confiance » dans l'Administration
    Alors il lit « GitHub · payments-team/acme-payments-sdk-dotnet · peut lire acme-payments · ajouté par Thomas · dépôt SDK »

  Scénario: Un dépôt SDK donné avant que Foundry note par qui est dans la liste, sans nom
    Étant donné payments-team/acme-payments-sdk-dotnet donné comme dépôt SDK d'acme-payments sans que son auteur soit noté
    Quand Thomas ouvre « Pipelines de confiance » dans l'Administration
    Alors il lit « GitHub · payments-team/acme-payments-sdk-dotnet · peut lire acme-payments · ajouté par ? · dépôt SDK »

  Scénario: L'Administration montre les pipelines de toutes les API, par API puis par dépôt
    Étant donné payments-team/acme-payments-sdk-dotnet donné par Thomas le 2026-12-20 comme dépôt SDK d'acme-payments
    Et checkout-team/order-web autorisé par Thomas pour order-api
    Et payments-team/acme-payments-docs autorisé par Inès pour acme-payments
    Et payments-team/acme-payments-sdk-dotnet autorisé par Inès pour acme-payments
    Quand Thomas ouvre « Pipelines de confiance » dans l'Administration
    Alors il lit dans l'ordre « acme-payments payments-team/acme-payments-docs, acme-payments payments-team/acme-payments-sdk-dotnet, order-api checkout-team/order-web »
    Et l'écran lui offre d'ajouter et de révoquer

  Plan du scénario: Seul un administrateur de l'instance connecté à la page web lit la liste de toutes les API
    Quand <qui> tente d'ouvrir « Pipelines de confiance » dans l'Administration
    Alors c'est refusé : <refus>

    Exemples:
      | qui                         | refus                       |
      | Inès                        | administrateur requis       |
      | Thomas, hors de la page web | connexion à la page requise |

  # AC-02
  Scénario: Qui gère l'API autorise un pipeline, pour cette API seulement
    Quand Inès ajoute payments-team/acme-payments-docs pour acme-payments le 2026-12-26
    Alors le pipeline de payments-team/acme-payments-docs obtient le contrat d'acme-payments
    Et sa demande du contrat d'order-api est refusée
    Et le journal affiche « Inès · 2026-12-26 · payments-team/acme-payments-docs autorisé pour acme-payments »
    Et Karim lit sur la page d'acme-payments « GitHub · payments-team/acme-payments-docs · peut lire acme-payments · ajouté par Inès »

  Scénario: L'administrateur de l'instance autorise un pipeline de l'équipe propriétaire
    Quand Thomas ajoute payments-team/acme-payments-docs pour acme-payments le 2026-12-26
    Alors le pipeline de payments-team/acme-payments-docs obtient le contrat d'acme-payments

  Plan du scénario: Un pipeline autorisé pour une API ne lit pas une autre API de la même équipe
    Étant donné payments-team/acme-payments-docs autorisé par Inès pour acme-payments
    Quand le pipeline de payments-team/acme-payments-docs demande le contrat de <api>
    Alors c'est refusé : pipeline sans confiance pour <api>

    Exemples:
      | api         |
      | acme-ledger |
      | inconnue    |

  Plan du scénario: Seuls les déclenchements de la branche par défaut que son équipe maîtrise sont admis
    Étant donné payments-team/acme-payments-docs autorisé par Inès pour acme-payments
    Quand son pipeline, lancé par <événement> sur <référence>, demande le contrat d'acme-payments
    Alors <réponse>

    Exemples:
      | événement           | référence          | réponse                                             |
      | push                | refs/heads/main    | il l'obtient                                        |
      | schedule            | refs/heads/main    | il l'obtient                                        |
      | workflow_dispatch   | refs/heads/main    | il l'obtient                                        |
      | repository_dispatch | refs/heads/main    | il l'obtient                                        |
      | push                | refs/heads/feature | c'est refusé : pipeline sans confiance pour acme-payments |
      | push                | refs/tags/main     | c'est refusé : pipeline sans confiance pour acme-payments |
      | push                | main               | c'est refusé : pipeline sans confiance pour acme-payments |
      | pull_request        | refs/pull/7/merge  | c'est refusé : pipeline sans confiance pour acme-payments |
      | pull_request_target | refs/heads/main    | c'est refusé : pipeline sans confiance pour acme-payments |
      | workflow_run        | refs/heads/main    | c'est refusé : pipeline sans confiance pour acme-payments |
      | issue_comment       | refs/heads/main    | c'est refusé : pipeline sans confiance pour acme-payments |

  Plan du scénario: L'identifiant du dépôt décide, jamais son nom
    Étant donné payments-team/acme-payments-docs autorisé par Inès pour acme-payments
    Mais <événement>
    Quand son pipeline demande le contrat d'acme-payments
    Alors <réponse>

    Exemples:
      | événement                                                              | réponse                                             |
      | le dépôt a été renommé payments-team/docs                              | il l'obtient                                        |
      | le dépôt vient d'être renommé payments-team/docs, et le jeton porte encore l'ancien nom | il l'obtient                       |
      | le dépôt a été renommé payments-team/docs, lié à checkout-team, sans que l'ancien nom soit délié | c'est refusé : pipeline sans confiance pour acme-payments |
      | le dépôt a été supprimé, puis recréé sous le même nom                  | c'est refusé : pipeline sans confiance pour acme-payments |
      | le dépôt a été transféré au compte other-org                           | c'est refusé : pipeline sans confiance pour acme-payments |
      | le pipeline est celui d'un fork                                        | c'est refusé : pipeline sans confiance pour acme-payments |
      | un autre dépôt a pris le nom que porte le jeton                        | c'est refusé : pipeline sans confiance pour acme-payments |
      | la branche par défaut est devenue trunk                                | c'est refusé : pipeline sans confiance pour acme-payments |
      | Foundry ne lit plus le dépôt                                           | c'est refusé : pipeline sans confiance pour acme-payments |
      | le jeton ne nomme aucun dépôt                                          | c'est refusé : pipeline sans confiance pour acme-payments |
      | GitHub ne répond pas                                                   | c'est refusé : GitHub injoignable                   |

  Scénario: Un pipeline que personne n'a autorisé ne fait rien demander à GitHub
    Quand le pipeline de payments-team/acme-payments-docs demande le contrat d'acme-payments
    Alors c'est refusé : pipeline sans confiance pour acme-payments
    Et GitHub n'a pas été interrogé

  Plan du scénario: Un lancement qu'aucune branche ne rendrait sûr ne fait rien demander à GitHub
    Étant donné payments-team/acme-payments-docs autorisé, GitHub n'ayant pas été interrogé depuis
    Quand son pipeline, lancé par <événement> sur <référence>, demande le contrat d'acme-payments
    Alors c'est refusé : pipeline sans confiance pour acme-payments
    Et GitHub n'a pas été interrogé

    Exemples:
      | événement           | référence       |
      | pull_request_target | refs/heads/main |
      | push                | refs/tags/main  |

  # AC-02 : ce que devient une autorisation
  Plan du scénario: Une autorisation ne vaut que tant que l'API et le dépôt sont à l'équipe qui l'a donnée
    Étant donné payments-team/acme-payments-docs autorisé par Inès pour acme-payments
    Mais <événement>
    Quand son pipeline demande le contrat d'acme-payments
    Alors <réponse>
    Et la liste de l'Administration montre l'autorisation <état>

    Exemples:
      | événement                                               | réponse                                             | état      |
      | acme-payments devient privée à payments-team            | il l'obtient                                        | cachée    |
      | acme-payments passe à checkout-team                     | c'est refusé : pipeline sans confiance pour acme-payments | suspendue |
      | acme-payments passe à checkout-team, à qui le dépôt est aussi lié | c'est refusé : pipeline sans confiance pour acme-payments | suspendue |
      | acme-payments n'a plus de propriétaire                  | c'est refusé : pipeline sans confiance pour acme-payments | suspendue |
      | le dépôt n'est plus lié à payments-team                 | c'est refusé : pipeline sans confiance pour acme-payments | suspendue |
      | le dépôt est lié à checkout-team au lieu de payments-team | c'est refusé : pipeline sans confiance pour acme-payments | suspendue |

  Scénario: Sans contrat en vigueur, le pipeline autorisé apprend pourquoi
    Étant donné payments-team/acme-payments-docs autorisé par Inès pour acme-payments
    Mais acme-payments n'a pas de contrat en vigueur
    Quand son pipeline demande le contrat d'acme-payments
    Alors c'est refusé : aucun contrat en vigueur pour acme-payments

  # AC-03
  Scénario: Qui peut seulement lire l'API voit la liste sans la changer
    Étant donné payments-team/acme-payments-sdk-dotnet donné par Thomas le 2026-12-20 comme dépôt SDK d'acme-payments
    Et checkout-team/order-web autorisé par Thomas pour order-api
    Quand Karim ouvre « Pipelines de confiance » sur la page d'acme-payments
    Alors il lit « GitHub · payments-team/acme-payments-sdk-dotnet · peut lire acme-payments · ajouté par Thomas · dépôt SDK »
    Et l'écran ne lui offre ni « Ajouter » ni « Révoquer »

  Plan du scénario: Qui gère l'API se voit offrir d'ajouter et de révoquer
    Quand <qui> ouvre « Pipelines de confiance » sur la page d'acme-payments
    Alors l'écran lui <offre> d'ajouter et de révoquer

    Exemples:
      | qui                         | offre       |
      | Inès                        | offre       |
      | Thomas                      | offre       |
      | Inès, hors de la page web   | n'offre pas |
      | un agent d'Inès             | n'offre pas |

  Plan du scénario: Qui ne lit pas l'API dans son équipe ne voit rien de ses pipelines
    Étant donné payments-team/acme-payments-docs autorisé par Inès pour acme-payments
    Quand Olga ouvre « Pipelines de confiance » sur la page de <api>
    Alors l'écran ne lui montre rien

    Exemples:
      | api           |
      | acme-payments |
      | inconnue      |

  Scénario: Un partenaire ne lit pas la liste
    Quand un partenaire tente d'ouvrir « Pipelines de confiance » sur la page d'acme-payments
    Alors c'est refusé : réservé aux personnes de l'entreprise

  Plan du scénario: Qui ne gère pas l'API, ou n'est pas connecté à la page web, n'autorise ni ne révoque
    Étant donné payments-team/acme-payments-sdk-dotnet donné par Thomas le 2026-12-20 comme dépôt SDK d'acme-payments
    Quand <qui> tente d'ajouter payments-team/acme-payments-docs pour acme-payments
    Alors c'est refusé : <refus>
    Et GitHub n'a pas été interrogé
    Quand <qui> tente de révoquer payments-team/acme-payments-sdk-dotnet pour acme-payments
    Alors c'est refusé : <refus>
    Et rien n'est enregistré

    Exemples:
      | qui                                    | refus                                                  |
      | Karim                                  | gérer les API de payments-team, à demander à l'administrateur |
      | Olga                                   | réservé à l'équipe d'acme-payments et aux administrateurs |
      | un partenaire                          | réservé aux personnes de l'entreprise                  |
      | un agent d'Inès                        | connexion à la page requise                            |
      | un agent de Thomas                     | connexion à la page requise                            |
      | Inès, avec un jeton personnel          | connexion à la page requise                            |
      | Inès, hors de la page web              | connexion à la page requise                            |
      | un pipeline                            | connexion à la page requise                            |

  # AC-04
  Scénario: Un dépôt qui n'est pas lié à l'équipe propriétaire de l'API est refusé
    Quand Inès tente d'ajouter checkout-team/order-web pour acme-payments
    Alors c'est refusé : checkout-team/order-web n'est pas lié à l'équipe propriétaire
    Et rien n'est enregistré
    Et GitHub n'a pas été interrogé

  Plan du scénario: Le refus d'un dépôt ne dit ni s'il existe, ni si l'API existe
    Étant donné acme-secrets, privée à checkout-team
    Quand <qui> tente d'ajouter <dépôt> pour <api>
    Alors c'est refusé : <refus>
    Et rien n'est enregistré

    Exemples:
      | qui    | dépôt                    | api           | refus                                                             |
      | Inès   | nobody/nothing           | acme-payments | nobody/nothing n'est pas lié à l'équipe propriétaire              |
      | Thomas | checkout-team/order-web  | acme-payments | checkout-team/order-web n'est pas lié à l'équipe propriétaire     |
      | Thomas | checkout-team/order-web  | inconnue      | checkout-team/order-web n'est pas lié à l'équipe propriétaire     |
      | Thomas | checkout-team/order-web  | acme-secrets  | checkout-team/order-web n'est pas lié à l'équipe propriétaire     |
      | Inès   | checkout-team/order-web  | order-api     | réservé à l'équipe d'order-api et aux administrateurs             |
      | Inès   | checkout-team/order-web  | inconnue      | réservé à l'équipe d'inconnue et aux administrateurs              |
      | Inès   | checkout-team/order-web  | acme-secrets  | réservé à l'équipe d'acme-secrets et aux administrateurs          |

  Scénario: Un dépôt lié à personne est refusé
    Étant donné payments-team/acme-payments-docs lié à personne
    Quand Inès tente d'ajouter payments-team/acme-payments-docs pour acme-payments
    Alors c'est refusé : payments-team/acme-payments-docs n'est pas lié à l'équipe propriétaire

  Plan du scénario: Un dépôt que Foundry ne peut pas lire est refusé
    Étant donné que <état>
    Quand Inès tente d'ajouter payments-team/acme-payments-docs pour acme-payments
    Alors c'est refusé : <refus>
    Et rien n'est enregistré

    Exemples:
      | état                         | refus                                              |
      | Foundry ne lit plus le dépôt | payments-team/acme-payments-docs illisible pour Foundry |
      | GitHub ne répond pas         | GitHub injoignable                                 |

  Scénario: Un dépôt ajouté sous son ancien nom est jugé et enregistré sous celui que GitHub lui donne
    Étant donné payments-team/acme-payments-docs renommé payments-team/docs sur GitHub, sans que rien soit lié de nouveau
    Quand Inès tente d'ajouter payments-team/acme-payments-docs pour acme-payments
    Alors c'est refusé : payments-team/docs n'est pas lié à l'équipe propriétaire
    Et rien n'est enregistré
    Étant donné payments-team/docs lié à payments-team
    Quand Inès ajoute payments-team/acme-payments-docs pour acme-payments le 2026-12-26
    Alors le journal affiche « Inès · 2026-12-26 · payments-team/docs autorisé pour acme-payments »

  Plan du scénario: Un pipeline déjà autorisé pour l'API ne l'est pas deux fois
    Étant donné payments-team/acme-payments-docs autorisé par Inès pour acme-payments
    Mais <événement>
    Quand Thomas tente d'ajouter <dépôt> pour acme-payments
    Alors c'est refusé : payments-team/acme-payments-docs est déjà autorisé
    Et le journal garde 1 décision

    Exemples:
      | événement                                             | dépôt                            |
      | rien n'a changé                                       | payments-team/acme-payments-docs |
      | le dépôt a été renommé payments-team/docs             | payments-team/docs               |
      | le dépôt a été supprimé, puis recréé sous le même nom | payments-team/acme-payments-docs |

  Scénario: Le même dépôt s'autorise pour une autre API de l'équipe
    Étant donné payments-team/acme-payments-docs autorisé par Inès pour acme-payments
    Quand Thomas ajoute payments-team/acme-payments-docs pour acme-ledger le 2026-12-26
    Alors le pipeline de payments-team/acme-payments-docs obtient le contrat d'acme-ledger
    Et le pipeline de payments-team/acme-payments-docs obtient le contrat d'acme-payments
    Et le journal affiche « Thomas · 2026-12-26 · payments-team/acme-payments-docs autorisé pour acme-ledger »

  Scénario: De deux personnes qui autorisent en même temps le même pipeline, une seule le fait
    Étant donné que Thomas ajoute payments-team/acme-payments-docs pour acme-payments pendant que Foundry interroge GitHub pour Inès
    Quand Inès tente d'ajouter payments-team/acme-payments-docs pour acme-payments
    Alors c'est refusé : payments-team/acme-payments-docs est déjà autorisé
    Et le journal garde 1 décision

  # AC-05
  Scénario: Une révocation s'applique à l'appel suivant
    Étant donné payments-team/acme-payments-docs autorisé par Inès pour acme-payments
    Et le pipeline de payments-team/acme-payments-docs obtient le contrat d'acme-payments
    Quand Inès révoque payments-team/acme-payments-docs pour acme-payments le 2027-01-15
    Et le pipeline de payments-team/acme-payments-docs demande le contrat d'acme-payments
    Alors c'est refusé : pipeline sans confiance pour acme-payments
    Et le journal affiche « Inès · 2027-01-15 · payments-team/acme-payments-docs révoqué pour acme-payments »
    Et la page d'acme-payments ne montre aucun pipeline

  Scénario: Une révocation pour une API laisse le pipeline lire l'autre
    Étant donné payments-team/acme-payments-docs autorisé par Inès pour acme-payments
    Et payments-team/acme-payments-docs autorisé par Thomas pour acme-ledger
    Quand Inès révoque payments-team/acme-payments-docs pour acme-payments le 2027-01-15
    Alors le pipeline de payments-team/acme-payments-docs obtient le contrat d'acme-ledger

  Scénario: Un pipeline révoqué s'autorise de nouveau
    Étant donné payments-team/acme-payments-docs autorisé puis révoqué par Inès pour acme-payments
    Quand Inès ajoute payments-team/acme-payments-docs pour acme-payments le 2027-01-16
    Alors le pipeline de payments-team/acme-payments-docs obtient le contrat d'acme-payments
    Et le journal garde 3 décisions

  Scénario: La nouvelle équipe propriétaire révoque ce que l'ancienne a autorisé
    Étant donné payments-team/acme-payments-docs autorisé par Inès pour acme-payments
    Mais acme-payments passe à checkout-team
    Quand Inès tente de révoquer payments-team/acme-payments-docs pour acme-payments
    Alors c'est refusé : réservé à l'équipe d'acme-payments et aux administrateurs
    Quand Olga, qui gère acme-payments, révoque payments-team/acme-payments-docs pour acme-payments
    Alors la page d'acme-payments ne montre aucun pipeline à Olga, qui gère acme-payments

  Plan du scénario: Un pipeline qui n'est pas dans la liste ne se révoque pas
    Étant donné payments-team/acme-payments-docs autorisé puis révoqué par Inès pour acme-payments
    Et acme-secrets, privée à checkout-team
    Et checkout-team/order-web autorisé pour acme-secrets
    Quand Thomas tente de révoquer <dépôt> pour <api>
    Alors c'est refusé : pipeline non autorisé

    Exemples:
      | dépôt                            | api           |
      | payments-team/acme-payments-docs | acme-payments |
      | checkout-team/order-web          | acme-payments |
      | checkout-team/order-web          | inconnue      |
      | checkout-team/order-web          | acme-secrets  |

  Scénario: L'administrateur ne lit pas les pipelines d'une API privée à d'autres équipes
    Étant donné acme-secrets, privée à checkout-team
    Et checkout-team/order-web autorisé pour acme-secrets
    Quand Thomas ouvre « Pipelines de confiance » dans l'Administration
    Alors l'écran ne lui montre aucun pipeline ni aucune décision
    Quand Thomas ouvre « Pipelines de confiance » sur la page d'acme-secrets
    Alors l'écran ne lui montre aucun pipeline ni aucune décision

  # Les dépôts SDK
  Scénario: Le pipeline d'un dépôt SDK se révoque, puis s'autorise de nouveau
    Étant donné payments-team/acme-payments-sdk-dotnet donné par Thomas le 2026-12-20 comme dépôt SDK d'acme-payments
    Quand Inès révoque payments-team/acme-payments-sdk-dotnet pour acme-payments le 2027-01-15
    Alors la page d'acme-payments ne montre aucun pipeline
    Et la CI du dépôt SDK est révoquée
    Quand Inès ajoute payments-team/acme-payments-sdk-dotnet pour acme-payments le 2027-01-16
    Alors la CI du dépôt SDK n'est pas révoquée
    Et Karim lit sur la page d'acme-payments « GitHub · payments-team/acme-payments-sdk-dotnet · peut lire acme-payments · ajouté par Inès · dépôt SDK »

  Scénario: Un dépôt SDK autorisé de nouveau, puis détaché de son équipe, n'est pas suspendu
    Étant donné payments-team/acme-payments-sdk-dotnet donné par Thomas le 2026-12-20 comme dépôt SDK d'acme-payments
    Et payments-team/acme-payments-sdk-dotnet autorisé par Inès pour acme-payments
    Mais payments-team/acme-payments-sdk-dotnet lié à personne
    Quand Thomas ouvre « Pipelines de confiance » dans l'Administration
    Alors il lit « GitHub · payments-team/acme-payments-sdk-dotnet · peut lire acme-payments · ajouté par Inès · dépôt SDK »

  Plan du scénario: Un dépôt donné comme dépôt SDK après une révocation est de confiance
    Étant donné payments-team/acme-payments-docs autorisé puis révoqué par Inès pour acme-payments
    Quand payments-team/acme-payments-docs est donné comme dépôt SDK d'acme-payments <quand>
    Alors la CI du dépôt SDK <révoquée>

    Exemples:
      | quand                       | révoquée           |
      | une heure après             | n'est pas révoquée |
      | au même instant             | est révoquée       |
      | sans que sa date soit notée | est révoquée       |

  Scénario: Une révocation datée d'avant le don par une horloge en retard compte quand même
    Étant donné payments-team/acme-payments-sdk-dotnet donné par Thomas le 2026-12-20 comme dépôt SDK d'acme-payments
    Quand Inès révoque payments-team/acme-payments-sdk-dotnet pour acme-payments sur un réplica dont l'horloge retarde d'un an
    Alors la CI du dépôt SDK est révoquée

  # Le journal illisible
  Plan du scénario: Un journal illisible n'autorise personne
    Étant donné payments-team/acme-payments-docs autorisé par Inès pour acme-payments
    Mais le journal ne se lit plus
    Quand <qui> tente <quoi>
    Alors c'est refusé : journal illisible

    Exemples:
      | qui         | quoi                                                               |
      | Thomas      | d'ouvrir « Pipelines de confiance » dans l'Administration          |
      | Inès        | de révoquer payments-team/acme-payments-docs pour acme-payments    |
      | un pipeline | de lire le contrat d'acme-payments                                 |
