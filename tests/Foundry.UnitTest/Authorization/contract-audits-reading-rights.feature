# language: fr
@reading-rights
Fonctionnalité: Une lecture des audits vérifie elle-même les droits de la personne
  Les audits d'une équipe et les sources de ses contrats restent fermés aux autres, quelle que soit la porte d'entrée.

  Plan du Scénario: Une personne d'une autre équipe est refusée par la lecture elle-même
    Quand Karim, de checkout-team, demande à payments-team « <lecture> »
    Alors il est refusé car il n'est pas membre de payments-team
    Et rien de payments-team n'a été lu
    Quand Inès, Lecteur de payments-team, demande à payments-team « <lecture> »
    Alors sa lecture commence

    Exemples:
      | lecture                          |
      | les audits                       |
      | le détail d'un audit             |
      | les règles d'audit               |
      | les sources des contrats         |
