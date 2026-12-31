# language: fr
@space-creation
Fonctionnalité: Créer l'espace d'une équipe et le renommer
  L'administratrice de l'instance crée un espace sans dépendre du nom de ses groupes chez le fournisseur d'identité.
  L'identifiant ne change jamais, le nom affiché se change, chaque décision est tracée.

  Scénario: AC-01 Un espace créé s'ouvre au groupe nommé
    Étant donné que Nadia a créé l'espace paiements, affiché « Équipe Paiements », le 2026-12-25
    Et que Nadia a nommé le groupe GRP-SEC-PAY-0042 Contributeur de paiements
    Quand Claire, du groupe GRP-SEC-PAY-0042, ouvre Foundry
    Alors ses espaces sont « Équipe Paiements · paiements »
    Et elle est Contributrice de paiements
    Et le journal des espaces affiche « Nadia · 2026-12-25 · paiements créé : Équipe Paiements »

  Scénario: AC-02 Le nom affiché change, l'identifiant reste
    Étant donné que Nadia a créé l'espace paiements, affiché « Équipe Paiements », le 2026-12-25
    Et api-paiement, API de paiements
    Quand Nadia renomme paiements en « Paiements Europe » le 2026-12-26
    Alors la liste des espaces montre « Paiements Europe · paiements »
    Et api-paiement appartient toujours à paiements
    Et le journal des espaces affiche « Nadia · 2026-12-26 · paiements : Équipe Paiements → Paiements Europe »

  Scénario: AC-03 Un identifiant déjà pris est refusé
    Étant donné que Nadia a créé l'espace paiements, affiché « Équipe Paiements », le 2026-12-25
    Et que Nadia a nommé le groupe GRP-SEC-PAY-0042 Contributeur de paiements
    Quand Nadia tente de créer l'espace paiements, affiché « Autre équipe », le 2026-12-26
    Alors elle lit « Cet identifiant est déjà pris »
    Et la liste des espaces montre « Équipe Paiements · paiements »
    Et GRP-SEC-PAY-0042 est toujours Contributeur de paiements

  Plan du Scénario: AC-03 Un espace que personne n'a créé tient aussi son identifiant
    Étant donné l'espace checkout, né <de>
    Quand Nadia tente de créer l'espace checkout, affiché « Autre équipe », le 2026-12-26
    Alors elle lit « Cet identifiant est déjà pris »
    Et la liste des espaces montre « checkout »

    Exemples:
      | de                                 |
      | d'un rôle donné à un groupe        |
      | d'un droit donné sur une API       |
      | d'un dépôt lié dans les réglages   |
      | de son dossier                     |
      | des propositions de son groupe     |
      | des exemples livrés de son groupe  |
      | des audits de ses contrats         |
      | d'un groupe de Nadia               |
      | du nom que Nadia lui a donné       |

  Scénario: Une étape que cette version ne connaît pas tient l'identifiant et laisse lire les autres espaces
    Étant donné que Nadia a créé l'espace paiements, affiché « Équipe Paiements », le 2026-12-25
    Et une version suivante qui a archivé l'espace livraison
    Quand Karim, du groupe checkout, ouvre Foundry
    Alors ses espaces sont « checkout »
    Quand Nadia tente de créer l'espace livraison, affiché « Livraison », le 2026-12-26
    Alors elle lit « Cet identifiant est déjà pris »
    Et la liste des espaces montre « livraison, Équipe Paiements · paiements »

  Scénario: Une ligne abîmée du journal n'arrête personne, et Foundry ne crée plus rien tant qu'elle n'est pas réparée
    Étant donné que Nadia a créé l'espace paiements, affiché « Équipe Paiements », le 2026-12-25
    Et une ligne du journal des espaces que rien ne permet de lire
    Quand Karim, du groupe checkout, ouvre Foundry
    Alors ses espaces sont « checkout »
    Et la liste des espaces montre « Équipe Paiements · paiements »
    Quand Nadia tente de créer l'espace livraison, affiché « Livraison », le 2026-12-26
    Alors elle lit « Foundry ne crée plus d'espace : une ligne du journal des espaces ne se lit plus et pourrait tenir cet identifiant. Un opérateur doit la réparer »
    Quand Nadia renomme paiements en « Paiements Europe » le 2026-12-26
    Alors la liste des espaces montre « Paiements Europe · paiements »

  Scénario: Une source illisible laisse lire les autres espaces, et aucun identifiant n'est donné sans elle
    Étant donné que Nadia a créé l'espace paiements, affiché « Équipe Paiements », le 2026-12-25
    Et des dossiers d'équipe que Foundry ne peut plus lire
    Alors la liste des espaces montre « Équipe Paiements · paiements »
    Et l'exploitant lit pourquoi des espaces manquent
    Quand Nadia tente de créer l'espace livraison, affiché « Livraison », le 2026-12-26
    Alors la création échoue faute de tout lire
    Et la liste des espaces montre « Équipe Paiements · paiements »

  Plan du Scénario: AC-04 Seul un administrateur de l'instance crée ou renomme un espace, quoi que l'on tente
    Étant donné que Nadia a créé l'espace paiements, affiché « Équipe Paiements », le 2026-12-25
    Quand Karim, du groupe checkout, tente de <tentative>
    Alors il est refusé car il n'administre pas l'instance
    Et la liste des espaces montre « Équipe Paiements · paiements »

    Exemples:
      | tentative                                    |
      | créer l'espace livraison, affiché « Livraison » |
      | créer l'espace paiements, affiché « Livraison » |
      | créer l'espace foundry-admins, affiché « Livraison » |
      | créer l'espace Livraison !, affiché « Livraison » |
      | renommer paiements en « Livraison »          |
      | renommer checkout en « Livraison »           |
      | renommer inconnu en « Livraison »            |

  Scénario: AC-05 Un espace déjà en service ne change pas
    Étant donné que personne n'a rien décidé sur l'espace checkout
    Quand Karim, du groupe checkout, ouvre Foundry
    Alors ses espaces sont « checkout »
    Et il est Contributeur de checkout

  Scénario: Un espace né d'un groupe reçoit un nom et garde son rôle
    Étant donné l'espace checkout, né de son dossier
    Quand Nadia renomme checkout en « Paiement en ligne » le 2026-12-26
    Et Karim, du groupe checkout, ouvre Foundry
    Alors ses espaces sont « Paiement en ligne · checkout »
    Et il est Contributeur de checkout
    Et le journal des espaces affiche « Nadia · 2026-12-26 · checkout : aucun → Paiement en ligne »

  Scénario: Un espace créé où personne n'est encore nommé n'est vu que des administrateurs
    Étant donné que Nadia a créé l'espace paiements, affiché « Équipe Paiements », le 2026-12-25
    Quand Claire, du groupe GRP-SEC-PAY-0042, ouvre Foundry
    Alors elle n'a aucun espace
    Et la liste des espaces montre « Équipe Paiements · paiements »

  Scénario: Un membre lit les noms de ses espaces, ni les autres ni le journal
    Étant donné que Nadia a créé l'espace paiements, affiché « Équipe Paiements », le 2026-12-25
    Et l'espace checkout, né de son dossier
    Quand Karim, du groupe checkout, ouvre la liste des espaces
    Alors il lit « checkout », sans journal, et ne peut rien créer

  Scénario: Le même nom donné de nouveau n'ajoute rien au journal
    Étant donné que Nadia a créé l'espace paiements, affiché « Équipe Paiements », le 2026-12-25
    Quand Nadia renomme paiements en «  Équipe Paiements  » le 2026-12-26
    Alors le journal des espaces affiche « Nadia · 2026-12-25 · paiements créé : Équipe Paiements »

  Scénario: Deux espaces peuvent porter le même nom, leur identifiant les distingue
    Étant donné que Nadia a créé l'espace paiements, affiché « Paiements », le 2026-12-25
    Quand Nadia tente de créer l'espace paiements-us, affiché « Paiements », le 2026-12-26
    Alors la liste des espaces montre « Paiements · paiements, Paiements · paiements-us »

  Plan du Scénario: Un identifiant ou un nom que Foundry ne peut pas garder est refusé
    Quand Nadia tente de créer l'espace <identifiant>, affiché « <nom> », le 2026-12-26
    Alors elle lit « <refus> »
    Et la liste des espaces est vide

    Exemples:
      | identifiant    | nom              | refus                                                                                                               |
      | Paiements      | Équipe Paiements | L'identifiant s'écrit en minuscules, chiffres et tirets, commence par une lettre ou un chiffre et compte 63 caractères au plus |
      | paiements/eu   | Équipe Paiements | L'identifiant s'écrit en minuscules, chiffres et tirets, commence par une lettre ou un chiffre et compte 63 caractères au plus |
      | paiements      | !!!              | Le nom contient au moins une lettre ou un chiffre, 100 caractères au plus et aucun caractère invisible |
      | foundry-admins | Équipe Paiements | foundry-admins est réservé : c'est le groupe des administrateurs de l'instance |

  Scénario: Un espace inconnu ne se renomme pas
    Quand Nadia tente de renommer livraison en « Livraison » le 2026-12-26
    Alors elle lit « Foundry ne connaît aucun espace livraison »
    Et la liste des espaces est vide

  Scénario: Un espace inconnu ne reçoit ni rôle, ni droit, ni jeton
    Quand Nadia demande quelque chose dans l'espace livraison
    Alors elle lit « Foundry ne connaît aucun espace livraison »

  Scénario: Ce que Nadia demande dans un espace connu continue
    Étant donné que Nadia a créé l'espace paiements, affiché « Équipe Paiements », le 2026-12-25
    Quand Nadia demande quelque chose dans l'espace paiements
    Alors elle lit « (aucun refus) »

  Scénario: Un membre d'un espace que Foundry n'a pas encore vu y demande ce qu'il veut
    Quand Karim, du groupe checkout, demande quelque chose dans l'espace checkout
    Alors elle lit « (aucun refus) »

  Scénario: Un membre agit dans son espace même quand Foundry ne peut plus lire tous les espaces
    Étant donné des dossiers d'équipe que Foundry ne peut plus lire
    Quand Karim, du groupe checkout, demande quelque chose dans l'espace checkout
    Alors elle lit « (aucun refus) »

  Plan du Scénario: Une personne étrangère à un espace n'apprend pas s'il existe
    Étant donné que Nadia a créé l'espace paiements, affiché « Équipe Paiements », le 2026-12-25
    Quand Karim, du groupe checkout, demande quelque chose dans l'espace <espace>
    Alors il est refusé car il n'est pas membre de l'espace

    Exemples:
      | espace    |
      | paiements |
      | livraison |
