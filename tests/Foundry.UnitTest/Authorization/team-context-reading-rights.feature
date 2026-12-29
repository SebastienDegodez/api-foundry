# language: fr
@reading-rights
Fonctionnalité: Une lecture du contexte d'équipe vérifie elle-même les droits de la personne
  Les réglages, les dictionnaires, la mémoire et les skills d'une équipe restent fermés aux autres, quelle que soit la porte
  d'entrée.

  Plan du Scénario: Une personne d'une autre équipe est refusée par la lecture elle-même
    Quand Karim, de checkout-team, demande à payments-team « <lecture> »
    Alors il est refusé car il n'est pas membre de payments-team
    Et rien de payments-team n'a été lu
    Quand Inès, Lecteur de payments-team, demande à payments-team « <lecture> »
    Alors sa lecture commence

    Exemples:
      | lecture                          |
      | les réglages de l'équipe         |
      | les dictionnaires                |
      | le dossier d'équipe              |
      | la mémoire de l'équipe           |
      | les skills                       |
      | les contrats d'un dépôt          |
