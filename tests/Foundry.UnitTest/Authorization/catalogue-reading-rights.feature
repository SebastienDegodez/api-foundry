# language: fr
@reading-rights
Fonctionnalité: Une lecture du catalogue pour une équipe vérifie elle-même les droits de la personne
  Les annonces gardées pour une équipe restent fermées aux autres, quelle que soit la porte d'entrée.

  Plan du Scénario: Une personne d'une autre équipe est refusée par la lecture elle-même
    Quand Karim, de checkout-team, demande à payments-team « <lecture> »
    Alors il est refusé car il n'est pas membre de payments-team
    Et rien de payments-team n'a été lu
    Quand Inès, Lecteur de payments-team, demande à payments-team « <lecture> »
    Alors sa lecture commence

    Exemples:
      | lecture                          |
      | les annonces aux consommateurs   |
