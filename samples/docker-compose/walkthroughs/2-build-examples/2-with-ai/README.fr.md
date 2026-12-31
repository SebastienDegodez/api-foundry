# 2.2 · Construire les exemples avec IA

Un contrat demande un prix et n'en dit rien de plus. Sans IA, une règle comble le trou avec un nombre que
le contrat permet, plausible ou non. Avec l'IA, l'exemple reçoit un prix plausible, et une personne doit le relire.

L'IA est simulée par Microcks : pas de compte, pas de clé, toujours la même réponse.

```bash
GUIDE_LANG=fr bash samples/docker-compose/walkthroughs/2-build-examples/2-with-ai/play.sh
```

## 1. Démarrer

Le script démarre Foundry, Keycloak et Microcks s'ils ne tournent pas.

## 2. Lire le trou

[pastry-ai-gap.yaml](../../../uploads/pastry-ai-gap.yaml) donne un exemple pour `name`. Pour `price`, seulement un
minimum de 0,50.

## 3. Générer sans IA

L'équipe de `karim` n'a pas d'IA. Connectez-vous en tant que `karim` (mot de passe `karim-password`) et ouvrez
**Exemples**. Donnez le fichier de l'étape 2 comme contrat, puis cliquez sur **Générer les exemples**. Le prix est `1.00`
et son origine est `générateur`.

## 4. Générer avec IA

L'équipe de `nadia` a droit à l'IA. Connectez-vous en tant que `nadia` (mot de passe `nadia-password`) et faites
pareil avec le même fichier. Le prix est maintenant `12.50`, son origine est **IA**, et l'exemple indique
**Généré par l'IA, à relire**.

## 5. Relire ce que l'IA a écrit

Le score est de 0,70, sous le seuil 0,80 de l'équipe : rien n'est accepté sans une personne. **Accepter** l'exemple,
**Corriger** le prix, ou **Régénérer l'IA** pour redemander.

## Bon à savoir

- L'IA ne remplit que ce que le contrat, les scénarios, les dictionnaires et les valeurs observées ont laissé vide.
- Un administrateur choisit les équipes qui y ont droit : ici `FOUNDRY_AI_OPENAI_SPACES` dans
  [compose.yaml](../../../compose.yaml).
