@catalogue-reliability
Feature: Karim voit jusqu'où le catalogue est confronté au réel

  À droite du catalogue, sous « Changements récents », le panneau « Fiabilité du catalogue » donne les comptes de
  Foundry sur tout le catalogue, quels que soient les filtres choisis (FR-102, FR-104) : les contrats REST confrontés au
  trafic de recette sur la fenêtre des écarts (sept jours), sur toutes les API REST avec contrat, les Événements et
  GraphQL hors du compte ; les exemples vérifiés, relus et rejoués avec succès dans Microcks ; les API qui ont un
  propriétaire, une équipe, sur toutes les API, « API commune » et « propriétaire inconnu » ne comptant pas. La page ne
  recompte rien. Avant la première vérification du catalogue, aucun compte n'existe : le panneau n'en montre aucun.
  Foundry ne compte pas encore les agents connectés au serveur MCP du portail : la ligne « Agents connectés cette
  semaine » reste absente (catalogue.spec.ts, S4).

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim voit que 21 des 24 contrats ont du trafic de recette observé
    Given le catalogue vérifié compte ces API :
      | protocole  | contrat     | trafic observé | API |
      | REST       | avec        | oui            | 21  |
      | REST       | avec        | non            | 3   |
      | REST       | sans        | non            | 2   |
      | Événements | avec        | non            | 2   |
    When Karim ouvre le catalogue sous « Mes API »
    Then le panneau montre « Contrats confrontés au trafic 21 / 24 »

  @AC-02 @happy-path
  Scenario: S2_Karim voit que 1 312 exemples relus ont réussi leur dernier test Microcks
    Given le catalogue vérifié compte ces API et leurs exemples :
      | API            | exemples relus | exemples vérifiés |
      | acme-payments  | 1210           | 1203              |
      | acme-orders    | 61             | 61                |
      | acme-customers | 48             | 48                |
      | acme-loyalty   | 9              | 0                 |
    When Karim ouvre le catalogue sous « Mes API »
    Then le panneau montre « Exemples rejoués dans Microcks 1312 »

  @AC-03 @edge-case
  Scenario: S3_Karim voit que 14 des 24 API ont un propriétaire, celles qu'une équipe possède
    Given le catalogue vérifié compte ces API :
      | propriétaire         | API |
      | payments-team        | 14  |
      | API commune          | 5   |
      | propriétaire inconnu | 5   |
    When Karim ouvre le catalogue sous « Mes API »
    Then le panneau montre « API avec propriétaire 14 / 24 »

  @AC-05 @edge-case
  Scenario: S5_Karim ne voit aucun compte avant la première vérification du catalogue
    Given le catalogue n'a jamais été vérifié
    When Karim ouvre le catalogue sous « Mes API »
    Then le panneau ne montre aucun compte
