@catalogue-search
Feature: Karim cherche une API, une opération ou un champ dans le catalogue et va droit à sa page

  Karim, développeur du service checkout qui doit appeler une API qu'il ne connaît pas, cherche dans le catalogue un nom
  d'API, d'opération ou de champ et va droit à sa page, afin de trouver en quelques secondes l'API et l'opération qui
  portent la donnée dont il a besoin (FR-106). La recherche ne connaît que ce que la projection du catalogue garde pour
  tous : les noms des API, de leurs opérations et des champs de leurs requêtes, jamais une donnée privée d'une équipe
  (NFR-02). Un terme trouve un nom dont un mot commence par lui, sans casse ni accents ; un nom est coupé en mots sur
  - . _ / et aux majuscules ; tous les mots tapés doivent correspondre (Q1). Les résultats viennent par type, API puis
  opérations puis champs, la correspondance exacte d'abord puis l'ordre alphabétique, 50 au plus avec leur nombre total
  (Q2). La recherche suit la passe du projecteur qui voit un import, au plus 15 minutes après lui (Q3).

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim trouve acme-payments par un mot de son nom, avec son équipe et sa version
    Given le catalogue liste acme-payments, de payments-team, en version 2.1.0
    When Karim cherche « payments »
    Then le résultat « acme-payments » est marqué comme API, avec son équipe payments-team et sa version 2.1.0
    And le résultat mène à la page de l'API acme-payments

  @AC-02 @happy-path
  Scenario: S2_Karim trouve le champ refundId dans les deux opérations qui le portent, chacune nommant son API
    Given acme-payments 2.1.0 déclare les opérations refunds.create, refunds.get et refunds.cancel, ces deux dernières portant le champ refundId
    When Karim cherche « refundId »
    Then parmi les résultats, exactement deux sont de type champ : refundId dans refunds.cancel et refundId dans refunds.get, chacun nommant son API acme-payments
    And chaque résultat mène à la page de son opération

  @AC-05 @edge-case
  Scenario Outline: S3_Karim trouve les noms dont un mot commence par le terme tapé, sans casse ni accents
    Given acme-payments 2.1.0 déclare les opérations refunds.create, refunds.get et refunds.cancel, ces deux dernières portant le champ refundId
    When Karim cherche « <terme> »
    Then les opérations trouvées sont « <opérations> » et les champs trouvés « <champs> »

    Examples:
      | terme       | opérations                                 | champs                                      |
      | RÉFUND      | refunds.cancel, refunds.create, refunds.get | refundId dans refunds.cancel, refundId dans refunds.get |
      | refunds get | refunds.get                                |                                             |
      | fund        |                                            |                                             |

  @AC-06 @happy-path
  Scenario: S4_Karim voit les API d'abord, la correspondance exacte en tête, puis les opérations par ordre alphabétique
    Given le catalogue liste acme-payments 2.1.0, avec ses opérations refunds.create, refunds.get et refunds.cancel, acme-refunds 1.0.0 et refunds 1.0.0
    When Karim cherche « refunds »
    Then les résultats viennent dans cet ordre :
      | type      | nom            | API           |
      | API       | refunds        | refunds       |
      | API       | acme-refunds   | acme-refunds  |
      | opération | refunds.cancel | acme-payments |
      | opération | refunds.create | acme-payments |
      | opération | refunds.get    | acme-payments |

  @AC-07 @edge-case
  Scenario: S5_Karim voit les 50 premiers résultats et leur nombre total quand sa recherche en trouve davantage
    Given le catalogue liste 60 API nommées ledger-01 à ledger-60, en version 1.0.0
    When Karim cherche « ledger »
    Then les 50 premiers résultats sont montrés, de ledger-01 à ledger-50
    And la réponse annonce 60 résultats, avec « précisez la recherche »

  @AC-03 @error-case
  Scenario: S6_Karim ne trouve jamais un terme du dictionnaire privé d'une autre équipe
    Given le catalogue liste acme-payments, de payments-team, en version 2.1.0
    And le terme « codeAntiFraudeR12 » n'existe que dans le dictionnaire privé de payments-team
    When Karim, de checkout-team, cherche « codeAntiFraudeR12 »
    Then il obtient « Aucun résultat pour « codeAntiFraudeR12 » »
    And la réponse est la même que pour le terme inexistant « xyzzy », sans rien qui trahisse l'existence du terme

  @AC-04 @happy-path
  Scenario: S7_Karim trouve l'opération ajoutée par un import et plus celle qu'il retire, dès la passe suivante du projecteur
    Given une passe du catalogue le 2026-12-13 à 10:40 a vu acme-payments 2.1.0 et Karim a cherché « refunds »
    And payments-team importe dans Microcks le 2026-12-13 à 10:42 acme-payments 2.2.0, qui ajoute refunds.split et retire refunds.cancel
    When la passe suivante du projecteur, le 2026-12-13 à 10:50, voit l'import, sans redémarrage du portail
    And Karim cherche de nouveau « refunds » le 2026-12-13 à 10:51
    Then refunds.split ressort, dans acme-payments 2.2.0
    And refunds.cancel ne ressort plus
