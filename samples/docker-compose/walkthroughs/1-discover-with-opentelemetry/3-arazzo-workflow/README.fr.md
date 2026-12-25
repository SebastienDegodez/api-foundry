# 1.3 · Découvrir Arazzo

Arazzo décrit comment les opérations d'une API s'enchaînent. Des conseillers en assurance utilisent Underwriting cases :
ouvrir un dossier, valider ses données, décider. Foundry trouve ce parcours dans le trafic et l'écrit en workflow
Arazzo.

```bash
GUIDE_LANG=fr bash samples/docker-compose/walkthroughs/1-discover-with-opentelemetry/3-arazzo-workflow/play.sh
```

## 1. Démarrer

Le script relance l'API de Foundry : aucun trafic n'est encore gardé.

## 2. Lire le contrat

[underwriting-cases-1.0.0.yaml](../../../contracts/underwriting-cases-1.0.0.yaml) a quatre opérations. Ses liens disent
que `caseId` vient de la réponse de `createUnderwritingCase`. Ses exemples nommés racontent un seul dossier, UW-1002.

## 3. Démarrer le service de souscription

Un petit service .NET qui réalise le contrat. Il envoie ses traces directement à Foundry.

## 4. Laisser travailler les conseillers

[advisor.sh](../../../underwriting/advisor.sh) joue deux tours de cinq entreprises. Chaque session porte son propre
en-tête `x-correlation-id` : Foundry s'en sert pour regrouper les appels. Une entreprise inconnue saute la revue des
données.

## 5. Construire le workflow

Connectez-vous en tant que `karim` (mot de passe `karim-password`), ouvrez **Workflows** et choisissez
**Construire depuis le trafic**.

- **Contrat (OpenAPI)** : le fichier de l'étape 2.
- **En-tête de corrélation** : `x-correlation-id`.
- Décochez **Se rabattre sur trace_id quand l'en-tête manque**.

Cliquez sur **Construire les workflows depuis le trafic**. Vous voyez un workflow de cinq étapes, trouvé dans 8
sessions, et une variante plus courte trouvée dans 2 sessions.

## 6. Le télécharger

Cliquez sur **Prévisualiser**, puis **Télécharger le .arazzo.yaml**. Les lectures répétées d'un dossier sont devenues
une seule étape, et `caseId` passe de la première étape aux autres.

## Bon à savoir

- Le trafic trouve le parcours. Une personne ajoute ce qu'il ne montre pas : reprises, critères de succès, cas d'erreur.
- La même API a un workflow écrit à la main dans le projet `arazzo-insurance-demo` : ses cinq étapes sont les mêmes.
- **Tutoriel** › **Enchaîner les opérations avec Arazzo** montre le même chemin dans la page.
