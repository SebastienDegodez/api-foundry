# Trois parcours dans API Foundry

*[In English](README.md)*

À jouer dans cet ordre, un petit morceau à la fois.

| Parcours | Morceau | Ce qu'il montre |
| --- | --- | --- |
| 1 · Découvrir ses API avec OpenTelemetry | [1.1 Un contrat depuis le trafic](1-discover-with-opentelemetry/1-contract-from-traffic/README.fr.md) | Un service sans contrat en reçoit un |
| | [1.2 Compléter un contrat existant](1-discover-with-opentelemetry/2-complete-a-contract/README.fr.md) | Les écarts entre un contrat et son trafic, une décision par écart |
| | [1.3 Découvrir Arazzo](1-discover-with-opentelemetry/3-arazzo-workflow/README.fr.md) | Un parcours métier trouvé dans les appels, écrit en workflow |
| | [1.4 Les exemples d'une API GraphQL](1-discover-with-opentelemetry/4-graphql-examples/README.fr.md) | Les appels d'une API GraphQL deviennent ses exemples, un par cas |
| 2 · Construire les exemples d'API | [2.1 Sans IA](2-build-examples/1-without-ai/README.fr.md) | Des scénarios Gherkin deviennent des exemples |
| | [2.2 Avec IA](2-build-examples/2-with-ai/README.fr.md) | L'IA comble un trou, une personne relit |
| 3 · Documenter ses API | [3.1 Lire une API et l'essayer](3-document-your-apis/1-read-and-try/README.fr.md) | Une page par API, ses exemples, un essai sur le mock |
| | [3.2 Générer le client d'une API](3-document-your-apis/2-generate-a-client/README.fr.md) | Le client .NET en une commande |

## Faire une démo

```bash
bash samples/docker-compose/demo.sh reset   # avant chaque démo : tout est remis à neuf
bash samples/docker-compose/demo.sh 1 fr    # parcours 1, 2 ou 3, en français
```

Chaque étape dit quoi faire, ouvre l'écran, contrôle ce que vous devez voir (en anglais), puis attend Entrée. Lancez un premier reset
bien avant la démo : il construit toutes les images, ce qui prend quelques minutes la première fois.

## Bon à savoir

- Il faut Docker avec un Docker Compose récent, `curl` et `jq`. Pour un seul morceau, lancez son `play.sh`.
- Utilisateurs : `nadia`, `karim` ou `ada` (administratrice), mot de passe `<nom>-password`. La langue de la page se choisit
  dans le menu du compte, au bout de la barre du haut.
- `q` arrête un script. `OPEN=0` n'ouvre pas le navigateur. `AUTO=1` joue tout sans attendre.
- Les morceaux du parcours 1 relancent l'API de Foundry : le trafic qu'elle garde est en mémoire.
- Aucune forge git n'est simulée : là où la page ouvrirait une pull request, vous téléchargez le fichier.
- Port 8090 ou 8091 déjà pris ? Le suivant libre est utilisé (`GREENHOUSE_PORT`, `UNDERWRITING_PORT` pour choisir).
