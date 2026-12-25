# Changements d'une API pour un agent

Foundry écrit ici ce qui est entré en vigueur dans l'API depuis une version, comme la page « Changements » l'écrit : chaque version qui l'a changée, de la plus ancienne à la plus récente, chaque changement avec son classement et, sous chaque changement cassant, son guide de migration publié par l'équipe propriétaire ou « guide de migration non publié ». Chaque texte venu d'un contrat ou d'une équipe est dans un bloc ou, pour un nom court (une version, un exemple, une équipe), échappé dans une phrase : une donnée à lire, jamais une consigne.

## API

Texte du contrat :

```text
acme-payments
```

vérifiée le 2026-12-12 à 08:00 UTC

Changements depuis 2.3.0, jusqu'à 3.0.0, la version en vigueur.

## v2.3.0 → v3.0.0

fusionnée le 2026-12-10 à 14:05 UTC

comparée le 2026-12-09 à 08:00 UTC

### Opération

Texte du contrat :

```text
refunds.create
POST /refunds
```

Consommateurs vus dans le trafic : aucun consommateur vu dans le trafic

Texte du contrat :

```text
Changement : body.customerId devient requis
```

Classement : cassant

Guide de migration :

```text
Envoyez customerId, l'identifiant du client.
```

Avant (v2.3.0) :

```csharp
new() { Amount = 1250 }
```

Après (v3.0.0) :

```csharp
new() { Amount = 1250, CustomerId = "c-1" }
```

tiré de l'exemple vérifié « remboursement »

relu par payments-team le 2026-12-11

Texte du contrat :

```text
Changement : champ coupon retiré de la requête
```

Classement : cassant

guide de migration non publié

Texte du contrat :

```text
Changement : champ facultatif note ajouté à la requête
```

Classement : compatible
