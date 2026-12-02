@delivery-preview
Feature: Prévisualiser et contrôler avant livraison

  Claire, QA de l'équipe paiements, voit avant toute sortie les fichiers touchés, le diff, la raison et
  l'algorithme de chaque changement, les contrôles et la description de PR, afin de savoir exactement ce
  qui va sortir et pourquoi avant que rien ne quitte Foundry (story #21, EP-002-S01).

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Claire voit les fichiers, le diff, la raison et l'algorithme de chaque changement
    Given une génération terminée pour « API Pastry 2.0 » qui ajoute le fichier « examples/api-pastry-2.0.examples.yaml » de 38 lignes avec les exemples :
      | opération           | exemple          | technique              | algorithme               |
      | GET /pastry/{name}  | name-min-length  | boundary-values        | boundary.values v1       |
      | PATCH /pastry/{name}| price-partition  | equivalence-partitions | equivalence.partitions v1 |
    When Claire ouvre la prévisualisation
    Then elle voit le fichier « examples/api-pastry-2.0.examples.yaml » avec 38 lignes ajoutées et 0 ligne retirée
    And le diff du fichier sélectionné montre ses 38 lignes ajoutées
    And chaque changement montre sa raison et l'algorithme qui l'a produit avec sa version :
      | opération           | exemple          | raison                 | algorithme               |
      | GET /pastry/{name}  | name-min-length  | boundary-values        | boundary.values v1       |
      | PATCH /pastry/{name}| price-partition  | equivalence-partitions | equivalence.partitions v1 |

  @AC-02 @error-case
  Scenario: S2_Claire est bloquée quand un fichier APIExamples contient une propriété inconnue
    Given une proposition relue dont le fichier APIExamples « examples/api-pastry-2.0.examples.yaml » contient la propriété inconnue « comment » à sa racine
    When Claire tente de livrer
    Then le contrôle en échec « APIExamples valides contre v1alpha1 » est nommé avec la propriété fautive « comment »
    And la livraison est bloquée

  @AC-03 @happy-path
  Scenario: S3_Claire lit une description de PR groupée par gravité et la modifie
    Given une proposition avec un changement cassant et trois compatibles :
      | opération           | exemple   | gravité    |
      | DELETE /pastry/{name}| nominal  | cassant    |
      | GET /pastry          | nominal  | compatible |
      | GET /pastry/{name}   | nominal  | compatible |
      | PATCH /pastry/{name} | nominal  | compatible |
    When Claire ouvre la description de PR
    Then les changements sont groupés en « Cassant (1) » et « Compatible (3) »
    And le changement cassant « DELETE /pastry/{name} » a son lien de revue
    And la description est modifiable avant validation

  @AC-04 @happy-path
  Scenario: S4_Claire quitte la prévisualisation sans valider et rien n'est produit
    Given une prévisualisation ouverte sur une proposition relue de « API Pastry 2.0 »
    When Claire quitte sans valider
    Then aucun fichier, aucune branche ni aucune archive n'est produit
