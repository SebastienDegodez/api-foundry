@boundaries-partitions
Feature: Valeurs limites et partitions d'équivalence étiquetées

  Claire, QA de l'équipe paiements, obtient des exemples aux valeurs limites et un représentant par partition,
  chacun étiqueté avec son algorithme et sa version, pour trouver les erreurs cachées aux bornes avec le minimum
  d'exemples (story #12, EP-001-S06).

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Claire obtient chaque borne du prix et la valeur juste à l'extérieur
    Given une opération qui déclare les réponses 200 et 400 et un champ « price » déclaré entre 0.01 et 999.99
    When Claire génère avec la technique « valeurs limites »
    Then quatre exemples sont produits pour « price » :
      | valeur  | validité |
      | 0.01    | valide   |
      | 999.99  | valide   |
      | 0.00    | invalide |
      | 1000.00 | invalide |
    And les exemples invalides sont associés à la réponse 400 déclarée
    And chacun cite « boundary.values v1 »

  @AC-02 @happy-path
  Scenario: S2_Claire obtient un seul représentant par partition de la taille
    Given une opération qui déclare les réponses 200 et 400 et un champ « size » limité à S, M et L
    When Claire génère avec la technique « partitions d'équivalence »
    Then un seul exemple valide représente la classe, avec « M »
    And un exemple invalide hors de l'enum, avec « XL », est associé à la réponse 400 déclarée
    And chacun cite « equivalence.partitions v1 »

  @AC-03 @edge-case
  Scenario: S3_Claire voit qu'une quantité sans bornes n'est pas couverte
    Given une opération qui déclare les réponses 200 et 400 et un champ « quantity » sans minimum ni maximum
    When Claire génère avec la technique « valeurs limites »
    Then aucun exemple de borne n'est produit pour « quantity »
    And le rapport indique « quantity » comme non couvert par « boundary.values v1 »

  @AC-05 @edge-case
  Scenario: S5_Une technique que l'équipe a désactivée ne produit aucun exemple
    Given une opération qui déclare les réponses 200 et 400 et un champ « price » déclaré entre 0.01 et 999.99
    And l'équipe a désactivé « boundary.values » dans sa configuration
    When Claire génère avec la technique « valeurs limites »
    Then aucun exemple de borne n'est produit pour « price »
    And la technique désactivée ne produit aucun exemple

  @AC-06 @edge-case
  Scenario: S6_Désactiver une technique laisse les autres produire leurs exemples
    Given une opération qui déclare les réponses 200 et 400 et un champ « size » limité à S, M et L
    And l'équipe a désactivé « boundary.values » dans sa configuration
    When Claire génère avec la technique « partitions d'équivalence »
    Then un seul exemple valide représente la classe, avec « M »
    And chacun cite « equivalence.partitions v1 »

  @AC-04 @error-case
  Scenario: S4_Foundry refuse de démarrer avec deux algorithmes identiques
    Given deux algorithmes déclarant « equivalence.partitions v1 », depuis « com.acme.foundry.Partitions » et « io.github.qa.foundry.domain.design.EquivalencePartitionsV1 »
    When Foundry démarre
    Then le démarrage échoue
    And le message nomme « com.acme.foundry.Partitions » et « io.github.qa.foundry.domain.design.EquivalencePartitionsV1 »
