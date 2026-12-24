@partner-companies
Feature: Nadia déclare Lumen Bank par son identité fédérée et Marc y arrive administrateur

  Une entreprise partenaire est déclarée avec l'émetteur de son identité et son administrateur, par une décision tracée (qui,
  quand) (FR-603). Seul l'administrateur de l'instance la déclare (Q1). Un émetteur est la seule clé qui rattache une identité
  à son entreprise : l'émetteur interne n'est jamais celui d'un partenaire, et un émetteur ne sert qu'une entreprise (Q2).
  L'administrateur déclaré est reconnu par la revendication « email » de son identité, sans tenir compte de la casse (Q3). Les
  entreprises amorcées par les réglages restent et ne se redéclarent pas (Q4). Une entreprise déclarée est connue sans
  redémarrage (Q5). L'adresse du portail d'une autre entreprise répond exactement comme celle d'une entreprise inexistante
  (NFR-07).

  Background:
    Given l'émetteur interne https://login.acme.example
    And Nadia, administratrice de l'instance

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Nadia déclare Lumen Bank avec son émetteur et son administrateur, la décision est tracée
    When Nadia déclare le 2027-01-06 « Lumen Bank » avec l'émetteur https://login.lumenbank.example et l'administrateur marc.roy@lumenbank.example
    Then Lumen Bank apparaît dans la liste des entreprises partenaires avec l'émetteur https://login.lumenbank.example et l'administrateur marc.roy@lumenbank.example
    And la ligne de Lumen Bank affiche « déclarée par Nadia le 2027-01-06 »

  @AC-02 @happy-path
  Scenario: S2_Marc, authentifié chez l'émetteur de Lumen Bank, arrive sur son portail avec le rôle administrateur
    Given « Lumen Bank » déclarée par Nadia avec l'émetteur https://login.lumenbank.example et l'administrateur marc.roy@lumenbank.example
    And l'adresse du portail de « lumen-bank » propose à une personne non connectée « Se connecter avec Lumen Bank »
    When marc.roy@lumenbank.example, authentifié chez https://login.lumenbank.example, ouvre l'adresse du portail de « lumen-bank »
    Then il arrive sur le portail de Lumen Bank
    And le portail de Lumen Bank affiche « rôle : administrateur »

  @AC-03 @error-case
  Scenario: S3_Ana de Norda Bank voit au portail de Lumen Bank la page d'un portail inexistant
    Given « Lumen Bank » déclarée par Nadia avec l'émetteur https://login.lumenbank.example et l'administrateur marc.roy@lumenbank.example
    And « Norda Bank » déclarée par Nadia avec l'émetteur https://id.nordabank.example et l'administrateur ana.silva@nordabank.example
    When ana.silva@nordabank.example, authentifiée chez https://id.nordabank.example, ouvre l'adresse du portail de « entreprise-inexistante »
    And ana.silva@nordabank.example, authentifiée chez https://id.nordabank.example, ouvre l'adresse du portail de « lumen-bank »
    Then les deux adresses répondent la même page « Page introuvable », sans aucun nom

  @AC-04 @error-case
  Scenario Outline: S4_L'émetteur interne, quelle que soit son écriture, est refusé pour une entreprise partenaire
    When Nadia déclare le 2027-01-06 « Lumen Bank » avec l'émetteur <émetteur> et l'administrateur marc.roy@lumenbank.example
    Then la déclaration est refusée avec « cet émetteur est réservé à l'interne »
    And Lumen Bank n'apparaît pas dans la liste des entreprises partenaires

    Examples:
      | émetteur                        |
      | https://login.acme.example      |
      | https://login.acme.example/     |
      | https://LOGIN.acme.example:443  |
      | https://login.acme.example./    |

  @AC-04 @edge-case
  Scenario: S5_L'émetteur qui se nomme autrement que l'adresse où Foundry le joint reste interne
    Given l'identité de Nadia émise par https://sso.acme.example, le nom que se donne l'émetteur interne
    When Nadia déclare le 2027-01-06 « Lumen Bank » avec l'émetteur https://sso.acme.example et l'administrateur marc.roy@lumenbank.example
    Then la déclaration est refusée avec « cet émetteur est réservé à l'interne »

  @Q1 @error-case
  Scenario: S6_Inès, qui n'administre pas l'instance, ne déclare pas d'entreprise et ne lit pas la liste
    When Inès, membre de payments-team, déclare « Lumen Bank » avec l'émetteur https://login.lumenbank.example et l'administrateur marc.roy@lumenbank.example
    Then la déclaration est refusée avec « seul un administrateur de l'instance peut le faire »
    And Lumen Bank n'apparaît pas dans la liste des entreprises partenaires
    And Inès ne lit pas la liste des entreprises partenaires

  @Q2 @error-case
  Scenario: S7_Un émetteur déjà pris par une autre entreprise est refusé
    Given « Norda Bank » déclarée par Nadia avec l'émetteur https://id.nordabank.example et l'administrateur ana.silva@nordabank.example
    When Nadia déclare le 2027-01-06 « Lumen Bank » avec l'émetteur https://id.nordabank.example/ et l'administrateur marc.roy@lumenbank.example
    Then la déclaration est refusée avec « cet émetteur est déjà celui de Norda Bank »
    And Lumen Bank n'apparaît pas dans la liste des entreprises partenaires

  @Q4 @error-case
  Scenario Outline: S8_Une entreprise déjà connue, amorcée ou déclarée, ne se redéclare pas
    Given « Lumen Bank » <connue> avec l'émetteur https://login.lumenbank.example
    When Nadia déclare le 2027-01-06 « <nom> » avec l'émetteur https://sso.lumenbank.example et l'administrateur marc.roy@lumenbank.example
    Then la déclaration est refusée avec « Lumen Bank est déjà une entreprise partenaire »
    And la liste des entreprises partenaires garde Lumen Bank avec l'émetteur https://login.lumenbank.example

    Examples:
      | connue                  | nom        |
      | amorcée par réglages    | Lumen Bank |
      | déjà déclarée par Nadia | lumen-bank |

  @Q4 @happy-path
  Scenario: S9_Une entreprise amorcée par réglages reste à côté des entreprises déclarées
    Given « Norda Bank » amorcée par réglages avec l'émetteur https://id.nordabank.example
    When Nadia déclare le 2027-01-06 « Lumen Bank » avec l'émetteur https://login.lumenbank.example et l'administrateur marc.roy@lumenbank.example
    Then la liste des entreprises partenaires est « Lumen Bank, Norda Bank »
    And la ligne de Norda Bank affiche « amorcée par les réglages de la plateforme »

  @Q3 @edge-case
  Scenario Outline: S10_L'administrateur est reconnu par son adresse vérifiée, sans tenir compte de la casse
    Given « Lumen Bank » déclarée par Nadia avec l'émetteur https://login.lumenbank.example et l'administrateur marc.roy@lumenbank.example
    When <adresse>, dont l'adresse est <vérification>, authentifié chez <émetteur>, ouvre l'adresse du portail de « lumen-bank »
    Then <issue>

    Examples:
      | adresse                    | vérification | émetteur                        | issue                               |
      | Marc.Roy@LumenBank.example | vérifiée     | https://login.lumenbank.example | il arrive sur le portail de Lumen Bank |
      | marc.roy@lumenbank.example | non vérifiée | https://login.lumenbank.example | il voit « Page introuvable »        |
      | tom@lumenbank.example      | vérifiée     | https://login.lumenbank.example | il voit « Page introuvable »        |
      | marc.roy@lumenbank.example | vérifiée     | https://login.acme.example      | il voit « Page introuvable »        |

  @NFR-07 @error-case
  Scenario: S11_L'administrateur d'une entreprise partenaire n'a aucun droit interne, même s'il porte le groupe des administrateurs
    Given « Lumen Bank » déclarée par Nadia avec l'émetteur https://login.lumenbank.example et l'administrateur marc.roy@lumenbank.example
    When Marc, administrateur de Lumen Bank, dont le compte porte aussi les groupes foundry-admins et payments-team, tente de déclarer « Orion Credit »
    Then la déclaration est refusée avec « seul un administrateur de l'instance peut le faire »
    And Marc n'appartient à aucune équipe interne

  @FR-601 @happy-path
  Scenario: S12_Une entreprise déclarée ne voit que les API qui lui sont ouvertes
    Given « Lumen Bank » déclarée par Nadia avec l'émetteur https://login.lumenbank.example et l'administrateur marc.roy@lumenbank.example
    And le catalogue garde acme-payments et acme-ledger de payments-team
    When une passe des vues des partenaires est faite
    Then Marc ne voit aucune API au portail de Lumen Bank
    When Inès, de payments-team, ouvre acme-payments à Lumen Bank et une passe des vues des partenaires est faite
    Then Marc voit au portail de Lumen Bank le seul acme-payments

  @AC-01 @error-case
  Scenario Outline: S13_Une déclaration incomplète ou illisible est refusée
    When Nadia déclare le 2027-01-06 « <nom> » avec l'émetteur <émetteur> et l'administrateur <administrateur>
    Then la déclaration est refusée avec « <message> »
    And la liste des entreprises partenaires est vide

    Examples:
      | nom        | émetteur                              | administrateur             | message                                                                     |
      | Lumen Bank | http://login.lumenbank.example        | marc.roy@lumenbank.example | l'émetteur est une adresse https, sans identifiant, paramètre ni fragment    |
      | Lumen Bank | login.lumenbank.example               | marc.roy@lumenbank.example | l'émetteur est une adresse https, sans identifiant, paramètre ni fragment    |
      | Lumen Bank | https://login.lumenbank.example?x=1   | marc.roy@lumenbank.example | l'émetteur est une adresse https, sans identifiant, paramètre ni fragment    |
      | Lumen Bank | https://xn--é/                        | marc.roy@lumenbank.example | l'émetteur est une adresse https, sans identifiant, paramètre ni fragment    |
      | Lumen Bank | https://login.lumenbank.example       | marc.roy                   | l'administrateur est nommé par son adresse e-mail                           |
      | …          | https://login.lumenbank.example       | marc.roy@lumenbank.example | le nom de l'entreprise contient au moins une lettre ou un chiffre, 100 caractères au plus et aucun caractère invisible |

  @NFR-07 @edge-case
  Scenario: S14_Une personne non connectée ne voit que l'adresse exacte d'un portail
    Given « Lumen Bank » déclarée par Nadia avec l'émetteur https://login.lumenbank.example et l'administrateur marc.roy@lumenbank.example
    Then l'adresse du portail de « lumen » répond « Page introuvable » à une personne non connectée
    And l'adresse du portail de « Lumen Bank » répond « Page introuvable » à une personne non connectée
