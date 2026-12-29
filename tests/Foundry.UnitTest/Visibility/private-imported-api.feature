@private-imported-api
Feature: Une API privée ne se montre pas non plus parmi les API de Microcks

  Une API privée n'existe que pour son équipe propriétaire, aussi quand on part de Microcks : elle n'est pas dans la liste
  des API à choisir, et lire son contrat, proposer ses exemples, partir de ses scénarios ou faire combler ses manques par
  l'IA est refusé comme pour une API que Microcks n'a pas. Dire « elle appartient à une autre équipe » serait déjà dire
  qu'elle existe. Administrer l'instance ne la montre pas.

  Background:
    Given api-grand-livre 1.0.0 et api-paiement 2.0.0, API de paiements, importées dans Microcks
    And paiements a rendu api-grand-livre privée

  @AC-03 @walking-skeleton @error-case
  Scenario: S1_Karim, d'une autre équipe, ne voit pas api-grand-livre dans la liste
    When Karim, de checkout, liste les API de Microcks
    Then la liste montre api-paiement seule

  @AC-03 @error-case
  Scenario Outline: S2_Partir d'api-grand-livre répond à Karim comme pour une API que Microcks n'a pas
    When Karim, de checkout, veut <action> d'api-grand-livre 1.0.0, puis d'api-inexistante 1.0.0
    Then les deux demandes sont refusées : Microcks n'a pas cette API
    And aucun manque n'est demandé à l'IA

    Examples:
      | action                                |
      | lire le contrat                       |
      | proposer les exemples                 |
      | prendre le contrat pour ses scénarios |
      | faire combler par l'IA les manques    |

  @AC-03 @happy-path
  Scenario: S3_L'équipe propriétaire voit api-grand-livre dans la liste
    When Inès, de paiements, liste les API de Microcks
    Then la liste montre api-grand-livre et api-paiement

  @AC-03 @happy-path
  Scenario Outline: S4_L'équipe propriétaire part d'api-grand-livre comme de ses autres API
    When Inès, de paiements, veut <action> d'api-grand-livre 1.0.0
    Then la demande aboutit

    Examples:
      | action                                |
      | lire le contrat                       |
      | proposer les exemples                 |
      | prendre le contrat pour ses scénarios |
      | faire combler par l'IA les manques    |

  @AC-03 @edge-case
  Scenario: S5_Nadia administre l'instance, d'aucune équipe : api-grand-livre ne lui est pas montrée
    When Nadia, qui administre l'instance, liste les API de Microcks
    Then la liste montre api-paiement seule
    When Nadia, qui administre l'instance, veut lire le contrat d'api-grand-livre 1.0.0, puis d'api-inexistante 1.0.0
    Then les deux demandes sont refusées : Microcks n'a pas cette API

  @AC-06 @edge-case
  Scenario: S6_Sans API privée, Karim les voit toutes et lit leur contrat, sans rien y changer
    Given paiements a rendu api-grand-livre interne
    When Karim, de checkout, liste les API de Microcks
    Then la liste montre api-grand-livre et api-paiement
    When Karim, de checkout, veut lire le contrat d'api-grand-livre 1.0.0
    Then la demande aboutit
    When Karim, de checkout, veut proposer les exemples d'api-grand-livre 1.0.0
    Then la demande est refusée : api-grand-livre appartient à paiements
