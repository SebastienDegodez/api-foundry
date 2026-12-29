# language: fr
@reading-rights
Fonctionnalité: Une lecture de Test design vérifie elle-même les droits de la personne
  Le trafic d'une équipe, ses écarts, ses contrats et ses exemples restent fermés aux autres, quelle que soit la porte
  d'entrée : la lecture refuse une personne d'une autre équipe avant de lire quoi que ce soit.

  Plan du Scénario: Une personne d'une autre équipe est refusée par la lecture elle-même
    Quand Karim, de checkout-team, demande à payments-team « <lecture> »
    Alors il est refusé car il n'est pas membre de payments-team
    Et rien de payments-team n'a été lu
    Quand Inès, Lecteur de payments-team, demande à payments-team « <lecture> »
    Alors sa lecture commence

    Exemples: Les exemples et les scénarios
      | lecture                                  |
      | les algorithmes                          |
      | le contrôle d'un fichier de scénarios    |
      | les scénarios reliés au contrat          |
      | la couverture des transitions            |
      | les exemples d'un workflow Arazzo        |
      | les exemples générés par la CLI          |
      | un contrat importé à modifier            |
      | un contrat du dépôt                      |

    Exemples: Le trafic et ses écarts
      | lecture                                  |
      | les liaisons des flux                    |
      | les flux candidats                       |
      | la couverture du contrat                 |
      | les comptages du trafic                  |
      | les écarts des champs                    |
      | les suivis des écarts                    |
      | le suivi d'un écart                      |
      | le test Microcks d'un écart              |
      | les valeurs proposées aux dictionnaires  |
      | une valeur proposée aux dictionnaires    |
