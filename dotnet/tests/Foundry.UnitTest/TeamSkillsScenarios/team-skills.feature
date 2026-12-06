@team-skills
Feature: Les skills et agents de l'entreprise et de l'équipe guident l'IA, et chaque valeur cite le sien

  Karim, développeur de l'Order API, fait appliquer à la génération les skills et agents de son entreprise et de son
  équipe, versionnés dans .foundry/skills/, pour que les règles de la maison guident l'IA quand elle comble un manque
  (story #88, E4.1). Un skill n'agit qu'à travers l'IA ; un skill mal formé est écarté, en nommant son fichier.

  Background:
    Given l'instance active l'IA « copilot-cli » avec le modèle « gpt-4.1 » pour tous les espaces
    And l'API Order où « créer un contrat » envoie un « contractNumber » et un « paymentReference » sans exemple ni dictionnaire

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Le skill d'entreprise acme-contract-numbers donne le numéro de contrat au format maison et la valeur le cite
    Given l'espace payments-team, graine 4211, fait combler ses manques par l'IA « copilot-cli »
    And l'entreprise versionne le skill « acme-contract-numbers » : « Numéros de contrat au format maison » avec la consigne « contractNumber : CT-AAAA-NNNNNN »
    And l'IA propose "CT-2026-000123" pour « contractNumber » en citant le skill « acme-contract-numbers »
    When Karim génère les exemples de l'Order API
    Then l'exemple de « créer un contrat » envoie « contractNumber » = "CT-2026-000123"
    And la valeur de « contractNumber » a pour origine « ai copilot-cli gpt-4.1 skill acme-contract-numbers »
    And l'IA a reçu le skill « acme-contract-numbers » avec sa description et sa consigne

  @AC-02 @happy-path
  Scenario: S2_Après la PR qui modifie payments-iban-rules, la génération suivante applique la nouvelle version et cite son commit
    Given l'espace payments-team, graine 4211, fait combler ses manques par l'IA « copilot-cli »
    And l'équipe versionne au commit « 0b1c2d3e4f5a69788796a5b4c3d2e1f00a1b2c3d » le skill « payments-iban-rules » : « Références de paiement » avec la consigne « paymentReference : PAY-FR- puis 8 chiffres »
    And l'IA propose "PAY-FR-12345678" pour « paymentReference » en citant le skill « payments-iban-rules »
    And Karim a généré les exemples de l'Order API
    And la PR #212 change le skill « payments-iban-rules » au commit « a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e4 » avec la consigne « paymentReference : PAY-EU- puis 8 chiffres »
    And l'IA propose "PAY-EU-12345678" pour « paymentReference » en citant le skill « payments-iban-rules »
    When Karim relance la génération de l'Order API
    Then l'IA a reçu la consigne « paymentReference : PAY-EU- puis 8 chiffres » du skill « payments-iban-rules »
    And l'exemple de « créer un contrat » envoie « paymentReference » = "PAY-EU-12345678"
    And la valeur de « paymentReference » a pour origine « ai copilot-cli gpt-4.1 skill payments-iban-rules@a41f9c2 »

  @AC-03 @error-path
  Scenario: S3_Le skill broken-skill sans description est écarté avec son fichier, la génération continue avec les deux autres
    Given l'espace payments-team, graine 4211, fait combler ses manques par l'IA « copilot-cli »
    And l'entreprise versionne le skill « acme-contract-numbers » : « Numéros de contrat au format maison » avec la consigne « contractNumber : CT-AAAA-NNNNNN »
    And l'équipe versionne au commit « a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e4 » le skill « payments-iban-rules » : « Références de paiement » avec la consigne « paymentReference : PAY-FR- puis 8 chiffres »
    And l'équipe versionne le skill « broken-skill » sans description
    And l'IA propose "CT-2026-000123" pour « contractNumber » en citant le skill « acme-contract-numbers »
    When Karim consulte les skills de son espace
    Then le skill est refusé avec le fichier « .foundry/skills/broken-skill/SKILL.md » et la raison « SkillDescriptionMissing »
    And les skills retenus sont « acme-contract-numbers, payments-iban-rules »
    When Karim génère les exemples de l'Order API
    Then l'IA a reçu les skills « acme-contract-numbers, payments-iban-rules »
    And l'exemple de « créer un contrat » envoie « contractNumber » = "CT-2026-000123"

  @AC-03 @error-path
  Scenario: S4_Un skill qui donne une valeur à un nom de secret est écarté et n'est jamais envoyé à l'IA
    Given l'espace payments-team, graine 4211, fait combler ses manques par l'IA « copilot-cli »
    And l'équipe versionne le skill « leaky-skill » : « Accès au fournisseur » avec la consigne « apiKey: sk-live-4242 »
    When Karim consulte les skills de son espace
    Then le skill est refusé avec le fichier « .foundry/skills/leaky-skill/SKILL.md » et la raison « SkillHoldsSecret »
    When Karim génère les exemples de l'Order API
    Then aucune consigne envoyée à l'IA ne contient « sk-live-4242 »

  @AC-01 @edge-case
  Scenario: S5_Une valeur qui cite un skill inconnu reste une valeur de l'IA sans skill
    Given l'espace payments-team, graine 4211, fait combler ses manques par l'IA « copilot-cli »
    And l'entreprise versionne le skill « acme-contract-numbers » : « Numéros de contrat au format maison » avec la consigne « contractNumber : CT-AAAA-NNNNNN »
    And l'IA propose "CT-2026-000123" pour « contractNumber » en citant le skill « invented-skill »
    When Karim génère les exemples de l'Order API
    Then la valeur de « contractNumber » a pour origine « ai copilot-cli gpt-4.1 »

  @AC-01 @happy-path
  Scenario: S6_Le journal des appels IA nomme les skills envoyés et leur commit
    Given l'espace payments-team, graine 4211, fait combler ses manques par l'IA « copilot-cli »
    And l'entreprise versionne le skill « acme-contract-numbers » : « Numéros de contrat au format maison » avec la consigne « contractNumber : CT-AAAA-NNNNNN »
    And l'équipe versionne au commit « a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e4 » le skill « payments-iban-rules » : « Références de paiement » avec la consigne « paymentReference : PAY-FR- puis 8 chiffres »
    When Karim génère les exemples de l'Order API
    Then le journal de l'appel IA nomme le skill « acme-contract-numbers, payments-iban-rules@a41f9c2 »

  @edge-case
  Scenario: S7_Sans IA, les skills ne sont pas lus et la génération reste complète
    Given l'espace claims-team, graine 217, n'utilise aucune IA
    And l'entreprise versionne le skill « acme-contract-numbers » : « Numéros de contrat au format maison » avec la consigne « contractNumber : CT-AAAA-NNNNNN »
    When Karim génère les exemples de l'Order API
    Then aucune question n'est posée à l'IA
    And les skills de l'espace ne sont pas lus
