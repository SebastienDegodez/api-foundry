@contract-evolutions
Feature: Un agent propose à l'équipe propriétaire de changer le contrat de son API

  L'agent de Karim a besoin d'une valeur que le contrat d'acme-payments n'a pas. Il ne l'invente pas : il propose le changement
  exact à payments-team, qui le lit avant que quoi que ce soit change (PRD du portail, P2.4, FR-204 et FR-205).

  Background:
    Given le contrat d'acme-payments 2.3.0, de payments-team :
      """
      openapi: 3.0.3
      info: {title: acme-payments, version: 2.3.0}
      # à revoir avec Paul
      paths: {}
      components:
        schemas:
          Refund:
            type: object
            properties:
              reason:
                type: string
                enum: [CUSTOMER_REQUEST, FRAUD]
              amount:
                type: integer
      """

  @walking-skeleton @happy-path
  Scenario: S1_L'équipe propriétaire lit le changement, sa raison et qui le propose
    When l'agent claude-code de Karim, de checkout-team, propose le 2027-01-12 à 9 h, parce que « checkout doit rembourser les doubles débits » :
      | avant                           | après                                      |
      | enum: [CUSTOMER_REQUEST, FRAUD] | enum: [CUSTOMER_REQUEST, FRAUD, DUPLICATE] |
    Then payments-team a 1 proposition à relire
    And elle porte sur acme-payments 2.3.0, vient de checkout-team, de Karim et de claude-code, le 2027-01-12 à 9 h
    And sa raison est « checkout doit rembourser les doubles débits »
    And son changement 1 se lit à partir de la ligne 9 :
      """
             properties:
               reason:
                 type: string
      -          enum: [CUSTOMER_REQUEST, FRAUD]
      +          enum: [CUSTOMER_REQUEST, FRAUD, DUPLICATE]
               amount:
                 type: integer
      """

  @happy-path
  Scenario: S2_Une proposition porte plusieurs changements, dans l'ordre où l'agent les donne
    When l'agent de Karim propose :
      | avant                                 | après                         |
      | type: integer                         | type: number                  |
      | openapi: 3.0.3                        | openapi: 3.0.4                |
      | \ninfo: {title: acme-payments, version: 2.3.0} | \ninfo: {title: acme-payments, version: 2.4.0} |
    Then payments-team a 1 proposition à relire
    And son changement 1 se lit à partir de la ligne 11 :
      """
                 type: string
                 enum: [CUSTOMER_REQUEST, FRAUD]
               amount:
      -          type: integer
      +          type: number
      """
    And son changement 2 se lit à partir de la ligne 1 :
      """
      -openapi: 3.0.3
      +openapi: 3.0.4
       info: {title: acme-payments, version: 2.3.0}
       # à revoir avec Paul
       paths: {}
      """

  @edge
  Scenario Outline: S3_Un changement que Foundry ne sait pas placer est refusé, son numéro dit, et rien n'est proposé
    When l'agent de Karim propose :
      | avant           | après           |
      | type: integer   | type: number    |
      | <avant>         | <après>         |
    Then il lit « <refus> » pour le changement <numéro>
    And payments-team a 0 proposition à relire

    Examples:
      | avant                 | après      | refus                     | numéro | pourquoi                                  |
      | giftCardId            | x          | EvolutionPassageNotFound  | 2      | le contrat ne le contient pas             |
      | Paul                  | x          | EvolutionPassageNotFound  | 2      | il n'est que dans un commentaire          |
      | #…                    | x          | EvolutionPassageNotFound  | 2      | c'est la marque d'un commentaire          |
      | enum: [customer       | x          | EvolutionPassageNotFound  | 2      | la casse compte                           |
      | type:                 | kind:      | EvolutionPassageAmbiguous | 2      | trois lignes le contiennent               |
      | type: string          | type: string | EvolutionChangesNothing | 2      | rien ne change                            |
      | amount:\n          type | sum:\n          type | EvolutionEditsOverlap | 2 et 1 | le changement 1 touche la même ligne |

  @edge
  Scenario: S3b_Un commentaire ne se devine pas non plus dans un fichier qui commence par une marque d'ordre des octets
    Given le fichier du contrat commence par une marque d'ordre des octets, puis par le commentaire « vu par Nadia »
    When l'agent de Karim propose :
      | avant | après |
      | Nadia | x     |
    Then il lit « EvolutionPassageNotFound » pour le changement 1
    When l'agent de Karim propose d'ajouter « DUPLICATE »
    Then payments-team a 1 proposition à relire

  @edge
  Scenario: S3c_Un passage de plusieurs lignes se trouve aussi dans un fichier écrit sous Windows
    Given le fichier du contrat a les fins de ligne de Windows
    When l'agent de Karim propose :
      | avant                                | après                                 |
      | type: string\n                enum: [CUSTOMER_REQUEST, FRAUD] | type: string |
    Then payments-team a 1 proposition à relire
    And son changement 1 se lit à partir de la ligne 8 :
      """
             type: object
             properties:
               reason:
      -          type: string
      -          enum: [CUSTOMER_REQUEST, FRAUD]
      +          type: string
               amount:
                 type: integer
      """

  @edge
  Scenario: S4_Deux passages qui se suivent sans se toucher sont deux changements
    When l'agent de Karim propose :
      | avant          | après          |
      | CUSTOMER_REQUEST | CUSTOMER     |
      | , FRAUD]       | ]              |
    Then payments-team a 1 proposition à relire

  @edge
  Scenario Outline: S5_Un contrat qui ne se lirait plus n'est pas proposé
    When l'agent de Karim propose :
      | avant   | après   |
      | <avant> | <après> |
    Then il lit « EvolutionBreaksContract »
    And payments-team a 0 proposition à relire

    Examples:
      | avant                | après                | pourquoi                          |
      | enum: [CUSTOMER_REQUEST, FRAUD] | enum: [CUSTOMER_REQUEST | le YAML n'est plus lisible |
      | title: acme-payments | title: acme-refunds  | c'est le contrat d'une autre API  |
      | openapi: 3.0.3       |                      | ce n'est plus un contrat          |

  @happy-path
  Scenario Outline: S5b_Un contrat AsyncAPI ou écrit en JSON se change de la même façon
    Given le contrat d'acme-payments est « <contrat> »
    When l'agent de Karim propose :
      | avant   | après   |
      | <avant> | <après> |
    Then payments-team a 1 proposition à relire

    Examples:
      | contrat                                                                                   | avant        | après                   |
      | {"openapi": "3.0.3", "info": {"title": "acme-payments", "version": "2.3.0"}, "paths": {}} | "paths": {}  | "paths": {"/refunds": {}} |
      | {asyncapi: 2.6.0, info: {title: acme-payments, version: 2.3.0}, channels: {}}             | channels: {} | channels: {refunds: {}} |

  @edge
  Scenario: S6_La même proposition envoyée deux fois n'est gardée qu'une fois
    When l'agent de Karim propose deux fois d'ajouter « DUPLICATE »
    Then payments-team a 1 proposition à relire

  @edge
  Scenario Outline: S7_Une équipe a au plus 20 propositions en revue pour une API
    Given checkout-team a déjà <déjà> propositions en revue pour acme-payments
    When l'agent de <personne>, de <équipe>, propose d'ajouter « DUPLICATE »
    Then il lit « <réponse> »
    And payments-team a <total> propositions à relire

    Examples:
      | déjà | personne | équipe        | réponse                   | total |
      | 19   | Karim    | checkout-team |                           | 20    |
      | 20   | Karim    | checkout-team | TooManyEvolutionsInReview | 20    |
      | 20   | Lina     | orders-team   |                           | 21    |

  @edge
  Scenario: S8_Une proposition déjà gardée est reçue même quand la file est pleine
    Given checkout-team a déjà 20 propositions en revue pour acme-payments
    When l'agent de Karim propose de nouveau la première
    Then il lit « »
    And payments-team a 20 propositions à relire

  @security
  Scenario Outline: S9_Seul un agent d'une personne qui contribue à son équipe propose
    When l'agent de <personne> propose d'ajouter « DUPLICATE »
    Then il lit « <refus> »
    And payments-team a 0 proposition à relire

    Examples:
      | personne                    | refus                | pourquoi                                     |
      | Léa, de Lumen Bank          | NotAnInternalUser    | une entreprise partenaire ne fait que lire   |
      | Sophie, sans équipe         | NotATeamSpaceMember  | elle n'est d'aucune équipe interne           |
      | Omar, lecteur de checkout-team | ReaderMayNotChange | un lecteur ne change rien                    |

  @security
  Scenario Outline: S10_Une API que la personne ne voit pas se refuse comme une API qui n'existe pas
    Given <cas>
    When l'agent de Karim propose d'ajouter « DUPLICATE »
    Then il lit « <refus> »

    Examples:
      | cas                                                  | refus                      |
      | le catalogue ne donne à Karim aucun contrat d'acme-payments | NoContractToEvolve  |
      | Microcks ne répond pas                               | ContractToEvolveUnreadable |
      | le contrat d'acme-payments n'est pas du YAML         | ContractToEvolveUnreadable |

  @happy-path
  Scenario: S11_L'agent d'une équipe propose aussi pour l'API de sa propre équipe
    When l'agent de Paula, de payments-team, propose d'ajouter « DUPLICATE »
    Then payments-team a 1 proposition à relire

  @happy-path
  Scenario: S12_La plus récente se lit en premier, et une API qui change d'équipe emporte ses propositions
    Given l'agent de Karim a proposé d'ajouter « DUPLICATE » le 2027-01-12 à 9 h
    And l'agent de Karim a proposé d'ajouter « LOST » le 2027-01-12 à 10 h
    And l'agent de Karim a proposé d'ajouter « DAMAGED » le 2027-01-12 à 8 h
    Then payments-team lit les ajouts LOST, DUPLICATE, DAMAGED
    When acme-payments passe à refunds-team
    Then refunds-team lit les ajouts LOST, DUPLICATE, DAMAGED
    And payments-team a 0 proposition à relire

  @edge
  Scenario: S12b_Des propositions du même instant se lisent toujours dans le même ordre
    Given checkout-team a déjà 5 propositions en revue pour acme-payments
    Then payments-team les lit dans le même ordre, même rangées autrement

  @security
  Scenario: S13_Les propositions ne se lisent que dans l'équipe propriétaire
    When Karim, de checkout-team, demande les propositions de payments-team
    Then il lit « NotATeamSpaceMember »
