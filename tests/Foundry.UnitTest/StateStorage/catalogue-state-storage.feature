@catalogue-state-storage
Feature: Garder le catalogue, les comptes de trafic et les décisions d'écarts en fichiers ou en SQLite

  Malik, opérateur de la plateforme qui installe Foundry avec le chart Helm, choisit où Foundry range l'état qu'il
  produit : en fichiers dans le répertoire des décisions (`file`, le défaut) ou dans une base SQLite (`sqlite`), afin de
  profiter d'une base embarquée sans exploiter de serveur de base (PRD du portail §12). Cet état comprend aussi le
  catalogue que lit Karim (ce qu'une passe a lu de chaque API et les opérations de chaque API), les comptes de trafic de
  recette (ceux de chaque réplique et leur somme par espace d'équipe) et les décisions d'écarts de chaque équipe.

  Le mode se lit au démarrage dans le réglage foundry.storage.mode ; la base SQLite est un fichier dont le schéma
  déclaratif du chart a été appliqué avant le démarrage. Un démarrage de Foundry construit ses repositories et gateways
  d'état selon ses réglages ; un redémarrage les construit à nouveau sur le même répertoire et la même base. Microcks
  et les rattachements des équipes sont en mémoire ; Microcks garde le contrat d'acme-payments v2.3.0, dont l'opération
  « POST /refunds ». Les dates et heures se lisent en UTC, sur une horloge en mémoire. La passe réelle du catalogue et le
  redémarrage de l'hôte sont prouvés par le test d'intégration de Foundry.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S8_Karim retrouve après un redémarrage en mode sqlite le catalogue que la dernière passe a vérifié
    Given une instance de Foundry qui range son état en « sqlite »
    And acme-payments v2.3.0, de payments-team, vérifiée par une passe du catalogue le 2027-01-06 à 10:30
    When Foundry redémarre sur la même base d'état
    Then Karim lit au catalogue acme-payments v2.3.0 de payments-team, vérifiée le 2027-01-06 à 10:30

  @AC-04 @happy-path
  Scenario: S9_Le catalogue, les comptes de trafic et les décisions d'écarts de payments-team se lisent à l'identique en mode file et en mode sqlite
    Given le même état écrit en mode « file » puis en mode « sqlite » : 3 appels de « POST /refunds » d'acme-payments v2.3.0 comptés pour payments-team le 2027-01-06 à 09:00, dont 1 écart non cassant accepté par Inès le 2027-01-06 à 10:00, puis une passe du catalogue le 2027-01-06 à 10:30
    When on lit le catalogue, l'opération « POST /refunds » d'acme-payments, les comptes de trafic et les écarts de payments-team en mode « file » puis en mode « sqlite »
    Then les lectures des deux modes sont identiques
    And dans les deux modes la carte d'acme-payments compte 1 écart non cassant, dont 1 accepté, vérifié le 2027-01-06 à 09:00
