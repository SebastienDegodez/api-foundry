@delivered-examples
Feature: Retrouver les exemples livrés dans l'espace d'équipe

  Inès, propriétaire de l'API acme-payments, retrouve dans l'espace de son équipe chaque exemple livré, avec son API,
  sa technique, la provenance de ses valeurs, qui l'a relu et sa PR, même après l'oubli de sa proposition (FR-104).
  Chaque exemple est inscrit au journal de l'équipe à l'ouverture de sa PR, à l'état « PR ouverte » ; il ne porte la
  mention « livré » qu'à la fusion de sa PR, jamais si elle est fermée sans fusion ; le journal ne fait qu'ajouter et
  ne garde aucune valeur de trafic (NFR-02). Les scénarios entrent par l'ouverture de la PR depuis la revue, par le
  relevé de l'état des PR que Foundry fait toutes les 10 minutes et par la lecture de l'espace d'équipe, avec une
  forge, un entrepôt de propositions, les journaux, une horloge et un dossier d'équipe en mémoire.

  Une entrée de l'espace d'équipe se lit « API · version · opération · exemple · technique · provenance : origine des
  valeurs · relu par personne (ou « non relu ») · date d'ouverture de la PR · PR numéro · état », l'état étant
  « PR ouverte », « fusionnée » ou « fermée sans fusion » ; la mention « livré » s'y ajoute à part. Une entrée citée
  en partie est une entrée qui porte les parties citées, dans cet ordre. La forge dit encore ouverte toute PR dont le
  scénario ne dit rien. Chaque PR ouverte depuis la revue livre un seul exemple, celui de sa ligne. Une case laissée vide
  dans une ligne de PR est une donnée que le critère ne fixe pas : elle ne change rien à ce qu'il vérifie.

  Background:
    Given payments-team livre les exemples d'acme-payments par PR sur la branche « main » du dépôt « paiements/acme-payments »

  @AC-02 @walking-skeleton @happy-path
  Scenario: S1_Inès retrouve l'exemple relu par Claire après l'oubli de sa proposition
    Given ces PR de payments-team se sont ouvertes, chacune pour un exemple accepté dans la revue :
      | adresse de la PR                                        | ouverte le | API           | version | opération      | exemple                      | technique       | valeurs du trafic de recette                 | accepté par |
      | https://git.acme.local/paiements/acme-payments/pull/482 | 2026-12-10 | acme-payments | 2.3.0   | refunds.create | remboursement-partiel-25-eur | valeurs limites | amount 2500 centimes, identifiant pay_31Fz9c | Claire      |
    And la proposition de « remboursement-partiel-25-eur » est oubliée le 2026-12-18, après la rétention de 7 jours de payments-team
    When Inès ouvre l'espace de payments-team le 2026-12-18
    Then l'espace de payments-team affiche l'entrée « acme-payments · 2.3.0 · remboursement-partiel-25-eur · relu par Claire · PR 482 »

  @AC-05 @happy-path
  Scenario: S2_Inès voit la provenance « trafic de recette » de l'exemple sans aucune de ses valeurs
    Given ces PR de payments-team se sont ouvertes, chacune pour un exemple accepté dans la revue :
      | adresse de la PR                                        | ouverte le | API           | version | opération      | exemple                      | technique       | valeurs du trafic de recette                 | accepté par |
      | https://git.acme.local/paiements/acme-payments/pull/482 | 2026-12-10 | acme-payments | 2.3.0   | refunds.create | remboursement-partiel-25-eur | valeurs limites | amount 2500 centimes, identifiant pay_31Fz9c | Claire      |
    When Inès ouvre l'espace de payments-team
    Then l'entrée de « remboursement-partiel-25-eur » affiche « provenance : trafic de recette »
    And l'espace de payments-team n'affiche ni « 2500 » ni « pay_31Fz9c »

  @AC-03 @happy-path
  Scenario: S3_Un exemple accepté par la règle automatique de payments-team est inscrit « non relu »
    Given la règle automatique de payments-team a accepté, sans personne, l'exemple « refus-devise-inconnue »
    When la PR qui livre « refus-devise-inconnue » s'ouvre
    Then l'espace de payments-team affiche l'entrée de « refus-devise-inconnue » avec « non relu » à la place d'un relecteur

  @AC-01 @happy-path
  Scenario Outline: S4_<cas> : l'entrée de « <exemple> » reste affichée à l'état « <état> » et <livraison>
    Given ces PR de payments-team se sont ouvertes, chacune pour un exemple accepté dans la revue :
      | adresse de la PR                                        | ouverte le | API           | version | opération      | exemple                        | technique       | valeurs du trafic de recette                 | accepté par |
      | https://git.acme.local/paiements/acme-payments/pull/482 | 2026-12-10 | acme-payments | 2.3.0   | refunds.create | remboursement-partiel-25-eur   | valeurs limites | amount 2500 centimes, identifiant pay_31Fz9c | Claire      |
      | https://git.acme.local/paiements/acme-payments/pull/488 |            |               |         |                | remboursement-total-devise-jpy |                 |                                              | Inès        |
    And la forge dit la PR <numéro> <clôture>
    When Foundry relève l'état des PR encore ouvertes le <relevé>
    Then l'entrée de « <exemple> » porte « <entrée> »
    And cette entrée <livraison>

    Examples:
      | cas                          | numéro | clôture            | relevé     | exemple                        | état               | entrée                                                                                                                                                                        | livraison                         |
      | La PR 482 encore ouverte     | 482    | encore ouverte     | 2026-12-10 | remboursement-partiel-25-eur   | PR ouverte         | acme-payments · 2.3.0 · refunds.create · remboursement-partiel-25-eur · valeurs limites · provenance : trafic de recette · relu par Claire · 2026-12-10 · PR 482 · PR ouverte | ne porte pas la mention « livré » |
      | La PR 482 fusionnée          | 482    | fusionnée          | 2026-12-11 | remboursement-partiel-25-eur   | fusionnée          | acme-payments · 2.3.0 · refunds.create · remboursement-partiel-25-eur · valeurs limites · provenance : trafic de recette · relu par Claire · 2026-12-10 · PR 482 · fusionnée  | porte la mention « livré »        |
      | La PR 488 fermée sans fusion | 488    | fermée sans fusion | 2026-12-12 | remboursement-total-devise-jpy | fermée sans fusion | remboursement-total-devise-jpy · relu par Inès · PR 488 · fermée sans fusion                                                                                                  | ne porte pas la mention « livré » |

  @AC-04 @edge-case
  Scenario: S5_Une nouvelle PR du même exemple ajoute une entrée et laisse celle de la PR fusionnée telle quelle
    Given ces PR de payments-team se sont ouvertes, chacune pour un exemple accepté dans la revue :
      | adresse de la PR                                        | ouverte le | API           | version | opération      | exemple                      | technique       | valeurs du trafic de recette                 | accepté par |
      | https://git.acme.local/paiements/acme-payments/pull/482 | 2026-12-10 | acme-payments | 2.3.0   | refunds.create | remboursement-partiel-25-eur | valeurs limites | amount 2500 centimes, identifiant pay_31Fz9c | Claire      |
    And la forge dit la PR 482 fusionnée
    And Foundry a relevé l'état des PR encore ouvertes le 2026-12-11
    When cette PR de payments-team s'ouvre pour une nouvelle version de l'exemple, acceptée dans la revue :
      | adresse de la PR                                        | ouverte le | API           | version | opération      | exemple                      | technique       | valeurs du trafic de recette                 | accepté par |
      | https://git.acme.local/paiements/acme-payments/pull/497 | 2026-12-15 | acme-payments | 2.3.0   | refunds.create | remboursement-partiel-25-eur |                 |                                              | Inès        |
    Then l'espace de payments-team affiche une nouvelle entrée « acme-payments · 2.3.0 · refunds.create · remboursement-partiel-25-eur · relu par Inès · 2026-12-15 · PR 497 · PR ouverte »
    And l'espace de payments-team affiche toujours l'entrée « relu par Claire · 2026-12-10 · PR 482 · fusionnée »
