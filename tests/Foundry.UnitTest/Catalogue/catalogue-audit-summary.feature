@catalogue-audit-summary
Feature: Chaque carte du catalogue montre le résumé daté du dernier audit de son API, jamais son détail

  Karim, développeur consommateur du service checkout, voit sur la carte d'une API d'une autre équipe combien
  d'erreurs et d'avertissements son dernier audit a trouvés, et à quelle date, avant de coder contre son contrat, sans
  accéder au contexte privé de l'équipe propriétaire (FR-102, NFR-02, NFR-03). La passe du catalogue audite d'elle-même
  le contrat de chaque API qu'elle voit changer, tel que Microcks le tient : avec le jeu de règles de son équipe
  propriétaire, avec le jeu de règles commun pour une API sans propriétaire, dont la carte ne montre pas l'audit, ou pour une API de deux équipes ; personne ne lance
  « Run audit ». Une API de propriétaire inconnu n'est pas auditée tant que son propriétaire reste inconnu. Un contrat
  inchangé n'est pas audité de nouveau : son résumé et sa date restent. La carte montre les deux nombres et la date, « pas encore audité » tant
  qu'aucun audit n'a eu lieu, et date l'échec d'un audit sans masquer le dernier résumé réussi. Le détail de l'audit
  reste à l'équipe propriétaire : la passe ne le garde jamais dans le catalogue.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim voit sur la carte d'une API d'une autre équipe le résumé daté de son dernier audit
    Given le jeu de règles de payments-team ajoute les règles de sécurité au jeu de règles commun, garde la règle « audit.error-responses » en erreur et désactive la règle « audit.naming »
    And acme-payments v2.3.0, de payments-team, importée dans Microcks
    And le contrat d'acme-payments, audité avec le jeu de règles de payments-team, compte 2 erreurs et 5 avertissements
    And une passe du catalogue le 2026-12-09 à 10:20
    When Karim, de checkout-team, ouvre le catalogue
    Then la carte d'acme-payments montre « 2 erreurs, 5 avertissements »
    And le résumé d'acme-payments porte la date du 2026-12-09 à 10:20

  @AC-02 @happy-path
  Scenario: S2_Karim voit le nouveau résumé daté d'un contrat modifié sans que personne ne lance l'audit, et garde celui d'un contrat inchangé
    Given le jeu de règles de payments-team ajoute les règles de sécurité au jeu de règles commun, garde la règle « audit.error-responses » en erreur et désactive la règle « audit.naming »
    And acme-payments v2.3.0, de payments-team, et geo-referential v1.3.0, de geo-team, sans jeu de règles à elle, importées dans Microcks
    And une passe du catalogue le 2026-12-08 à 16:00, qui audite acme-payments avec le jeu de règles de payments-team et geo-referential avec le jeu de règles commun
    And Inès, de payments-team, fusionne le 2026-12-09 à 11:02 une modification du contrat d'acme-payments, importée dans Microcks
    And le contrat modifié d'acme-payments, audité avec le jeu de règles de payments-team, compte 0 erreur et 3 avertissements
    And une passe du catalogue le 2026-12-09 à 11:10, sans que personne ne lance « Run audit »
    When Karim, de checkout-team, ouvre le catalogue le 2026-12-09 à 11:15
    Then la carte d'acme-payments montre « 0 erreur, 3 avertissements », audité le 2026-12-09 à 11:10
    And la carte de geo-referential garde son résumé audité le 2026-12-08 à 16:00

  @AC-05 @edge-case
  Scenario: S3_Karim lit « pas encore audité », sans nombre, sur la carte d'une API dont le contrat n'a jamais été audité
    Given legacy-invoices v1.0.0, de propriétaire inconnu, importée dans Microcks par l'importeur d'un dépôt de billing-team dont le dernier import a échoué
    And une passe du catalogue le 2026-12-09 à 10:20
    When Karim, de checkout-team, ouvre le catalogue
    Then la carte de legacy-invoices montre « pas encore audité », sans nombre d'erreurs ni d'avertissements

  @AC-06 @error-case
  Scenario: S4_Karim garde le dernier résumé réussi d'une API dont l'audit a échoué, et lit la date de l'échec
    Given le jeu de règles de payments-team ajoute les règles de sécurité au jeu de règles commun, garde la règle « audit.error-responses » en erreur et désactive la règle « audit.naming »
    And acme-payments v2.3.0, de payments-team, importée dans Microcks
    And le contrat d'acme-payments, audité avec le jeu de règles de payments-team, compte 2 erreurs et 5 avertissements
    And une passe du catalogue le 2026-12-09 à 10:20
    And une modification illisible du contrat d'acme-payments, importée dans Microcks
    And une passe du catalogue le 2026-12-09 à 11:10
    When Karim, de checkout-team, ouvre le catalogue
    Then la carte d'acme-payments montre « 2 erreurs, 5 avertissements », audité le 2026-12-09 à 10:20
    And la carte d'acme-payments montre « dernier audit en échec le 2026-12-09 à 11:10 »

  @AC-07 @error-case
  Scenario: S5_Karim lit la date de l'échec, sans nombre, sur la carte d'une API dont aucun audit n'a réussi
    Given acme-payments v2.3.0, de payments-team, importée dans Microcks avec un contrat illisible
    And une passe du catalogue le 2026-12-09 à 10:20
    When Karim, de checkout-team, ouvre le catalogue
    Then la carte d'acme-payments montre « audit en échec le 2026-12-09 à 10:20 », sans nombre d'erreurs ni d'avertissements

  @AC-03 @edge-case
  Scenario: S6_Karim ne voit du dernier audit d'une API d'une autre équipe que ses deux nombres et sa date, jamais son détail
    Given le jeu de règles de payments-team ajoute les règles de sécurité au jeu de règles commun, garde la règle « audit.error-responses » en erreur et désactive la règle « audit.naming »
    And acme-payments v2.3.0, de payments-team, importée dans Microcks
    And le contrat d'acme-payments, audité avec le jeu de règles de payments-team, compte 2 erreurs et 5 avertissements, dont la règle « audit.error-responses » en erreur sur refunds.create, de correction proposée « réponse 400 ajoutée »
    And une passe du catalogue le 2026-12-09 à 10:20
    When Karim, de checkout-team, consulte la carte d'acme-payments au catalogue
    Then il voit « 2 erreurs, 5 avertissements », audité le 2026-12-09 à 10:20
    And il ne voit ni la règle « audit.error-responses », ni l'opération refunds.create, ni la correction proposée « réponse 400 ajoutée »

  @AC-04 @edge-case
  Scenario Outline: S7_checkout-team ne trouve aucune donnée privée de payments-team dans le catalogue, sous aucun filtre
    Given l'espace de payments-team contient le dictionnaire « montantTTC : montant toutes taxes comprises », la note de mémoire « ne jamais exposer l'IBAN », la règle d'audit « audit.error-responses » en erreur et la raison de rejet « valeur fictive non représentative »
    And acme-payments v2.3.0, de payments-team, checkout-carts v1.0.0, de checkout-team, et geo-referential v1.3.0, sans propriétaire, importées dans Microcks
    And le contrat d'acme-payments, à l'audit, relève la règle « audit.error-responses » en erreur sur refunds.create, de correction proposée « réponse 400 ajoutée »
    And une passe du catalogue le 2026-12-09 à 10:20, qui audite les trois API
    When checkout-team lit le catalogue sous le filtre « <filtre> » et <protocole>
    Then aucune de ces quatre chaînes n'apparaît dans ce que le catalogue renvoie à checkout-team
    And le détail de l'audit d'acme-payments n'y apparaît pas non plus

    Examples:
      | filtre            | protocole         |
      | Toutes            | aucun protocole   |
      | Toutes            | le protocole REST |
      | Mes API           | aucun protocole   |
      | Mes API           | le protocole REST |
      | Sans propriétaire | aucun protocole   |
      | Sans propriétaire | le protocole REST |

  @AC-08 @edge-case
  Scenario: S8_Karim voit sur la carte d'une API de deux équipes le résumé daté de son audit avec le jeu de règles commun
    Given le jeu de règles de payments-team ajoute les règles de sécurité au jeu de règles commun, garde la règle « audit.error-responses » en erreur et désactive la règle « audit.naming »
    And le jeu de règles de claims-team met la règle « audit.error-responses » en avertissement
    And acme-payments v2.3.0, de payments-team et de claims-team, importée dans Microcks par l'importeur d'un dépôt lié aux deux équipes avec la même précision
    And le contrat d'acme-payments, audité avec le jeu de règles commun, compte 2 erreurs et 1 avertissement
    And une passe du catalogue le 2026-12-09 à 10:20
    When Karim, de checkout-team, ouvre le catalogue
    Then la carte d'acme-payments, de payments-team et de claims-team, montre « 2 erreurs, 1 avertissement », audité le 2026-12-09 à 10:20
