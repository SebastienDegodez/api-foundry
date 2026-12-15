@postgresql-state-storage
Feature: Ranger l'état dans PostgreSQL pour faire tourner plusieurs répliques

  Malik, opérateur de la plateforme qui installe Foundry avec le chart Helm, choisit le mode de stockage « postgresql »
  et pointe Foundry vers une base PostgreSQL existante, afin de faire tourner plusieurs répliques qui partagent le même
  état, sans volume partagé (PRD du portail §12). Ce qu'un humain rédige et que Microcks consomme reste dans git.

  La chaîne de connexion n'est jamais un réglage ni une valeur du chart : elle est dans un secret existant que le chart
  monte en lecture seule, et Foundry ne reçoit que le chemin de ce fichier, le réglage
  foundry.storage.postgresql.connection-path. Le schéma de la base est appliqué par le Job du chart, jamais par Foundry,
  qui vérifie sa version au démarrage quand la base répond (Q1). Un démarrage de Foundry construit ses repositories et
  gateways d'état selon ses réglages.

  Ce qui demande une base PostgreSQL réelle se prouve hors de ce runner, qui n'en démarre aucune : AC-01 par deux hôtes
  Foundry sur la même base, AC-05 par la suite partagée de chaque adaptateur jouée contre PostgreSQL, la version
  vérifiée au démarrage et l'absence de la chaîne de connexion dans les journaux par les tests d'intégration de l'hôte,
  le refus du chart d'AC-03 par son test de rendu.

  @AC-03 @error-case
  Scenario: S3_Foundry refuse de démarrer en mode postgresql quand Malik n'a pas donné le secret de connexion
    Given une instance de Foundry dont le mode de stockage est « postgresql », sans secret de connexion
    When Malik démarre Foundry
    Then il refuse de démarrer en nommant le réglage « foundry.storage.postgresql.connection-path »
