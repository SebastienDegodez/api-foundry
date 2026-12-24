# language: fr
@api-rights
Fonctionnalité: Confier une seule API à une personne
  Un rôle vaut pour tout l'espace. Une exception ajoute un droit sur une seule API, toutes versions comprises,
  et n'en retire jamais. Foundry dit d'où vient chaque droit.

  Contexte:
    Étant donné acme-payments et acme-refunds, API de payments-team, et acme-orders, API de checkout-team
    Et que karim@acme.example est Lecteur de payments-team

  Scénario: AC-01 L'exception vaut pour son API
    Étant donné que Thomas a donné « API : Gérer » sur acme-payments à karim@acme.example le 2026-12-23
    Quand karim@acme.example rend acme-payments privée
    Alors acme-payments est privée par décision de karim@acme.example

  Scénario: AC-02 Elle ne vaut pour aucune autre API
    Étant donné que Thomas a donné « API : Gérer » sur acme-payments à karim@acme.example le 2026-12-23
    Quand karim@acme.example tente de rendre acme-refunds privée
    Alors la demande est refusée car « API : Gérer » lui manque dans payments-team
    Et karim@acme.example ne peut toujours pas changer l'espace payments-team

  Scénario: AC-03 Foundry dit d'où vient un droit
    Étant donné que Thomas a donné « API : Gérer » sur acme-payments à karim@acme.example le 2026-12-23
    Quand Thomas demande pourquoi chacun a son droit sur acme-payments
    Alors les droits affichés sont
      | qui                | rôle         | droit    | pourquoi                          |
      | payments-team      | Contributeur | Modifier | son rôle dans l'espace            |
      | karim@acme.example | Lecteur      | Gérer    | exception de Thomas le 2026-12-23 |
    Quand Thomas demande pourquoi chacun a son droit sur acme-refunds
    Alors les droits affichés sont
      | qui                | rôle         | droit    | pourquoi               |
      | payments-team      | Contributeur | Modifier | son rôle dans l'espace |
      | karim@acme.example | Lecteur      | Lire     | son rôle dans l'espace |

  Scénario: Un Lecteur travaille sur la seule API qu'on lui confie
    Étant donné une proposition d'exemples d'acme-payments et une d'acme-refunds à relire
    Et que Thomas a donné « API : Modifier » sur acme-payments à karim@acme.example le 2026-12-23
    Quand karim@acme.example accepte l'exemple proposé pour acme-payments
    Alors l'exemple d'acme-payments est accepté
    Quand karim@acme.example tente d'accepter l'exemple proposé pour acme-refunds
    Alors la demande est refusée car il ne fait que lire acme-refunds
    Et l'exemple d'acme-refunds reste à relire
    Et karim@acme.example ne peut toujours pas changer l'espace payments-team

  Scénario: Modifier une API n'est pas la gérer, et la gérer permet de la modifier
    Étant donné une proposition d'exemples d'acme-payments et une d'acme-refunds à relire
    Et que Thomas a donné « API : Modifier » sur acme-payments à karim@acme.example le 2026-12-22
    Quand karim@acme.example tente de rendre acme-payments privée
    Alors la demande est refusée car « API : Gérer » lui manque dans payments-team
    Étant donné que Thomas a donné « API : Gérer » sur acme-payments à karim@acme.example le 2026-12-23
    Quand karim@acme.example accepte l'exemple proposé pour acme-payments
    Alors l'exemple d'acme-payments est accepté

  Scénario: Un Lecteur sait quelles API il peut modifier
    Étant donné que Thomas a donné « API : Modifier » sur acme-refunds à karim@acme.example le 2026-12-22
    Et que Thomas a donné « API : Gérer » sur acme-payments à karim@acme.example le 2026-12-23
    Et que karim@acme.example est Lecteur de checkout-team
    Quand karim@acme.example ouvre ses espaces
    Alors ses espaces sont
      | espace        | droit    | API à modifier              |
      | checkout-team | Lire     |                             |
      | payments-team | Lire     | acme-payments, acme-refunds |

  Scénario: Qui modifie tout l'espace n'a pas de liste d'API
    Étant donné que ines@acme.example est Contributeur de payments-team
    Et que Thomas a donné « API : Gérer » sur acme-payments à ines@acme.example le 2026-12-23
    Quand ines@acme.example ouvre ses espaces
    Alors ses espaces sont
      | espace        | droit    | API à modifier |
      | payments-team | Modifier |                |

  Plan du Scénario: Un Lecteur ne change quelque chose que là où une API lui est confiée
    Étant donné que karim@acme.example est Lecteur de checkout-team
    Et que Thomas a donné « API : <droit> » sur acme-payments à karim@acme.example le 2026-12-23
    Alors karim@acme.example <résultat> dans payments-team
    Et karim@acme.example ne peut rien changer dans checkout-team

    Exemples:
      | droit    | résultat                         |
      | Lire     | ne peut rien changer             |
      | Modifier | peut changer au moins une API    |
      | Gérer    | peut changer au moins une API    |

  Scénario: AC-04 Une exception retirée ne sert plus
    Étant donné que Thomas a donné « API : Gérer » sur acme-payments à karim@acme.example le 2026-12-22
    Et que Thomas a retiré l'exception de karim@acme.example sur acme-payments le 2026-12-23
    Quand karim@acme.example tente de rendre acme-payments privée
    Alors la demande est refusée car « API : Gérer » lui manque dans payments-team
    Et karim@acme.example voit toujours acme-payments
    Et aucune exception n'est affichée
    Et le journal des exceptions affiche
      | Thomas · 2026-12-23 · karim@acme.example · acme-payments : Gérer → aucun |
      | Thomas · 2026-12-22 · karim@acme.example · acme-payments : aucun → Gérer |

  Scénario: Une exception donnée à un groupe vaut pour ses membres
    Étant donné que GRP-SEC-AUDIT est Lecteur de payments-team
    Et que Thomas a donné « API : Gérer » sur acme-payments à GRP-SEC-AUDIT le 2026-12-23
    Quand GRP-SEC-AUDIT rend acme-payments privée
    Alors acme-payments est privée par décision de GRP-SEC-AUDIT

  Scénario: Une exception ne fait entrer personne dans l'espace
    Étant donné que Thomas a donné « API : Gérer » sur acme-payments à nora@acme.example le 2026-12-23
    Quand nora@acme.example tente de rendre acme-payments privée
    Alors la demande est refusée car réservée à l'équipe propriétaire
    Quand Thomas demande pourquoi chacun a son droit sur acme-payments
    Alors les droits affichés sont
      | qui                | rôle         | droit    | pourquoi                          |
      | payments-team      | Contributeur | Modifier | son rôle dans l'espace            |
      | karim@acme.example | Lecteur      | Lire     | son rôle dans l'espace            |
      | nora@acme.example  | aucun        | Gérer    | exception de Thomas le 2026-12-23 |

  Scénario: Un rôle aussi fort que l'exception l'explique seul
    Étant donné que ines@acme.example est Administrateur d'espace de payments-team
    Et que Thomas a donné « API : Gérer » sur acme-payments à ines@acme.example le 2026-12-23
    Quand Thomas demande pourquoi chacun a son droit sur acme-payments
    Alors les droits affichés sont
      | qui                | rôle                    | droit    | pourquoi               |
      | payments-team      | Contributeur            | Modifier | son rôle dans l'espace |
      | ines@acme.example  | Administrateur d'espace | Gérer    | son rôle dans l'espace |
      | karim@acme.example | Lecteur                 | Lire     | son rôle dans l'espace |

  Plan du Scénario: Une exception ne porte que sur une API de l'espace
    Quand Thomas tente de donner « API : Gérer » sur <api> à karim@acme.example
    Alors la demande est refusée car <api> n'est pas une API de payments-team

    Exemples:
      | api         |
      | acme-orders |
      | inconnue    |

  Scénario: Une API privée d'une autre équipe n'est pas révélée à l'administrateur de l'instance
    Étant donné qu'acme-refunds est privée
    Quand Thomas ouvre les exceptions de payments-team
    Alors les API proposées sont « acme-payments »
    Quand Thomas tente de donner « API : Gérer » sur acme-refunds à karim@acme.example
    Alors la demande est refusée car acme-refunds n'est pas une API de payments-team

  Scénario: Une API devenue privée n'est plus nommée à qui n'est pas de l'équipe
    Étant donné que Thomas a donné « API : Gérer » sur acme-refunds à karim@acme.example le 2026-12-22
    Et que Thomas a donné « API : Gérer » sur acme-payments à karim@acme.example le 2026-12-23
    Et qu'acme-refunds est privée
    Quand Thomas ouvre les exceptions de payments-team
    Alors les exceptions affichées sont « karim@acme.example · acme-payments : Gérer · Thomas · 2026-12-23 »
    Et le journal des exceptions affiche
      | Thomas · 2026-12-23 · karim@acme.example · acme-payments : aucun → Gérer |
    Quand Thomas, aussi membre de payments-team, ouvre les exceptions
    Alors les exceptions affichées sont « karim@acme.example · acme-payments : Gérer · Thomas · 2026-12-23, karim@acme.example · acme-refunds : Gérer · Thomas · 2026-12-22 »

  Scénario: Une exception ne suit pas l'API dans l'espace d'une autre équipe
    Étant donné que Thomas a donné « API : Gérer » sur acme-payments à karim@acme.example le 2026-12-22
    Et que karim@acme.example est Lecteur de checkout-team
    Et qu'acme-payments est passée à checkout-team
    Quand karim@acme.example tente de rendre acme-payments privée
    Alors la demande est refusée car « API : Gérer » lui manque dans checkout-team

  Scénario: Une exception se retire même si l'API a quitté l'espace
    Étant donné que Thomas a donné « API : Gérer » sur acme-payments à karim@acme.example le 2026-12-22
    Et qu'acme-payments est passée à checkout-team
    Quand karim@acme.example tente de rendre acme-payments privée
    Alors la demande est refusée car réservée à l'équipe propriétaire
    Quand Thomas retire l'exception de karim@acme.example sur acme-payments le 2026-12-23
    Alors aucune exception n'est affichée

  Scénario: Le même droit donné deux fois n'est tracé qu'une fois
    Étant donné que Thomas a donné « API : Gérer » sur acme-payments à karim@acme.example le 2026-12-22
    Et que Thomas a donné « API : Gérer » sur acme-payments à karim@acme.example le 2026-12-23
    Quand Thomas ouvre les exceptions de payments-team
    Alors le journal des exceptions affiche
      | Thomas · 2026-12-22 · karim@acme.example · acme-payments : aucun → Gérer |
    Et les exceptions affichées sont « karim@acme.example · acme-payments : Gérer · Thomas · 2026-12-22 »

  Scénario: Seul un administrateur de l'instance donne et lit les exceptions
    Quand Karim, membre de payments-team, tente de donner, de lire et d'expliquer les exceptions
    Alors les trois demandes sont refusées car réservées à un administrateur
