---
applyTo: "src/**/*.cs"
description: Règles d'architecture — use cases, contextes et CQS (Clean Architecture, Evans, Vernon, Fowler)
---

# Règles d'architecture : use cases, contextes, CQS

Ces règles sont des contraintes, pas des suggestions. En cas de doute, ne pas contourner : poser la question.

## 1. Règle de dépendance (Martin, Clean Architecture)

- `Domain` ← `Application` ← `Infrastructure` / `Api` / `Cli`. Les dépendances pointent vers l'intérieur, jamais l'inverse.
- Les ports (interfaces `I…Gateway`, ports de lecture) appartiennent à `Application`. Le repository qui charge et enregistre un agrégat (`I<Agrégat>Repository`) reste dans `Domain`, à côté de l'agrégat. Leurs implémentations vivent dans `Infrastructure`.

## 2. Un use case est un point d'entrée, pas une brique

- Un use case = une intention = une **Command** ou une **Query** (CQS, Meyer ; Fowler).
- Un use case ne dépend **jamais** d'un autre use case : ni injecté, ni instancié (`new XxxUseCase(...)` interdit), ni indirectement.
- Logique partagée : la remonter dans le **domaine** (entité, value object, domain service) ou dans un **service applicatif** qui n'est pas un use case (Fowler, Service Layer ; Evans, Services).
- Enchaîner plusieurs étapes : soit l'adapter d'entrée (Api, Cli) séquence les use cases, soit un use case orchestrateur dépend uniquement de **ports et de services applicatifs**.
- La couche Application reste mince : coordination, transaction, ports. Aucune règle métier (Evans ; Fowler, Anemic Domain Model).

## 3. Un contexte lit un autre contexte via son API publiée

Vocabulaire : Context Map (Evans, Vernon IDDD ch. 3).

- **Amont** : expose un projet `<Contexte>.Contracts` = Open Host Service + Published Language.
  - uniquement des **queries**, des DTOs et des événements publiés ;
  - aucune entité du domaine ;
  - aucune dépendance sortante.
- **Aval** : définit un port dans son propre `Application` (langage de l'aval). L'adapter dans `Infrastructure` appelle `Contracts` et **traduit** vers le modèle de l'aval : c'est l'Anti-Corruption Layer (Evans ; Vernon ch. 13).
- Interdit depuis un autre contexte : appeler un use case, un gateway, un repository, une table ou un type `internal` de l'amont (Fowler, Integration Database).

## 4. CQS entre contextes

- **Lecture** : query synchrone via `Contracts`. Sans effet de bord.
- **Écriture** : une command ne modifie que **son** contexte, et un seul agrégat par transaction (Vernon ch. 10). Les autres agrégats sont référencés par identité.
- Réaction d'un autre contexte : **domain event** (Vernon ch. 8, 13). Le contexte cible réagit avec son propre handler, en cohérence à terme. Aucun appel direct.
- Une command reçoit son identifiant (on le connaît déjà) et ne renvoie rien. Une query ne modifie rien.

## 5. Visibilité (monolithe modulaire, même solution)

- Tout est `internal` dans un contexte, sauf `Contracts`.
- Câblage dans le Host : une méthode `Add<Contexte>Module()` par contexte.

## 6. Garde-fous exécutables

Ajouter ou maintenir ces tests d'architecture (NetArchTest ou ArchUnitNET), dans `tests/.../Architecture/` :

- aucun `*UseCase` ne référence un autre `*UseCase` (même transitivement) ;
- `Domain` ne référence rien d'autre que lui-même ;
- `Application` ne référence pas `Infrastructure` ;
- un contexte ne référence un autre contexte que via `*.Contracts` ;
- `*.Contracts` ne référence aucun autre projet.

Approche ATDD : écrire d'abord le test d'acceptation du use case, puis le code qui le fait passer.

## 7. Exemple : un orchestrateur qui avait besoin de plusieurs use cases

Avant (interdit) :

```csharp
public sealed class RunPipelineGenerationUseCase
{
    private readonly InspectContractUseCase inspect;
    private readonly CheckDeliveryUseCase check;
    public RunPipelineGenerationUseCase(IContractReaderGateway reader, IProposalRepository proposals, DeliveryGate gate)
    {
        inspect = new InspectContractUseCase(reader);        // use case → use case
        check   = new CheckDeliveryUseCase(proposals, gate);
    }
}
```

Après : l'orchestrateur et les use cases unitaires partagent des services applicatifs.

```csharp
// Application : le service porte la logique, le use case unitaire la délègue
public sealed class ContractInspection(IContractReaderGateway reader) { /* logique */ }
public sealed class DeliveryVerdicts(IProposalRepository proposals, DeliveryGate gate) { /* logique */ }

public sealed class InspectContractUseCase(ContractInspection inspection)
{ public ContractOverview Handle(InspectContractQuery q) => inspection.Inspect(q.Contract); }

public sealed class RunPipelineGenerationUseCase(ContractInspection inspection, DeliveryVerdicts verdicts /* … */)
{ /* appelle des services applicatifs, jamais un *UseCase */ }
```

## Références

- Evans, *Domain-Driven Design* : Bounded Context, Context Map, Open Host Service, Published Language, Anti-Corruption Layer, Services.
- Vernon, *Implementing Domain-Driven Design* : ch. 3 (Context Maps), ch. 8 (Domain Events), ch. 10 (Aggregates), ch. 13 (Integrating Bounded Contexts).
- Fowler : *PoEAA* (Service Layer), bliki *Integration Database*, bliki *Anemic Domain Model*, bliki *CommandQuerySeparation*.
- Martin, *Clean Architecture* : règle de dépendance, use cases (interactors).
- Meyer, *Object-Oriented Software Construction* : CQS.
