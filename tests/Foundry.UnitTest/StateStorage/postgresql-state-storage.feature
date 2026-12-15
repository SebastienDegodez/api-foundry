@postgresql-state-storage
Feature: Ranger l'état dans PostgreSQL pour faire tourner plusieurs répliques

  Malik, opérateur de la plateforme qui installe Foundry avec le chart Helm, choisit le mode de stockage « postgresql »
  et pointe Foundry vers une base PostgreSQL existante, afin de faire tourner plusieurs répliques qui partagent le même
  état, sans volume partagé (PRD du portail §12). Ce qu'un humain rédige et que Microcks consomme reste dans git.

  La chaîne de connexion n'est jamais un réglage ni une valeur du chart : elle est dans un secret existant que le chart
  monte en lecture seule, et Foundry ne reçoit que le chemin de ce fichier. Les répliques d'une instance en mode
  « postgresql » partagent la même base ; chacune y lit et y écrit l'état qu'une autre a écrit. Une étiquette de
  l'espace d'équipe se lit avec les libellés français du produit ; une date et une heure s'y lisent en UTC.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Inès voit sur la réplique B la proposition de payments-team qu'elle a acceptée sur la réplique A
    Given une instance de Foundry en mode de stockage « postgresql » avec 3 répliques
    And une proposition de payments-team, le contrat proposé le 2027-01-05 à 16:00 depuis le trafic de payment-webhooks, acceptée par Inès le 2027-01-06 à 10:00 sur la réplique A
    When Inès ouvre son espace d'équipe sur la réplique B
    Then la proposition est « acceptée par Inès le 2027-01-06 à 10:00 »

  @AC-03 @error-case
  Scenario: S3_Foundry refuse de démarrer en mode postgresql sans le secret de connexion
    Given une instance de Foundry dont le mode de stockage est « postgresql », sans secret de connexion
    When Foundry démarre en mode postgresql
    Then il refuse de démarrer en nommant le réglage du chemin du secret de connexion
