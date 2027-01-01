@contract-evolution-review
Feature: L'équipe propriétaire accepte ou rejette le changement de contrat qu'un agent propose

  L'agent de Karim, de checkout-team, a proposé à payments-team d'ajouter « DUPLICATE » au contrat d'acme-payments. Inès, de
  payments-team, décide. Accepter ouvre une pull request sur le dépôt du contrat ; rejeter n'en ouvre aucune, et la raison reste dans
  son équipe (PRD du portail, P2.4, FR-204, NFR-02).

  Background:
    Given le dépôt de payments-team contient « apis/payments.yaml » :
      """
      openapi: 3.0.3
      info: {title: acme-payments, version: 2.3.0}
      paths: {}
      # les motifs vus avec Paul
      reasons: [CUSTOMER_REQUEST, FRAUD]
      """
    And l'agent de Karim a proposé « [CUSTOMER_REQUEST, FRAUD] » devient « [CUSTOMER_REQUEST, FRAUD, DUPLICATE] », parce que « checkout doit rembourser les doubles débits »

  @walking-skeleton @happy-path
  Scenario: R1_Accepter ouvre la pull request du changement, et l'équipe qui l'a demandé en lit le lien
    When Inès, de payments-team, accepte la proposition
    Then une pull request est ouverte sur payments/apis, depuis main, avec « apis/payments.yaml » :
      """
      openapi: 3.0.3
      info: {title: acme-payments, version: 2.3.0}
      paths: {}
      # les motifs vus avec Paul
      reasons: [CUSTOMER_REQUEST, FRAUD, DUPLICATE]
      """
    And son titre est « foundry: change the contract of acme-payments, as another team asks »
    And son texte dit « The agent `claude-code` of `Karim`, from `checkout-team`, proposes this change of `acme-payments 2.3.0`. »
    And son texte dit « `checkout doit rembourser les doubles débits` »
    And son texte dit « Compatibility (diff.classifier v1) »
    And son texte dit « `Inès` accepted it in API Foundry. »
    And payments-team lit la proposition « PullRequestOpened », décidée par Inès de payments-team, avec le lien de la pull request
    And checkout-team lit sa proposition « PullRequestOpened », avec le lien de la pull request
    And le journal de payments-team garde l'ouverture de la pull request par Inès, et l'annonce

  @edge
  Scenario: R1b_Deux équipes demandent le même changement : chacune a sa pull request, qui nomme la bonne équipe
    Given l'agent de Lina, de orders-team, a proposé « [CUSTOMER_REQUEST, FRAUD] » devient « [CUSTOMER_REQUEST, FRAUD, DUPLICATE] »
    When Inès, de payments-team, accepte la proposition
    And Inès, de payments-team, accepte la dernière proposition
    Then 2 pull requests sont ouvertes, qui nomment dans l'ordre checkout-team et orders-team

  @happy-path
  Scenario: R2_Rejeter n'ouvre aucune pull request, et la raison reste dans l'équipe propriétaire
    When Inès, de payments-team, rejette la proposition parce que « le remboursement passera par une autre API »
    Then aucune pull request n'est ouverte
    And payments-team lit la proposition « Rejected », décidée par Inès de payments-team, parce que « le remboursement passera par une autre API »
    And checkout-team lit sa proposition « Rejected », sans lien
    And « le remboursement passera par une autre API » n'est dans rien de ce que checkout-team lit

  @security
  Scenario: R3_Une API qui change d'équipe emporte la décision, jamais la raison de l'équipe d'avant
    When Inès, de payments-team, rejette la proposition parce que « budget gelé »
    And acme-payments passe à refunds-team
    Then refunds-team lit la proposition « Rejected », décidée par Inès de payments-team, sans raison

  @happy-path
  Scenario: R4_Une équipe suit toutes ses propositions, la plus récente en premier
    Given l'agent de Karim a proposé ensuite « 3.0.3 » devient « 3.0.4 »
    And l'agent de Lina, de orders-team, a proposé « paths: {} » devient « paths: {/refunds: {}} »
    When Inès, de payments-team, rejette la première proposition
    Then checkout-team lit ses propositions dans l'ordre : InReview, Rejected
    And orders-team lit ses propositions dans l'ordre : InReview
    And payments-team n'a encore rien proposé

  @edge
  Scenario: R4b_Des propositions du même instant se suivent toujours dans le même ordre
    Given l'agent de Karim a proposé au même instant 4 autres changements
    Then checkout-team lit ses propositions dans le même ordre, même rangées autrement

  @security
  Scenario Outline: R5_Seule une personne de l'équipe propriétaire, qui peut changer l'API, décide
    When <personne>, <action> la proposition
    Then la décision est refusée : « <refus> »
    And aucune pull request n'est ouverte
    And payments-team lit la proposition « InReview »

    Examples:
      | personne                        | action  | refus                        | pourquoi                                  |
      | Paul, de checkout-team          | accepte | EvolutionReservedToOwnerTeam | l'API n'est pas à son équipe              |
      | Paul, de checkout-team          | rejette | EvolutionReservedToOwnerTeam | l'API n'est pas à son équipe              |
      | Omar, lecteur de payments-team  | accepte | ReaderMayNotChange           | un lecteur ne change rien                 |
      | Omar, lecteur de payments-team  | rejette | ReaderMayNotChange           | un lecteur ne change rien                 |
      | l'agent d'Inès                  | accepte | ReviewNeedsAPerson           | un agent ne valide jamais une proposition |
      | l'agent d'Inès                  | rejette | ReviewNeedsAPerson           | un agent ne valide jamais une proposition |
      | Léa, qui se dit de payments-team | accepte | NotATeamSpaceMember         | elle n'est pas de cette équipe            |
      | Léa, qui se dit de payments-team | rejette | NotATeamSpaceMember         | elle n'est pas de cette équipe            |

  @security
  Scenario: R5b_Une proposition qui n'existe pas se refuse comme celle d'une autre équipe
    When Inès, de payments-team, accepte une proposition qui n'existe pas
    Then la décision est refusée : « EvolutionReservedToOwnerTeam »
    When Inès, de payments-team, rejette une proposition qui n'existe pas
    Then la décision est refusée : « EvolutionReservedToOwnerTeam »
    When Léa, qui se dit de payments-team, accepte une proposition qui n'existe pas
    Then la décision est refusée : « NotATeamSpaceMember »

  @edge
  Scenario Outline: R6_Une décision est définitive
    Given Inès, de payments-team, <première> la proposition
    When Inès, de payments-team, <seconde> la proposition
    Then la décision est refusée : « EvolutionAlreadyDecided »
    And <ouvertes> pull request est ouverte
    And payments-team lit la proposition « <état> »

    Examples:
      | première | seconde | ouvertes | état              |
      | accepte  | accepte | 1        | PullRequestOpened |
      | accepte  | rejette | 1        | PullRequestOpened |
      | rejette  | accepte | 0        | Rejected          |
      | rejette  | rejette | 0        | Rejected          |

  @edge
  Scenario Outline: R7_Un changement qui n'a plus sa place dans le fichier ne s'accepte pas, et reste à relire
    Given l'agent de Karim a proposé ensuite « reasons: » devient « motives: », et « paths: {} » devient « paths: {/refunds: {}} »
    And depuis, dans le fichier du dépôt, « <avant> » est devenu « <après> »
    When Inès, de payments-team, accepte la dernière proposition
    Then la décision est refusée : « EvolutionOutdated »
    And aucune pull request n'est ouverte
    And payments-team lit la dernière proposition « InReview »

    Examples:
      | avant     | après                    | pourquoi                            |
      | reasons:  | motifs:                  | le passage n'y est plus             |
      | 2.3.0}    | 2.3.0, x-paths: {}}      | le passage y est deux fois          |

  @edge
  Scenario: R7b_Deux changements qui se rejoignent dans le fichier d'aujourd'hui ne s'acceptent pas
    Given l'agent de Karim a proposé ensuite « version: 2.3 » devient « version: 2.4 », et « 3.0.3 » devient « 3.0.4 »
    And depuis, dans le fichier du dépôt, « 3.0.3\ninfo: {title: acme-payments, version: 2.3.0} » est devenu « 3.0.2\ninfo: {title: acme-payments, version: 2.3.0.3} »
    When Inès, de payments-team, accepte la dernière proposition
    Then la décision est refusée : « EvolutionOutdated »

  @edge
  Scenario: R7c_Un fichier devenu un schéma GraphQL n'a plus la place du changement
    Given depuis, le fichier du dépôt est un schéma GraphQL d'acme-payments
    When Inès, de payments-team, accepte la proposition
    Then la décision est refusée : « EvolutionOutdated »
    And payments-team lit la proposition « InReview »

  @edge
  Scenario: R8_Un changement du fichier ailleurs ne gêne pas, et reste dans la pull request
    Given depuis, dans le fichier du dépôt, « les motifs vus avec Paul » est devenu « les motifs vus avec Nadia »
    When Inès, de payments-team, accepte la proposition
    Then une pull request est ouverte sur payments/apis, depuis main, avec « apis/payments.yaml » :
      """
      openapi: 3.0.3
      info: {title: acme-payments, version: 2.3.0}
      paths: {}
      # les motifs vus avec Nadia
      reasons: [CUSTOMER_REQUEST, FRAUD, DUPLICATE]
      """

  @edge
  Scenario: R9_Un fichier écrit sous Windows garde ses fins de ligne
    Given le fichier du dépôt a les fins de ligne de Windows
    When Inès, de payments-team, accepte la proposition
    Then le fichier de la pull request ne change que la ligne 5, et garde les fins de ligne de Windows

  @edge
  Scenario: R9b_Un fichier qui commence par une marque d'encodage est trouvé, et la garde
    Given le fichier du dépôt commence par une marque d'encodage
    When Inès, de payments-team, accepte la proposition
    Then le fichier de la pull request commence encore par cette marque

  @edge
  Scenario Outline: R10_Sans le fichier du contrat, rien n'est ouvert ni décidé
    Given <cas>
    When Inès, de payments-team, accepte la proposition
    Then la décision est refusée : « <refus> »
    And aucune pull request n'est ouverte
    And payments-team lit la proposition « InReview »

    Examples:
      | cas                                                         | refus                      |
      | payments-team ne déclare aucun dépôt                        | ContractFileNotFound       |
      | le contrat n'est plus que dans Microcks                     | ContractFileNotFound       |
      | le fichier du dépôt est celui d'une autre API               | ContractFileNotFound       |
      | GitHub ne répond pas                                        | ForgeUnavailable           |
      | le fichier du dépôt n'est plus du YAML                      | ContractFileNotFound       |
      | les réglages de payments-team ne permettent pas ce dépôt      | ForgeRepositoryNotFound    |
      | le contrat changé ne passe pas les vérifications            | DeliveryBlocked            |

  @security
  Scenario: R10b_Un secret écrit par l'agent dans sa raison ne part pas dans la pull request
    Given l'agent de Karim a proposé ensuite un changement, avec une clé AWS dans sa raison
    When Inès, de payments-team, accepte la dernière proposition
    Then la décision est refusée : « DeliveryBlocked »
    And aucune pull request n'est ouverte

  @edge
  Scenario: R11_Entre deux versions, la pull request change celle que l'agent a lue
    Given le dépôt contient aussi « apis/payments-v1.yaml », la version 1.0.0 d'acme-payments
    When Inès, de payments-team, accepte la proposition
    Then la pull request change « apis/payments.yaml »

  @edge
  Scenario: R11b_Une version montée depuis ne gêne pas
    Given depuis, dans le fichier du dépôt, « 2.3.0 » est devenu « 2.4.0 »
    When Inès, de payments-team, accepte la proposition
    Then la pull request change « apis/payments.yaml »

  @error
  Scenario: R12_Une acceptation que Foundry n'a pas pu garder se refait, sans seconde pull request
    Given Foundry ne garde pas la décision au moment où Inès, de payments-team, accepte la proposition
    When Inès, de payments-team, accepte la proposition
    Then 1 pull request est ouverte
    And payments-team lit la proposition « PullRequestOpened », décidée par Inès de payments-team, avec le lien de la pull request

  @edge
  Scenario: R12c_Inès peut fermer la page dès que GitHub ouvre la pull request, sa décision est gardée
    Given Inès ferme la page au moment où GitHub ouvre la pull request
    When Inès, de payments-team, accepte la proposition
    Then payments-team lit la proposition « PullRequestOpened », décidée par Inès de payments-team, avec le lien de la pull request
    And le journal de payments-team garde l'ouverture de la pull request par Inès, et l'annonce

  @error
  Scenario: R12b_Une branche du même nom sans pull request se dit, et rien n'est décidé
    Given le dépôt a déjà la branche du changement, sans pull request
    When Inès, de payments-team, accepte la proposition
    Then la décision est refusée : « PullRequestBranchExists »
    And payments-team lit la proposition « InReview »

  @edge
  Scenario: R13_Une proposition décidée ne compte plus dans la limite, et reproposée, elle reste décidée
    Given checkout-team a 20 propositions en revue pour acme-payments
    When Inès, de payments-team, rejette la première proposition
    And l'agent de Karim propose encore un changement
    Then checkout-team a 20 propositions en revue
    When l'agent de Karim propose de nouveau la première
    Then son agent lit qu'elle est « Rejected »

  @security
  Scenario: R14_Personne ne suit les propositions d'une équipe dont il n'est pas
    When Paul, de checkout-team, demande les propositions envoyées par orders-team
    Then la lecture est refusée : « NotATeamSpaceMember »
    When Paul, de checkout-team, demande où en est une proposition d'orders-team
    Then la lecture est refusée : « NotATeamSpaceMember »
