# language: fr
@proposal-reading-rights
Fonctionnalité: Une lecture des propositions vérifie elle-même les droits de la personne
  Les propositions, les décisions et les pull requests d'une équipe restent fermées aux autres, quelle que soit la porte
  d'entrée : la lecture refuse une personne d'une autre équipe avant de lire quoi que ce soit.

  Scénario: Un membre lit les décisions de son espace
    Étant donné une décision de Claire dans payments-team
    Quand Claire, de payments-team, lit les décisions de payments-team
    Alors elle voit sa décision

  Scénario: Un Lecteur lit les décisions de son espace
    Étant donné une décision de Claire dans payments-team
    Quand Inès, Lecteur de payments-team, lit les décisions de payments-team
    Alors elle voit la décision de Claire

  Plan du Scénario: Une personne d'une autre équipe est refusée par la lecture elle-même
    Quand Karim, de checkout-team, demande à payments-team « <lecture> »
    Alors il est refusé car il n'est pas membre de payments-team
    Et rien de payments-team n'a été lu
    Quand Inès, Lecteur de payments-team, demande à payments-team « <lecture> »
    Alors sa lecture commence

    Exemples: Les propositions
      | lecture                                  |
      | une proposition                          |
      | le résumé des propositions ouvertes      |
      | le contrat d'une proposition             |
      | la proposition d'un retrait              |
      | le contrôle d'une valeur corrigée        |
      | la couverture des opérations             |
      | les traces des scénarios                 |
      | les notes sur les valeurs                |
      | les contrats proposés                    |
      | un contrat proposé                       |

    Exemples: Les décisions et les livraisons
      | lecture                                  |
      | les décisions                            |
      | les changements de contrat               |
      | les exemples livrés                      |
      | l'aperçu d'une livraison                 |
      | les contrôles d'une livraison            |
      | l'export d'une livraison                 |
      | l'archive des exemples                   |

    Exemples: Les pull requests
      | lecture                                  |
      | la description d'une pull request        |
      | la fusion automatique                    |
      | la pull request d'une proposition        |
      | la pull request d'une correction         |
      | la pull request d'une mise à jour        |
      | la pull request du dossier d'équipe      |

    Exemples: Les workflows et les contrats à télécharger
      | lecture                                  |
      | l'aperçu des workflows de scénarios      |
      | le fichier d'un workflow de scénario     |
      | les liens du contrat                     |
      | l'aperçu des workflows du trafic         |
      | le fichier d'un workflow du trafic       |
      | le contrat tiré du trafic                |
