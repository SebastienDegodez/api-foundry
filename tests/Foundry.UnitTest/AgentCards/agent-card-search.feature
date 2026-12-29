@agent-card-search
Feature: L'agent de Marc trouve l'agent d'une API par sa compétence, et lit sa carte

  Un agent qui cherche de l'aide trouve l'API servie par un autre agent par ce que cet agent sait faire : le nom, la description et
  les mots-clés de ses compétences, sur la dernière carte publiée. Il lit ensuite la carte telle que l'équipe l'a écrite, pour se
  brancher sur le bon agent. L'outil search_apis d'API Foundry MCP et la recherche du portail sont la même recherche ; l'outil
  get_agent_card lit la carte. Les droits sont ceux de l'API (PRD du portail, §12).

  Background:
    Given l'API claims, de dommages-team, dont l'agent sait « Déclarer un sinistre », « Crée une déclaration à partir d'un récit. », mots-clés « assurance, constat »
    And l'API orders, de commandes-team, sans carte

  @AC-01 @AC-05 @walking-skeleton @happy-path
  Scenario Outline: S1_Une API se trouve par ce que sait faire son agent : le nom, la description et les mots-clés
    When Marc, de checkout-team, cherche « <texte> »
    Then il trouve la compétence « Déclarer un sinistre » de claims, de dommages-team

    Examples:
      | texte                |
      | déclarer un sinistre |
      | SINISTRE             |
      | recit                |
      | constat              |
      | sinistre assurance   |

  @AC-01 @edge
  Scenario: S2_L'API passe avant la compétence, la compétence avant l'opération
    Given claims a l'opération « claims.sinistre »
    And l'API sinistre-archive, de dommages-team, sans carte
    When Marc, de checkout-team, cherche « sinistre »
    Then il trouve, dans l'ordre : sinistre-archive, Déclarer un sinistre, claims.sinistre

  @AC-01 @edge
  Scenario: S11_Une compétence trouvée par sa seule description passe après l'opération cherchée par son nom
    Given claims a l'opération « claims.create »
    And l'agent de claims sait aussi « Relancer un assuré », « Appelle claims.create. », mots-clés « relance »
    When Marc, de checkout-team, cherche « claims.create »
    Then il trouve, dans l'ordre : claims.create, Relancer un assuré

  @AC-01 @edge
  Scenario: S12_Une carte de soixante compétences ne cache pas les autres résultats
    Given claims a l'opération « claims.dossier »
    And l'agent de claims sait aussi traiter 60 dossiers, un par compétence
    When Marc, de checkout-team, cherche « dossier »
    Then il trouve, dans l'ordre : Dossier 01, Dossier 02, Dossier 03, claims.dossier
    And 61 résultats sont annoncés

  @AC-01 @edge
  Scenario: S13_Un nom de compétence sans fin est coupé dans les résultats
    Given l'agent de claims sait aussi une compétence dont le nom a 5000 lettres
    When Marc, de checkout-team, cherche « interminable »
    Then il lit un nom de 120 caractères

  @AC-01 @edge
  Scenario: S3_Une compétence changée se trouve quelques secondes après la passe qui lit la carte, sans autre import
    Given Marc, de checkout-team, a cherché « sinistre »
    When la carte de claims dit maintenant « Suivre un dossier », « Donne l'avancement. », mots-clés « suivi »
    And cinq secondes passent
    Then Marc, de checkout-team, trouve « Suivre un dossier » en cherchant « suivi »
    And Marc, de checkout-team, ne trouve rien en cherchant « sinistre »

  @AC-01 @edge
  Scenario: S4_Une carte retirée ne se trouve plus
    Given Marc, de checkout-team, a cherché « sinistre »
    When la carte de claims est retirée
    And cinq secondes passent
    Then Marc, de checkout-team, ne trouve rien en cherchant « sinistre »

  @AC-01 @edge
  Scenario: S5_Deux compétences du même nom font un seul résultat, trouvé par les mots des deux
    Given l'agent de claims sait aussi « Déclarer un sinistre », « Pour une flotte de véhicules. », mots-clés « flotte »
    When Marc, de checkout-team, cherche « sinistre flotte »
    Then il trouve la compétence « Déclarer un sinistre » de claims, de dommages-team

  @AC-02 @happy-path
  Scenario: S6_La carte se lit telle que l'équipe l'a écrite
    When Marc, de checkout-team, demande la carte de claims
    Then il reçoit le fichier de l'équipe, au caractère près

  @AC-02 @edge
  Scenario: S7_Une carte cassée depuis laisse lire la dernière valide
    Given le fichier de claims n'est plus une carte valide
    When Marc, de checkout-team, demande la carte de claims
    Then il reçoit le fichier de l'équipe, au caractère près

  @AC-03
  Scenario: S8_Une API sans carte le dit
    When Marc, de checkout-team, demande la carte de orders
    Then il lit « Cette API n'a pas de carte d'agent »

  @AC-04 @security
  Scenario: S9_L'agent d'une API privée ne se trouve ni ne se lit
    Given dommages-team a rendu claims privée
    And Lina, de dommages-team, a cherché « sinistre »
    When Marc, de checkout-team, cherche « sinistre »
    Then il ne trouve rien
    And Marc, de checkout-team, reçoit pour la carte de claims la réponse d'une API inconnue
    And Lina, de dommages-team, trouve « Déclarer un sinistre » en cherchant « sinistre »

  @AC-04 @security
  Scenario: S10_L'agent d'une API sans propriétaire ne se trouve pas, et sa carte est refusée
    Given plus aucune équipe ne possède claims
    When Marc, de checkout-team, cherche « sinistre »
    Then il ne trouve rien
    And Marc, de checkout-team, est refusé pour la carte de claims : l'API n'a pas de propriétaire

  @AC-04 @security
  Scenario: S14_Une personne d'une entreprise partenaire ne lit pas la carte
    When Ana, de l'entreprise partenaire lumen-bank, demande la carte de claims
    Then elle est refusée : le catalogue interne est réservé aux personnes internes
