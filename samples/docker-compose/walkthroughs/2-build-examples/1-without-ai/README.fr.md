# 2.1 · Construire les exemples sans IA

Claims API est dans Microcks sans aucun exemple. L'équipe sinistres écrit ses scénarios en Gherkin : Foundry transforme
chaque ligne de leurs tableaux en exemple nommé de l'API. Aucune IA n'est utilisée.

```bash
GUIDE_LANG=fr bash samples/docker-compose/walkthroughs/2-build-examples/1-without-ai/play.sh
```

## 1. Démarrer

Le script démarre Foundry, Keycloak et Microcks s'ils ne tournent pas.

## 2. Lire le contrat

[claims-api-1.0.yaml](../../../contracts/claims-api-1.0.yaml) a trois opérations : déclarer un sinistre, le lire, le
clore. Il a des contraintes, mais aucun exemple.

## 3. Lire les scénarios

Dans [claims.feature](claims.feature), une étiquette nomme l'opération de chaque scénario. Chaque ligne d'un tableau est
un exemple, chaque colonne donne sa valeur au champ du même nom.

## 4. Générer

Connectez-vous en tant que `karim` (mot de passe `karim-password`) et ouvrez **Exemples**. Gardez
**Exemples depuis un contrat**. Dans la liste **API importée dans Microcks**, choisissez `Claims API 1.0`. Déposez
`claims.feature` sous les scénarios, puis cliquez sur **Générer les exemples**.

## 5. Lire la revue

Vous voyez cinq exemples, un par ligne. Chaque valeur dit d'où elle vient : `gherkin` pour une case du tableau,
`contrat` pour un champ énuméré, `générateur` pour le reste.

## 6. Décider

Cliquez sur **Accepter** pour chaque exemple, ou **Rejeter** en disant pourquoi. **Prévisualiser** lance les contrôles.
Ensuite **Approuver** et **Télécharger le ZIP** : Microcks peut importer ces exemples.

## Bon à savoir

- Le contrat a le dernier mot : `kind`, `outcome` et `status` sont énumérés, donc les scénarios ne les donnent pas.
- **Tutoriel** › **Livrer des exemples depuis un contrat** montre le même chemin dans la page.
