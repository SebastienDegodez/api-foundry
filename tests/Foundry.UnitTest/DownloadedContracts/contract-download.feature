@contract-download
Feature: Karim télécharge le contrat en vigueur d'une API

  Le portail donne le contrat en vigueur tel que Microcks l'a importé, sans le changer, à qui voit déjà la page de l'API (PRD
  du portail, P1.3). Un contrat seulement proposé n'est jamais donné pour en vigueur.

  Background:
    Given le catalogue de la dernière passe, vu par Karim, de checkout :
      | API           | version | équipe        | protocole | contrat importé                                                          |
      | acme-payments | 2.3.0   | payments-team | REST      | openapi: 3.0.3 # servers: [{url: 'https://payments.acme.internal'}]      |
      | acme-rates    | 1.2.0   | rates-team    | REST      | {"openapi": "3.0.3"}                                                     |
      | acme-ledger   | 1.0.0   | paiements     | REST      | openapi: 3.1.0                                                           |
      | acme-events   | 1.0.0   | payments-team | EVENT     | asyncapi: 2.6.0                                                          |
      | acme-stock    | 1.0.0   |               | REST      | openapi: 3.0.3                                                           |
    And acme-orders, de payments-team, qui n'a qu'un contrat proposé
    And acme-ledger privée à paiements

  @AC-01 @AC-02 @walking-skeleton @happy-path
  Scenario Outline: S1_Karim reçoit le contrat en vigueur, sans changement, dans son format
    When Karim télécharge le contrat d'<API>
    Then il reçoit « <fichier> », en <format>, identique au texte importé par Microcks
    And la page d'<API> et son Markdown proposent de le télécharger

    Examples:
      | API           | fichier                  | format |
      | acme-payments | acme-payments-2.3.0.yaml | YAML   |
      | acme-rates    | acme-rates-1.2.0.json    | JSON   |
      | acme-events   | acme-events-1.0.0.yaml   | YAML   |

  @AC-03
  Scenario: S2_Un contrat seulement proposé n'est pas donné pour en vigueur
    When Karim télécharge le contrat d'acme-orders
    Then il lit que son contrat est seulement proposé
    And la page d'acme-orders et son Markdown ne proposent pas de le télécharger

  @AC-04 @security
  Scenario: S3_Une API privée reste inconnue
    When Karim télécharge le contrat d'acme-ledger
    Then il reçoit la même réponse que pour une API qui n'existe pas

  @edge
  Scenario: S4_Une API sans propriétaire ne donne pas son contrat
    When Karim télécharge le contrat d'acme-stock
    Then il lit qu'aucune équipe ne possède l'API
    And la page d'acme-stock et son Markdown ne proposent pas de le télécharger

  @edge
  Scenario: S5_Une API Événements dont Microcks ne tient plus le contrat n'a pas de bouton
    Given Microcks n'a plus de contrat pour acme-events
    When Karim télécharge le contrat d'acme-events
    Then il lit que le contrat ne peut pas être lu
    And la page d'acme-events et son Markdown ne proposent pas de le télécharger

  @edge
  Scenario: S6_Avant que la passe ait lu le contrat, la page ne le propose pas ; quand Microcks ne l'a plus, Karim le lit
    Given Microcks n'a plus de contrat pour acme-payments
    When Karim télécharge le contrat d'acme-payments
    Then il lit que le contrat ne peut pas être lu
    And la page d'acme-payments et son Markdown ne proposent pas de le télécharger

  @edge
  Scenario: S7_Pendant qu'une pull request propose une version que Microcks sert déjà, Karim reçoit celle en vigueur
    Given acme-payments 3.0.0, servie par Microcks et seulement proposée par une pull request
    When Karim télécharge le contrat d'acme-payments
    Then il reçoit « acme-payments-2.3.0.yaml », en YAML, identique au texte importé par Microcks
    And la page d'acme-payments et son Markdown proposent de le télécharger

  @AC-03 @edge
  Scenario: S8_Une API que Microcks ne sert que pour une pull request n'a pas de contrat en vigueur
    Given acme-cards 1.0.0, servie par Microcks et seulement proposée par une pull request
    When Karim télécharge le contrat d'acme-cards
    Then il lit que son contrat est seulement proposé
    And la page d'acme-cards et son Markdown ne proposent pas de le télécharger

  @security
  Scenario: S9_Une entreprise partenaire ne lit jamais le contrat de l'équipe
    When Léa, de Lumen Bank, télécharge le contrat d'acme-payments
    Then elle est refusée
