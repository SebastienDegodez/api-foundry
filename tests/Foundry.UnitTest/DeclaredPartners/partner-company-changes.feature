@partner-company-changes
Feature: Nadia modifie ou retire Lumen Bank et l'accès suit, sans rien qui revienne

  Une entreprise partenaire déclarée change d'administrateur, d'émetteur, de nom ou d'adresse de portail, ou est retirée, par une
  décision tracée (qui, quand) (FR-603). Le journal ne fait que s'allonger. L'identifiant interne ne change jamais : les
  ouvertures, le groupe et l'adresse de retour y restent rattachés, l'adresse du portail est à part. Une ancienne adresse encore
  tenue mène à la nouvelle ; une entreprise retirée, une ancienne adresse après le retrait et une entreprise inconnue donnent la
  même réponse (NFR-07). Une entreprise retirée puis déclarée de nouveau repart de zéro.

  Background:
    Given l'émetteur interne https://login.acme.example
    And « Norda Bank » amorcée par réglages avec l'émetteur https://id.nordabank.example
    And « Lumen Bank » déclarée par Nadia le 2027-01-06 avec l'émetteur https://login.lumenbank.example et l'administrateur marc.roy@lumenbank.example
    And acme-payments, de payments-team, ouverte à Lumen Bank par Inès le 2027-01-07

  @AC-01 @happy-path @walking-skeleton
  Scenario: S1_Nadia change l'administrateur : Léa arrive administratrice, Marc ne trouve plus rien, acme-payments reste ouverte
    When Nadia change le 2027-02-03 l'administrateur de Lumen Bank en lea.martin@lumenbank.example
    Then la ligne de Lumen Bank affiche l'administrateur lea.martin@lumenbank.example et « modifiée par Nadia le 2027-02-03 »
    And lea.martin@lumenbank.example, authentifiée chez https://login.lumenbank.example, arrive au portail « lumen-bank » avec « rôle : administrateur »
    And marc.roy@lumenbank.example, authentifié chez https://login.lumenbank.example, voit au portail « lumen-bank » la page « Page introuvable »
    And lea.martin@lumenbank.example voit au portail de Lumen Bank le seul acme-payments

  @AC-02 @happy-path
  Scenario: S2_Nadia change l'émetteur : l'ancien n'ouvre plus rien, le nouveau ouvre le portail
    When Nadia change le 2027-02-03 l'émetteur de Lumen Bank en https://sso.lumenbank.example
    Then marc.roy@lumenbank.example, authentifié chez https://login.lumenbank.example, voit au portail « lumen-bank » la page « Page introuvable »
    And marc.roy@lumenbank.example, authentifié chez https://sso.lumenbank.example, arrive au portail « lumen-bank » avec « rôle : administrateur »

  @AC-03 @error-case
  Scenario Outline: S3_Un émetteur pris ou interne est refusé et rien ne change
    When Nadia change le 2027-02-03 l'émetteur de Lumen Bank en <émetteur>
    Then la demande est refusée avec « <message> »
    And la ligne de Lumen Bank garde l'émetteur https://login.lumenbank.example
    And le journal des entreprises partenaires a 1 ligne

    Examples:
      | émetteur                      | message                                                                  |
      | https://id.nordabank.example  | cet émetteur est déjà celui de Norda Bank                                |
      | https://login.acme.example/   | cet émetteur est réservé à l'interne                                     |
      | http://sso.lumenbank.example  | l'émetteur est une adresse https, sans identifiant, paramètre ni fragment |

  @AC-04 @happy-path
  Scenario: S4_Nadia retire Lumen Bank : son portail répond comme celui d'une entreprise inconnue, son nom reste dans le passé
    Given la ligne de Lumen Bank annonce 1 API perdue au retrait
    When Nadia retire le 2027-02-10 Lumen Bank
    Then la liste des entreprises partenaires est « Norda Bank »
    And l'adresse « lumen-bank » répond comme l'adresse « entreprise-inconnue » à une personne non connectée et à marc.roy@lumenbank.example de https://login.lumenbank.example
    And Inès ne peut plus ouvrir acme-ledger à « lumen-bank », refusée avec « aucune entreprise partenaire lumen-bank n'est déclarée »
    And le journal de payments-team affiche « Inès · 2027-01-07 · Lumen Bank · ouverture »

  @AC-05 @happy-path
  Scenario: S5_Déclarée de nouveau, Lumen Bank repart de zéro
    Given Nadia a changé le 2027-02-08 l'adresse du portail de Lumen Bank en « lumen-group »
    And Nadia a retiré le 2027-02-10 Lumen Bank
    When Nadia déclare le 2027-03-01 « Lumen Bank » avec l'émetteur https://login.lumenbank.example et l'administrateur marc.roy@lumenbank.example
    Then marc.roy@lumenbank.example ne voit aucune API au portail de Lumen Bank
    And une passe des vues des partenaires n'y change rien
    And une identité marquée du partenariat d'avant le retrait n'a plus d'entreprise
    And l'adresse « lumen-group » répond comme l'adresse « entreprise-inconnue » à une personne non connectée et à marc.roy@lumenbank.example de https://login.lumenbank.example
    When Inès ouvre le 2027-03-02 acme-ledger à Lumen Bank
    Then marc.roy@lumenbank.example voit au portail de Lumen Bank le seul acme-ledger

  @AC-06 @happy-path
  Scenario: S6_Le journal dit qui a changé quoi, et quand, l'ancien et le nouveau
    When Nadia change le 2027-02-03 l'administrateur de Lumen Bank en lea.martin@lumenbank.example
    And Nadia retire le 2027-02-10 Lumen Bank
    Then le journal des entreprises partenaires affiche, de la plus récente à la plus ancienne
      | ligne                                                                                                              |
      | Nadia · 2027-02-10 · Lumen Bank · retrait                                                                          |
      | Nadia · 2027-02-03 · Lumen Bank · administrateur : marc.roy@lumenbank.example → lea.martin@lumenbank.example      |
      | Nadia · 2027-01-06 · Lumen Bank · déclaration                                                                      |

  @AC-07 @error-case
  Scenario: S7_Inès ne modifie ni ne retire une entreprise partenaire
    When Inès change l'administrateur de Lumen Bank en lea.martin@lumenbank.example
    Then la demande est refusée avec « seul un administrateur de l'instance peut le faire »
    When Inès retire Lumen Bank
    Then la demande est refusée avec « seul un administrateur de l'instance peut le faire »
    And la liste des entreprises partenaires est « Lumen Bank, Norda Bank »

  @AC-07 @error-case
  Scenario: S8_Une entreprise amorcée par les réglages ne se modifie ni ne se retire
    When Nadia change le 2027-02-03 l'administrateur de Norda Bank en ana.silva@nordabank.example
    Then la demande est refusée avec « Norda Bank vient des réglages de la plateforme : elle se modifie et se retire là »
    When Nadia retire le 2027-02-03 Norda Bank
    Then la demande est refusée avec « Norda Bank vient des réglages de la plateforme : elle se modifie et se retire là »

  @AC-08 @happy-path
  Scenario: S9_Nadia change le nom : il change partout, l'adresse, la session et les ouvertures restent
    When Nadia change le 2027-02-08 le nom de Lumen Bank en « Lumen Group »
    Then la liste des entreprises partenaires est « Lumen Group, Norda Bank »
    And l'adresse « lumen-bank » propose « Se connecter avec Lumen Group »
    And marc.roy@lumenbank.example voit au portail de Lumen Group le seul acme-payments
    And la première ligne du journal est « Nadia · 2027-02-08 · nom : Lumen Bank → Lumen Group »

  @AC-09 @happy-path
  Scenario: S10_Nadia change l'adresse : l'ancienne mène à la nouvelle, l'identifiant interne ne change pas
    When Nadia change le 2027-02-08 l'adresse du portail de Lumen Bank en « lumen-group »
    Then l'adresse « lumen-group » propose « Se connecter avec Lumen Bank »
    And l'adresse « lumen-bank » mène à l'adresse « lumen-group »
    And marc.roy@lumenbank.example voit au portail de Lumen Bank le seul acme-payments
    And la première ligne du journal est « Nadia · 2027-02-08 · adresse du portail : lumen-bank → lumen-group »

  @AC-10 @error-case
  Scenario Outline: S11_Un nom ou une adresse déjà pris est refusé
    Given « Orion Credit » déclarée par Nadia le 2027-01-06 avec l'émetteur https://sso.orion.example et l'administrateur eva@orion.example
    And Nadia a changé le 2027-02-01 l'adresse du portail de Orion Credit en « orion »
    When Nadia change le 2027-02-08 <quoi> de Lumen Bank en « <valeur> »
    Then la demande est refusée avec « <message> »
    And la liste des entreprises partenaires est « Lumen Bank, Norda Bank, Orion Credit »

    Examples:
      | quoi                 | valeur       | message                                                                                           |
      | le nom               | norda bank   | Norda Bank est déjà une entreprise partenaire                                                     |
      | l'adresse du portail | norda-bank   | cette adresse est déjà celle de Norda Bank                                                        |
      | l'adresse du portail | orion        | cette adresse est déjà celle de Orion Credit                                                      |
      | l'adresse du portail | orion-credit | cette adresse est déjà celle de Orion Credit                                                      |
      | l'adresse du portail | Lumen Group  | l'adresse du portail s'écrit en lettres minuscules sans accent, en chiffres et en tirets          |
      | le nom               | …            | le nom de l'entreprise contient au moins une lettre ou un chiffre, 100 caractères au plus et aucun caractère invisible |

  @AC-10 @edge-case
  Scenario: S12_Une déclaration ne prend pas l'identifiant ni l'ancienne adresse d'une autre
    Given Nadia a changé le 2027-02-08 le nom de Lumen Bank en « Lumen Group »
    When Nadia déclare le 2027-02-09 « Lumen Bank » avec l'émetteur https://sso.autre.example et l'administrateur eva@autre.example
    Then la demande est refusée avec « cette adresse est déjà celle de Lumen Group »

  @concurrency @error-case
  Scenario: S13_Une fiche lue avant la décision d'un autre administrateur ne l'écrase pas
    Given Nadia a ouvert la fiche de Lumen Bank
    And Paul, autre administrateur, change entre-temps l'émetteur de Lumen Bank en https://sso.lumenbank.example
    When Nadia enregistre sa fiche avec l'administrateur lea.martin@lumenbank.example
    Then la demande est refusée avec « Lumen Bank a changé depuis que vous l'avez lue : relisez-la puis recommencez »
    When Nadia confirme le retrait depuis sa fiche
    Then la demande est refusée avec « Lumen Bank a changé depuis que vous l'avez lue : relisez-la puis recommencez »
    And la ligne de Lumen Bank garde l'émetteur https://sso.lumenbank.example

  @edge-case
  Scenario: S14_Une fiche enregistrée sans rien changer ne trace rien
    When Nadia change le 2027-02-08 le nom de Lumen Bank en « Lumen Bank »
    Then le journal des entreprises partenaires a 1 ligne

  @settings @edge-case
  Scenario: S15_Les réglages déclarent plus tard l'adresse d'une entreprise gardée : les réglages l'emportent
    Given Nadia a changé le 2027-02-08 l'adresse du portail de Lumen Bank en « orion-credit »
    When les réglages amorcent « Orion Credit » avec l'émetteur https://sso.orion.example
    Then l'adresse « orion-credit » propose « Se connecter avec Orion Credit »
    And l'adresse « lumen-bank » mène à l'adresse « lumen-bank »
    And marc.roy@lumenbank.example voit au portail de Lumen Bank le seul acme-payments

  # Foundry ne tient aucune liste des personnes d'une entreprise : seul son fournisseur en écarte une (les comptes sont à part).
  @AC-01 @edge-case
  Scenario: S16_L'ancien administrateur que son fournisseur garde dans le groupe de l'entreprise en reste membre, sans le rôle
    When Nadia change le 2027-02-03 l'administrateur de Lumen Bank en lea.martin@lumenbank.example
    Then marc.roy@lumenbank.example, authentifié chez https://login.lumenbank.example avec le groupe « partner:lumen-bank », arrive au portail « lumen-bank » sans « rôle : administrateur »
    And marc.roy@lumenbank.example, authentifié chez https://login.lumenbank.example, voit au portail « lumen-bank » la page « Page introuvable »

  @AC-04 @security @error-case
  Scenario Outline: S17_Nadia retire Lumen Bank même quand ce qu'elle perd ne peut pas être compté
    Given <source> ne peuvent pas être lus
    Then la ligne de Lumen Bank ne dit pas combien d'API elle perd
    When Nadia retire le 2027-02-10 Lumen Bank
    Then la liste des entreprises partenaires est « Norda Bank »

    Examples:
      | source                  |
      | les API du catalogue    |
      | les choix d'ouverture   |
