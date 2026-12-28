# 3.2 · Générer le client d'une API

La page d'une API donne aussi la commande qui écrit son client .NET. Le code va dans le dépôt du développeur et appelle
d'abord le mock : il commence avant que la vraie API soit prête.

```bash
GUIDE_LANG=fr bash samples/docker-compose/walkthroughs/3-document-your-apis/2-generate-a-client/play.sh
```

## 1. Démarrer

Le script démarre Foundry, Keycloak et Microcks s'ils ne tournent pas.

## 2. Copier la commande

Connectez-vous en tant que `karim` (mot de passe `karim-password`), ouvrez **Catalogue**, cliquez sur **Opérations** sur
la carte `Underwriting cases`, puis sur l'onglet **SDK**. Cliquez sur **Copier la commande**.

## 3. Générer le client

Le script lance cette commande dans un conteneur, dans le dossier `samples/docker-compose/out` qui tient lieu de dépôt du
développeur. Le premier passage construit le conteneur.

## 4. Regarder le code

`UnderwritingCasesClient.cs` est le point d'entrée. Chaque opération a son constructeur de requête et chaque schéma sa
classe. Le fichier `kiota-lock.json` garde la version du contrat : la même commande redonne le même code.

## Bon à savoir

- `--ops createUnderwritingCase` ne génère que les opérations que vous appelez.
- Chaque langage de Kiota a sa carte et sa commande : prenez celle de votre projet, avec son `--lang`. Une image publiée
  porte les preuves de .NET, Python et Java ; celle que cet exemple construit depuis le code n'en porte aucune : chaque carte
  dit « Pas encore éprouvé par Foundry ».
- Votre entreprise n'en accepte que certains ? Démarrez avec `FOUNDRY_CLIENTS_LANGUAGES=csharp,typescript` : l'onglet ne montre
  que ces deux-là, et la commande refuse les autres.
