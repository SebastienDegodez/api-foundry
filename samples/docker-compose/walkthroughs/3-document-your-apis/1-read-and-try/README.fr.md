# 3.1 · Lire une API et l'essayer

Un développeur a besoin d'Underwriting cases et ne l'a jamais vue. Le portail donne une page par API : ses opérations,
ses exemples relus par l'équipe, un essai sur le mock, et le même contenu pour un agent IA.

```bash
GUIDE_LANG=fr bash samples/docker-compose/walkthroughs/3-document-your-apis/1-read-and-try/play.sh
```

## 1. Démarrer

Le script démarre Foundry, Keycloak et Microcks s'ils ne tournent pas.

## 2. Trouver l'API

Connectez-vous en tant que `karim` (mot de passe `karim-password`) et ouvrez **Catalogue**. Chaque carte dit le type
de l'API, son équipe et sa version. Ouvrez la carte `Underwriting cases`. **Qualité des API**, sous la barre du haut, met les API
côte à côte.

## 3. Lire une opération

Cliquez sur `POST /underwriting-cases`. Vous voyez ses champs avec leurs règles, puis **Exemples relus et livrés** : une
requête et sa réponse, avec la personne qui les a relues. La page est faite depuis le contrat, personne ne l'écrit à la
main.

## 4. L'essayer sur le mock

À droite, cliquez sur **Essayer**. Le panneau **Essayer sur le mock** s'ouvre avec l'exemple `atelier-durand`. Cliquez
sur **Essayer** dans le panneau : le mock répond 202 avec le dossier UW-1002. Aucun vrai système n'est appelé.

## 5. La donner à un agent

Cliquez sur **Copier le contexte pour un agent** : l'opération, ses règles, ses exemples et l'adresse du mock, en
Markdown. Sous **Connecter un agent** › **Voir ce que l'agent peut faire**, le lien vers `llms.txt` liste toutes les API pour un agent.

## Bon à savoir

- Les exemples relus de cette API sont des
  [données de démonstration](../../../delivered-examples/underwriting-cases.jsonl) : en vrai, ils apparaissent quand
  l'équipe fusionne une pull request ouverte depuis **Revue**.
- Après le parcours 1, l'onglet **Qualité** de l'API montre aussi le trafic des conseillers.
- **Tutoriel** › **Découvrir une API** montre le même chemin dans la page.
