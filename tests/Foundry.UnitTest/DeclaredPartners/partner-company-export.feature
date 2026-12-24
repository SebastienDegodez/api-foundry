@partner-company-export
Feature: Nadia exporte Lumen Bank et ses ouvertures, puis la réimporte : chaque équipe confirme les siennes

  L'administrateur de l'instance exporte une entreprise partenaire et les API qui lui sont ouvertes dans un fichier versionné, sans
  clé, ni trafic, ni nom d'une personne d'une équipe interne (FR-601, FR-603). L'import déclare l'entreprise selon les règles d'une
  déclaration, en une seule écriture, et propose ses ouvertures : seule l'équipe propriétaire ouvre son API. « À confirmer »
  n'ouvre rien et ne se voit nulle part côté partenaire (NFR-07).

  Background:
    Given l'émetteur interne https://login.acme.example
    And « Norda Bank » amorcée par réglages avec l'émetteur https://id.nordabank.example
    And « Lumen Bank » déclarée par Nadia le 2027-01-06 avec l'émetteur https://login.lumenbank.example et l'administrateur marc.roy@lumenbank.example
    And acme-payments, de payments-team, ouverte à Lumen Bank le 2027-01-07
    And acme-orders, de orders-team, ouverte à Lumen Bank le 2027-01-07

  @AC-01 @happy-path
  Scenario: S1_Le fichier contient la déclaration et les API ouvertes, et rien d'interne
    When Nadia exporte Lumen Bank
    Then le fichier contient
      | champ                    | valeur                          |
      | nom                      | Lumen Bank                      |
      | adresse du portail       | lumen-bank                      |
      | émetteur                 | https://login.lumenbank.example |
      | administrateur           | marc.roy@lumenbank.example      |
      | API ouvertes             | acme-orders, acme-payments      |
      | API comptées sans nom    | 0                               |
    And le fichier ne contient ni « Nadia », ni « Inès », ni « payments-team », ni « 2027 »

  @AC-01 @security
  Scenario: S2_Une API privée que Nadia ne voit pas est comptée, jamais nommée
    Given acme-ledger, de payments-team, ouverte à Lumen Bank le 2027-01-08, puis devenue privée
    When Nadia exporte Lumen Bank
    Then le fichier nomme « acme-orders, acme-payments » et compte 1 API sans la nommer
    And le fichier ne contient ni « acme-ledger », ni « payments-team », ni « privée », ni « private »

  @AC-01 @edge-case
  Scenario: S21_Une API absente du catalogue le jour de l'export est comptée, jamais nommée
    Given acme-orders disparaît du catalogue
    When Nadia exporte Lumen Bank
    Then le fichier nomme « acme-payments » et compte 1 API sans la nommer
    And le fichier ne contient ni « acme-orders », ni « orders-team »

  @AC-02 @happy-path @walking-skeleton
  Scenario: S3_L'import déclare l'entreprise et propose ses ouvertures
    Given Nadia a exporté Lumen Bank, puis l'a retirée le 2027-02-10
    When Nadia importe le fichier le 2027-03-01
    Then la ligne de Lumen Bank affiche « déclarée par Nadia le 2027-03-01 »
    And la page de acme-payments affiche à Inès « Lumen Bank · à confirmer »
    And la page de acme-orders affiche à Omar « Lumen Bank · à confirmer »
    And Nadia lit « acme-orders : à confirmer par son équipe » et « acme-payments : à confirmer par son équipe »
    And le portail de Lumen Bank ne montre aucune API

  @AC-02 @security
  Scenario: S4_Rien côté partenaire ne trahit une ouverture à confirmer
    Given Nadia a exporté Lumen Bank, puis l'a retirée le 2027-02-10
    When Nadia importe le fichier le 2027-03-01
    Then ce que lit Marc de Lumen Bank est ce que lirait une entreprise à qui rien n'est proposé

  @AC-03 @happy-path
  Scenario: S5_Inès confirme : l'ouverture habituelle, tracée, au portail en 5 minutes
    Given Nadia a exporté Lumen Bank, puis l'a retirée le 2027-02-10
    And Nadia a importé le fichier le 2027-03-01
    When Inès confirme acme-payments pour Lumen Bank le 2027-03-02
    Then le journal de payments-team affiche en tête « Inès · 2027-03-02 · Lumen Bank · ouverture »
    And la page de acme-payments affiche à Inès « Lumen Bank · ouverte »
    And 5 minutes après, le portail de Lumen Bank montre « acme-payments »
    And la page de acme-orders affiche à Omar « Lumen Bank · à confirmer »

  @AC-03 @happy-path
  Scenario: S6_Inès écarte : plus rien à confirmer, l'API reste fermée
    Given Nadia a exporté Lumen Bank, puis l'a retirée le 2027-02-10
    And Nadia a importé le fichier le 2027-03-01
    When Inès écarte acme-payments pour Lumen Bank le 2027-03-02
    Then le journal de payments-team affiche en tête « Inès · 2027-03-02 · Lumen Bank · ouverture écartée »
    And la page de acme-payments affiche à Inès « Lumen Bank · non ouverte »
    And le portail de Lumen Bank ne montre aucune API

  @AC-03 @error-case
  Scenario Outline: S7_Seul qui gère les partenaires de l'API confirme ou écarte
    Given Nadia a exporté Lumen Bank, puis l'a retirée le 2027-02-10
    And Nadia a importé le fichier le 2027-03-01
    When <personne> <répond> acme-payments pour Lumen Bank le 2027-03-02
    Then la demande est refusée avec « <message> »
    And la page de acme-payments affiche à Inès « Lumen Bank · à confirmer »

    Examples:
      | personne | répond   | message |
      | Omar     | confirme | réservé à l'équipe propriétaire : seul un administrateur de l'espace qui possède acme-payments décide ce que les partenaires en voient |
      | Nadia    | confirme | réservé à l'équipe propriétaire : seul un administrateur de l'espace qui possède acme-payments décide ce que les partenaires en voient |
      | Lucas    | écarte   | vous ne gérez pas les partenaires de payments-team : il vous manque le droit « Partenaires : Gérer », un administrateur de l'espace ou de l'instance peut vous le donner |

  @AC-03 @edge-case
  Scenario: S8_Confirmer deux fois ne trace qu'une ouverture
    Given Nadia a exporté Lumen Bank, puis l'a retirée le 2027-02-10
    And Nadia a importé le fichier le 2027-03-01
    When Inès confirme acme-payments pour Lumen Bank le 2027-03-02
    And Inès confirme acme-payments pour Lumen Bank le 2027-03-03
    Then le journal de payments-team a 2 lignes
    When Inès écarte acme-payments pour Lumen Bank le 2027-03-04
    Then la demande est refusée avec « l'ouverture de acme-payments à Lumen Bank n'est plus à confirmer »

  @AC-03 @edge-case
  Scenario: S9_Ce qui attendait finit avec le retrait de l'entreprise
    Given Nadia a exporté Lumen Bank, puis l'a retirée le 2027-02-10
    And Nadia a importé le fichier le 2027-03-01
    And Nadia a retiré Lumen Bank le 2027-03-02
    When Inès confirme acme-payments pour Lumen Bank le 2027-03-03
    Then la demande est refusée avec « aucune entreprise partenaire lumen-bank n'est déclarée »
    When Nadia déclare de nouveau « Lumen Bank » le 2027-03-04, sans fichier
    Then la page de acme-payments affiche à Inès « Lumen Bank · non ouverte »

  @AC-03 @edge-case
  Scenario Outline: S10_Ce qui attendait finit par une ouverture directe, ou quand l'API disparaît ou change d'équipe
    Given Nadia a exporté Lumen Bank, puis l'a retirée le 2027-02-10
    And Nadia a importé le fichier le 2027-03-01
    When <événement>
    Then la page de acme-payments affiche à <personne> « Lumen Bank · <état> »

    Examples:
      | événement                                              | personne | état        |
      | Inès ouvre acme-payments à Lumen Bank le 2027-03-02    | Inès     | ouverte     |
      | acme-payments disparaît du catalogue                   | Inès     | non ouverte |
      | acme-payments passe à orders-team                      | Omar     | non ouverte |

  @AC-03 @edge-case
  Scenario: S22_Partie puis revenue sans réponse de son équipe, une API est de nouveau à confirmer
    Given Nadia a exporté Lumen Bank, puis l'a retirée le 2027-02-10
    And Nadia a importé le fichier le 2027-03-01
    When acme-payments disparaît du catalogue
    Then la page de acme-payments affiche à Inès « Lumen Bank · non ouverte »
    When acme-payments revient au catalogue, de payments-team
    Then la page de acme-payments affiche à Inès « Lumen Bank · à confirmer »
    When Inès confirme acme-payments pour Lumen Bank le 2027-03-02
    Then la page de acme-payments affiche à Inès « Lumen Bank · ouverte »

  @AC-03 @concurrency
  Scenario Outline: S23_De deux réponses différentes données au même instant, la seconde est refusée
    Given Nadia a exporté Lumen Bank, puis l'a retirée le 2027-02-10
    And Nadia a importé le fichier le 2027-03-01
    When Inès <répond> acme-payments pour Lumen Bank, pendant que Léa, qui l'a lue à confirmer, <répond autrement>
    Then la demande est refusée avec « l'ouverture de acme-payments à Lumen Bank n'est plus à confirmer »
    And la page de acme-payments affiche à Inès « Lumen Bank · <état> »

    Examples:
      | répond   | répond autrement | état        |
      | confirme | écarte           | ouverte     |
      | écarte   | confirme         | non ouverte |

  @AC-03 @security
  Scenario: S11_Une API devenue privée entre-temps se confirme et reste invisible du partenaire
    Given Nadia a exporté Lumen Bank, puis l'a retirée le 2027-02-10
    And Nadia a importé le fichier le 2027-03-01
    And acme-payments est devenue privée
    When Inès confirme acme-payments pour Lumen Bank le 2027-03-02
    Then la page de acme-payments affiche à Inès « Lumen Bank · ouverte »
    And le portail de Lumen Bank ne montre aucune API

  @AC-04 @happy-path
  Scenario Outline: S12_Une API absente ou privée donne la même réponse, le reste est repris
    Given Nadia a exporté Lumen Bank, puis l'a retirée le 2027-02-10
    And acme-orders <devenir>
    When Nadia importe le fichier le 2027-03-01
    Then Nadia lit « acme-payments : à confirmer par son équipe » et « acme-orders : introuvable au catalogue, non reprise »
    And la page de acme-payments affiche à Inès « Lumen Bank · à confirmer »

    Examples:
      | devenir                 |
      | disparaît du catalogue  |
      | est devenue privée      |

  @AC-04 @edge-case
  Scenario: S13_Une API sans équipe propriétaire n'est proposée à personne
    Given Nadia a exporté Lumen Bank, puis l'a retirée le 2027-02-10
    And acme-orders n'a plus d'équipe propriétaire
    When Nadia importe le fichier le 2027-03-01
    Then Nadia lit « acme-payments : à confirmer par son équipe » et « acme-orders : sans équipe propriétaire, non reprise »

  @AC-04 @edge-case
  Scenario: S14_Les API comptées sans nom à l'export sont rappelées à l'import
    Given acme-ledger, de payments-team, ouverte à Lumen Bank le 2027-01-08, puis devenue privée
    And Nadia a exporté Lumen Bank, puis l'a retirée le 2027-02-10
    When Nadia importe le fichier le 2027-03-01
    Then Nadia lit que 1 API n'est pas reprise, sans son nom

  @AC-05 @error-case
  Scenario Outline: S15_Un fichier refusé ne change rien
    Given Nadia a exporté Lumen Bank, puis l'a retirée le 2027-02-10
    And dans le fichier, <altération>
    When Nadia importe le fichier le 2027-03-01
    Then la demande est refusée avec « <message> »
    And la liste des entreprises partenaires est « Norda Bank »
    And le journal des entreprises partenaires a 2 lignes

    Examples:
      | altération                                                | message                                                                                      |
      | la fin manque                                             | ce fichier n'est pas celui d'une entreprise partenaire exportée par Foundry, ou il a été abîmé |
      | la version est 2                                          | ce fichier est de la version 2, que cette instance ne lit pas : elle lit la version 1        |
      | une clé inconnue s'ajoute                                 | ce fichier n'est pas celui d'une entreprise partenaire exportée par Foundry, ou il a été abîmé |
      | il pèse plus de 256 Kio                                   | ce fichier dépasse 256 Kio : ce n'est pas celui d'une entreprise partenaire exportée par Foundry |
      | l'émetteur est https://login.acme.example                 | cet émetteur est réservé à l'interne                                                         |
      | l'émetteur est http://login.lumenbank.example             | l'émetteur est une adresse https, sans identifiant, paramètre ni fragment                    |
      | l'émetteur est https://id.nordabank.example               | cet émetteur est déjà celui de Norda Bank                                                    |
      | l'adresse est norda-bank                                  | cette adresse est déjà celle de Norda Bank                                                   |
      | l'identifiant est norda-bank                              | cette adresse est déjà celle de Norda Bank                                                   |
      | le nom est Norda Bank                                     | Norda Bank est déjà une entreprise partenaire                                                |
      | l'administrateur est marc                                 | l'administrateur est nommé par son adresse e-mail                                            |

  @AC-05 @concurrency
  Scenario: S16_Importé deux fois, le fichier est refusé la seconde fois
    Given Nadia a exporté Lumen Bank, puis l'a retirée le 2027-02-10
    And Nadia a importé le fichier le 2027-03-01
    When Paul, autre administrateur, importe le même fichier
    Then la demande est refusée avec « Lumen Bank est déjà une entreprise partenaire »
    And la ligne de Lumen Bank affiche « déclarée par Nadia le 2027-03-01 »

  @AC-06 @error-case
  Scenario: S17_Inès n'exporte ni n'importe une entreprise partenaire
    When Inès exporte Lumen Bank
    Then la demande est refusée avec « seul un administrateur de l'instance peut le faire »
    Given Nadia a exporté Lumen Bank, puis l'a retirée le 2027-02-10
    When Inès importe le fichier
    Then la demande est refusée avec « seul un administrateur de l'instance peut le faire »
    And la liste des entreprises partenaires est « Norda Bank »

  @AC-01 @edge-case
  Scenario: S18_Une entreprise des réglages ne s'exporte pas
    When Nadia exporte Norda Bank
    Then la demande est refusée avec « Norda Bank vient des réglages de la plateforme : elle se modifie et se retire là »

  @AC-02 @edge-case
  Scenario: S19_Renommée avant l'export, elle garde son identifiant, donc le groupe de ses personnes
    Given Nadia a renommé Lumen Bank en « Lumen Group », au portail « lumen-group », le 2027-02-01
    And Nadia a exporté Lumen Group, puis l'a retirée le 2027-02-10
    When Nadia importe le fichier le 2027-03-01
    Then Tom, du groupe « partner:lumen-bank » chez son fournisseur, arrive au portail « lumen-group » de Lumen Group

  @AC-01 @AC-04 @error-case
  Scenario: S20_Tant que le catalogue n'a jamais été lu, rien n'est exporté ni importé à moitié
    Given Nadia a exporté Lumen Bank, puis l'a retirée le 2027-02-10
    And le catalogue n'a pas encore été lu
    When Nadia importe le fichier le 2027-03-01
    Then la demande est refusée avec « le catalogue n'a pas encore été lu : réessayez dans quelques minutes »
    And la liste des entreprises partenaires est « Norda Bank »
