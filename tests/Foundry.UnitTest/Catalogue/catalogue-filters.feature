@catalogue-filters
Feature: Karim filtre le catalogue et voit de quand date ce qu'il affiche, même quand Microcks est arrêté

  Karim, développeur du service checkout qui cherche une API à consommer, filtre le catalogue du portail entre toutes
  les API, celles de ses équipes, les API communes et par protocole, en voyant de quand date ce qu'il affiche (FR-101,
  NFR-03). « Mes API » est l'union des équipes de la personne, lues dans les groupes de son jeton ; le groupe
  d'administration de Foundry n'en est jamais une. Les filtres se cumulent ; le filtre protocole ne propose que REST.
  Chaque page affiche la date de la dernière vérification du catalogue et passe « ancienne » quand elle date de plus que
  le seuil d'ancienneté, réglé par l'administrateur : à 7 jours exactement, elle ne l'est pas encore. Le catalogue lu est
  celui de la dernière passe : aucune lecture n'interroge Microcks.

  @AC-01 @walking-skeleton @happy-path
  Scenario Outline: S1_Une personne trouve sous « Mes API » les API de ses équipes, jamais celles du groupe d'administration
    Given le catalogue vérifié compte ces 4 API :
      | API           | propriétaire         | version |
      | acme-payments | payments-team        | 2.3.0   |
      | acme-orders   | orders-team          | 1.2.0   |
      | acme-geo      | API commune          | 1.3.0   |
      | acme-legacy   | propriétaire inconnu | 1.0.0   |
    And Lucas est membre de checkout-team et de payments-team
    And Nadia n'a que le groupe d'administration
    When <personne> choisit le filtre « <filtre> »
    Then le catalogue liste <API listées>

    Examples:
      | personne | filtre  | API listées         |
      | Lucas    | Mes API | acme-payments seule |
      | Nadia    | Mes API | une liste vide      |
      | Lucas    | Toutes  | les 4 API           |
      | Nadia    | Toutes  | les 4 API           |

  @AC-02 @edge-case
  Scenario Outline: S2_Karim cumule « Communes » et le filtre protocole, qui ne propose que REST
    Given le catalogue vérifié compte ces 4 API :
      | API           | propriétaire         | version |
      | acme-payments | payments-team        | 2.3.0   |
      | acme-orders   | orders-team          | 1.2.0   |
      | acme-geo      | API commune          | 1.3.0   |
      | acme-legacy   | propriétaire inconnu | 1.0.0   |
    When Karim choisit le filtre « <filtre> » et <protocole>
    Then le catalogue liste <API listées>
    And le filtre protocole ne propose que REST

    Examples:
      | filtre   | protocole         | API listées    |
      | Communes | aucun protocole   | acme-geo seule |
      | Toutes   | le protocole REST | les 4 API      |
      | Communes | le protocole REST | acme-geo seule |

  @AC-03 @happy-path
  Scenario: S3_Karim voit sur la page de quand date la dernière vérification du catalogue
    Given le seuil d'ancienneté est de 7 jours
    And la dernière vérification du catalogue date de 8 minutes
    When Karim ouvre le catalogue
    Then la page affiche « vérifié il y a 8 min »
    And la page n'est pas marquée « ancienne »

  @AC-04 @edge-case
  Scenario Outline: S4_Karim garde les dernières API vérifiées, Microcks arrêté, et voit la page « ancienne » au-delà de 7 jours seulement
    Given le seuil d'ancienneté est de 7 jours
    And le catalogue vérifié compte ces 4 API :
      | API           | propriétaire         | version |
      | acme-payments | payments-team        | 2.3.0   |
      | acme-orders   | orders-team          | 1.2.0   |
      | acme-geo      | API commune          | 1.3.0   |
      | acme-legacy   | propriétaire inconnu | 1.0.0   |
    And Microcks est arrêté depuis la dernière vérification
    When Karim ouvre le catalogue <délai> après la dernière vérification
    Then le catalogue liste les 4 API
    And la page affiche « <mention> »
    And la page <marque>

    Examples:
      | délai              | mention                           | marque                         |
      | 7 jours exactement | vérifié il y a 7 j                | n'est pas marquée « ancienne » |
      | 7 jours et 1 heure | ancienne · vérifié il y a 7 j 1 h | est marquée « ancienne »       |
