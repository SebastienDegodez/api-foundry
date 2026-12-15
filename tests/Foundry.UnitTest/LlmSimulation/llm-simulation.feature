@llm-simulation
Feature: Simuler le LLM de son application avec des APIExamples

  Karim, développeur de l'Order API, obtient des APIExamples pour chaque opération du contrat d'une API compatible
  OpenAI, que Microcks sert à la place du modèle, afin de tester son application qui appelle un LLM de façon
  reproductible et sans payer chaque appel au modèle (story #83, EP-001-S09). Ce que le LLM simulé répond est prouvé
  sur le contrat de référence par les tests d'intégration de foundry-app, en appelant Microcks après l'import des
  exemples générés : chaque réponse servie est conforme au schéma du contrat.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim obtient un exemple nominal pour chaque opération du contrat compatible OpenAI
    Given le contrat compatible OpenAI « OpenAI-compatible API 1.0.0 » avec la complétion de chat, les embeddings et la liste des modèles
    And la complétion de chat déclare le message « Bonjour » du rôle « user » et la réponse « Bonjour, que puis-je faire pour vous ? » du rôle « assistant » avec le finish_reason « stop »
    And les embeddings déclarent pour « commande C-1042 » un vecteur de 1536 nombres
    And la liste des modèles déclare le modèle « gpt-4o-mini »
    When Karim génère les exemples du contrat compatible OpenAI
    Then chaque opération du contrat compatible OpenAI reçoit un exemple nominal
    And l'exemple nominal de la complétion de chat envoie le message « Bonjour » du rôle « user » et répond « Bonjour, que puis-je faire pour vous ? » du rôle « assistant » avec le finish_reason « stop »
    And l'exemple nominal des embeddings répond pour « commande C-1042 » un vecteur de 1536 nombres
    And l'exemple nominal de la liste des modèles répond le modèle « gpt-4o-mini »

  # #626 : la 429 ne tient à aucune requête que le contrat définit (un quota dépend des appels passés, pas de la requête).
  # Sa requête serait la nominale : Microcks ne la servirait jamais. Elle n'est plus générée, et le rapport de la
  # génération d'un pipeline la signale, à relire.
  @AC-02 @edge-case
  Scenario: S2_Karim n'obtient pas d'exemple de la réponse « quota dépassé » du fournisseur, qu'aucune requête du contrat ne déclenche
    Given le contrat compatible OpenAI « OpenAI-compatible API 1.0.0 » dont la complétion de chat déclare la réponse 429 « quota dépassé »
    When Karim génère les exemples du contrat compatible OpenAI
    Then aucun exemple de la complétion de chat ne reproduit la réponse 429
    And la complétion de chat garde son exemple nominal

  @AC-03 @edge-case
  Scenario: S3_Karim n'obtient aucun exemple de streaming que le contrat ne décrit pas
    Given le contrat compatible OpenAI « OpenAI-compatible API 1.0.0 » dont la complétion de chat reçoit une demande en streaming (« stream » à true) sans que le contrat décrive le flux
    When Karim génère les exemples du contrat compatible OpenAI
    Then aucun exemple de streaming n'est produit pour la complétion de chat
    And le rapport signale « réponse en streaming non prise en charge : le contrat ne décrit pas le flux » pour la complétion de chat
