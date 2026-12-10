@api-catalogue
Feature: Le catalogue liste chaque API REST de Microcks avec son équipe et sa version, datées de leur import

  Karim, développeur consommateur du service checkout, ouvre la page catalogue du portail autonome d'API Foundry et y
  trouve chaque API REST importée dans Microcks, une fois par nom, avec son équipe (ou « API commune », ou
  « propriétaire inconnu ») et sa version, datées de leur import dans Microcks (FR-101, FR-102). Le catalogue est une
  projection : une passe lit les API de Microcks et le propriétaire de chacune (règle de propriété des API : l'équipe
  liée au dépôt de son importeur ; commune sans dépôt lié ; inconnu quand l'importeur d'un dépôt lié a échoué son
  dernier import), puis Karim lit ce que la dernière passe a vu, sans que sa lecture n'interroge Microcks. Microcks
  n'offre au catalogue que ses services REST : qu'un service Événements n'y entre pas est prouvé contre un Microcks en
  conteneur par les tests d'intégration de foundry-app.

  Background:
    Given l'administrateur lie le dépôt « acme/payments-contracts » à payments-team et le dépôt « acme/invoices-legacy » à billing-team

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim trouve l'API d'une équipe avec son équipe et sa version, datées de son import
    Given acme-payments v2.3.0 importée dans Microcks le 2026-12-09 à 10:12 par l'importeur du dépôt « acme/payments-contracts »
    And une passe du catalogue faite après cet import
    When Karim ouvre le catalogue
    Then le catalogue liste ces API :
      | API           | propriétaire  | version | importée le        |
      | acme-payments | payments-team | v2.3.0  | 2026-12-09 à 10:12 |

  @AC-02 @edge-case
  Scenario: S2_Karim lit « API commune » pour une API sans équipe, et « propriétaire inconnu », jamais « API commune », pour celle dont l'importeur a échoué
    Given geo-referential v1.3.0 importée dans Microcks le 2026-12-09 à 09:40 par l'importeur du dépôt « acme/geo-contracts », lié à aucune équipe
    And legacy-invoices v1.0.0 importée dans Microcks le 2026-12-01 à 08:00 par l'importeur du dépôt « acme/invoices-legacy », dont le dernier import a échoué
    And une passe du catalogue faite après ces imports
    When Karim ouvre le catalogue
    Then le catalogue liste ces API :
      | API             | propriétaire         | version | importée le        |
      | geo-referential | API commune          | v1.3.0  | 2026-12-09 à 09:40 |
      | legacy-invoices | propriétaire inconnu | v1.0.0  | 2026-12-01 à 08:00 |
    And la mention « API commune » n'apparaît pas pour legacy-invoices

  @AC-03 @edge-case
  Scenario: S3_Karim ne trouve au catalogue que les API REST, sans le service Événements
    Given acme-payments v2.3.0 importée dans Microcks le 2026-12-09 à 10:12 par l'importeur du dépôt « acme/payments-contracts »
    And geo-referential v1.3.0 importée dans Microcks le 2026-12-09 à 09:40 par l'importeur du dépôt « acme/geo-contracts », lié à aucune équipe
    And legacy-invoices v1.0.0 importée dans Microcks le 2026-12-01 à 08:00 par l'importeur du dépôt « acme/invoices-legacy », dont le dernier import a échoué
    And le service Événements orders-events v1.2.0 importé dans Microcks le 2026-12-09 à 10:05
    And une passe du catalogue faite après ces imports
    When Karim ouvre le catalogue
    Then le catalogue liste acme-payments, geo-referential et legacy-invoices
    And le catalogue ne liste pas orders-events

  @AC-06 @edge-case
  Scenario: S4_Karim trouve une seule fois une API importée en deux versions, avec sa version la plus récente
    Given acme-payments v2.3.0 importée dans Microcks le 2026-12-09 à 10:12 par l'importeur du dépôt « acme/payments-contracts »
    And acme-payments v2.2.0 importée dans Microcks le 2026-11-12 à 16:30 par l'importeur du dépôt « acme/payments-contracts »
    And une passe du catalogue faite après ces imports
    When Karim ouvre le catalogue
    Then le catalogue liste ces API :
      | API           | propriétaire  | version | importée le        |
      | acme-payments | payments-team | v2.3.0  | 2026-12-09 à 10:12 |
