# 1.4 · Les exemples d'une API GraphQL

Claims graph est une API GraphQL : une seule adresse, et chaque client demande ses propres champs. Foundry retrouve dans les
traces la requête, ses arguments et la réponse, et propose un exemple par cas.

```bash
GUIDE_LANG=fr bash samples/docker-compose/walkthroughs/1-discover-with-opentelemetry/4-graphql-examples/play.sh
```

## 1. Démarrer

Le script relance l'API de Foundry : aucun trafic gardé pour l'instant.

## 2. Lire le schéma

[claims-graph-1.0.0.graphql](../../../contracts/claims-graph-1.0.0.graphql) est dans Microcks, avec ses requêtes et sa mutation.

## 3. Envoyer les appels enregistrés

[claims-graph-session.otlp.json](../../../traffic/claims-graph-session.otlp.json) contient sept appels, comme le service
`claims-graph` les enverrait : quatre sinistres lus, un déclaré deux fois, et un appel envoyé sans le corps de sa requête.

## 4. Voir les candidats

Connectez-vous en tant que `karim` (mot de passe `karim-password`) et ouvrez **Réglages** › **Sources**. Claims graph a cinq
candidats sur deux opérations. Dessous, un appel n'a pas été lu : la page dit pourquoi, et quels attributs envoyer.

## 5. Relire les exemples

Cliquez sur **Ouvrir les candidats**. Un sinistre décidé, un déclaré, un qui n'existe pas (`null`), un refusé (`FORBIDDEN`),
et une mutation : cliquez sur **Accepter** pour chacun, puis livrez-les comme ceux d'une API REST.

## Ce que votre service doit envoyer

Deux attributs sur le span de `POST /graphql`. La requête et ses variables sont dans le premier :

```text
http.request.body.content   {"query":"query($n: String) { claim(number: $n) { number status } }","variables":{"n":"CLM-2026-0011"}}
http.response.body.content  {"data":{"claim":{"number":"CLM-2026-0011","status":"DECIDED"}}}
```

- OpenTelemetry n'enregistre pas les corps de lui-même : le service les écrit, comme le fait [BodyCapture.cs](../../../greenhouse/BodyCapture.cs).
- Le service masque ses valeurs sensibles avant de les envoyer.
- Foundry ne copie jamais la requête d'un client : elle écrit celle de l'exemple à partir du schéma.
