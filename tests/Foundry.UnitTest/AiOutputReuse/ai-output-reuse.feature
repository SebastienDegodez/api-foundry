@ai-output-reuse
Feature: Une sortie de l'IA déjà écrite n'est régénérée que sur demande

  Lina, testeuse de la Claims API, garde d'une génération à l'autre les valeurs que l'IA a proposées, pour obtenir des
  fichiers stables et ne pas repayer l'IA (story #200, EP-008-S05, E1.7). Seule une demande explicite, ou une
  opération changée, fait rappeler l'IA.

  Background:
    Given l'espace de Lina, claims-team, a la graine 4211 et autorise l'IA « copilot-cli »
    And l'instance de Lina active Copilot CLI avec le modèle « gpt-4.1 »
    And l'équipe de Lina versionne le skill « claims-tone » au commit « a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e4 » avec « motif : un phénomène météo »
    And la Claims API 0.9 où « déclarer un sinistre » envoie un « amount » et « estimer un sinistre » un « motif », sans exemple
    And l'IA propose 120.00 pour « amount » et « "Grêle" » pour « motif »
    And Lina a généré les exemples de la Claims API 0.9

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Lina régénère avec la même graine et retrouve les valeurs de l'IA sans nouvel appel
    Given l'IA proposerait désormais 450.00 pour « amount » et « "Tempête" » pour « motif »
    When Lina génère à nouveau sans demander l'IA
    Then la valeur « amount » de « déclarer un sinistre » vaut 120.00
    And la valeur « motif » de « estimer un sinistre » vaut "Grêle"
    And l'IA n'a été appelée qu'une fois

  @AC-02 @happy-path
  Scenario: S2_Lina demande à régénérer l'IA et obtient de nouvelles valeurs, l'appel tracé au journal
    Given l'IA proposerait désormais 450.00 pour « amount » et « "Tempête" » pour « motif »
    When Lina génère à nouveau en demandant l'IA
    Then la valeur « amount » de « déclarer un sinistre » vaut 450.00
    And la valeur « motif » de « estimer un sinistre » vaut "Tempête"
    And la valeur « amount » vient de l'IA « copilot-cli » au modèle « gpt-4.1 »
    And le journal de claims-team trace le dernier appel comme une régénération demandée

  @AC-03 @edge-case
  Scenario: S3_Lina change le contrat de « estimer un sinistre » et seule sa valeur est redemandée
    Given l'IA proposerait désormais 450.00 pour « amount » et « "Tempête" » pour « motif »
    And le contrat limite désormais « motif » de « estimer un sinistre » à 40 caractères
    When Lina génère à nouveau sans demander l'IA
    Then l'IA n'a été redemandée que pour « motif » de « estimer un sinistre »
    And la valeur « motif » de « estimer un sinistre » vaut "Tempête"
    And la valeur « amount » de « déclarer un sinistre » vaut 120.00

  @AC-01 @edge-case
  Scenario: S4_Lina change un skill de son équipe et l'IA est redemandée avec sa nouvelle version
    Given l'IA proposerait désormais 450.00 pour « amount » et « "Tempête" » pour « motif »
    And l'équipe de Lina versionne le skill « claims-tone » au commit « 0b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6f7a8b9c » avec « motif : un phénomène naturel »
    When Lina génère à nouveau sans demander l'IA
    Then la valeur « amount » de « déclarer un sinistre » vaut 450.00
    And la valeur « motif » de « estimer un sinistre » vaut "Tempête"
    And l'IA a été appelée deux fois

  @AC-01 @edge-case
  Scenario: S5_Un commit de l'équipe qui laisse le skill tel quel ne fait pas redemander l'IA
    Given l'IA proposerait désormais 450.00 pour « amount » et « "Tempête" » pour « motif »
    And l'équipe de Lina versionne le skill « claims-tone » au commit « 0b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6f7a8b9c » avec « motif : un phénomène météo »
    When Lina génère à nouveau sans demander l'IA
    Then la valeur « amount » de « déclarer un sinistre » vaut 120.00
    And la valeur « motif » de « estimer un sinistre » vaut "Grêle"
    And l'IA n'a été appelée qu'une fois

  @AC-02 @error-path
  Scenario: S6_Une régénération à laquelle l'IA ne répond pas n'efface pas les valeurs déjà écrites
    Given l'IA « copilot-cli » ne répond plus
    When Lina génère à nouveau en demandant l'IA
    And Lina génère à nouveau sans demander l'IA
    Then la valeur « amount » de « déclarer un sinistre » vaut 120.00
    And la valeur « motif » de « estimer un sinistre » vaut "Grêle"

  @AC-02 @edge-case
  Scenario: S7_Le journal retient le modèle qui a répondu, pas celui que l'instance a activé
    Given l'IA proposerait désormais 450.00 pour « amount » et « "Tempête" » pour « motif »
    And Copilot CLI répond désormais avec le modèle « gpt-4.1-mini »
    When Lina génère à nouveau en demandant l'IA
    Then le journal de claims-team trace le dernier appel au modèle « gpt-4.1-mini »
