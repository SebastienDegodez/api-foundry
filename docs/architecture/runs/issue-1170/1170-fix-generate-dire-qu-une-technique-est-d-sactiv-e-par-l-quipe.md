<!-- skraft-architecture-brief:v1
{"version":1,"issue":1170,"forge":"github","repository":"sebastiendegodez/api-foundry","bodySha256":"60a7a540e33b05e1edab7178fd8c2b138ce304ba197650be2e378350e8206556","components":["foundry","webui"],"criteria":[{"id":"AC-01","components":["foundry","webui"],"adrs":[]},{"id":"AC-02","components":["foundry"],"adrs":[]},{"id":"AC-03","components":["foundry","webui"],"adrs":[]}],"adrs":[],"documents":["docs/architecture/context-map.md","docs/architecture/design.md","docs/architecture/proposal.md","docs/domain/event-model/algorithm-catalogue/README.md"]}
-->

## Context

- Test design : nomme dans le brouillon de proposition les techniques choisies qu'il n'a pas exécutées parce que l'équipe les a désactivées, et répond à l'écran « Générer » sur l'état des algorithmes. Il lit `DisabledAlgorithms` de Team context, qui ne change pas.
- Proposal and decision : porte et affiche une note de proposition de plus, sans nouvelle règle ni nouvel état.

## Use cases

- `GenerateExamples` (modifiée, par tous les chemins qui conçoivent avec des techniques choisies : contrat fourni, API importée, contrat d'un dépôt, pipeline) : la sélection des techniques permet aussi de nommer celles qu'elle écarte, à partir de `AlgorithmCatalog`, `Technique` et `DisabledAlgorithms`. La même règle du domaine écarte et nomme. Le brouillon reçoit, à côté des notes déjà produites, une note de proposition `DisabledTechnique` (new) par technique écartée, une seule fois et dans l'ordre de sélection, avec le code de la technique en paramètre. Aucune technique écartée : aucune note. Les interfaces existantes suffisent ; aucun événement de domaine.
- `SubmitProposal` puis `ProposalReview` (inchangées côté cœur) : la note passe telle quelle par le contrat publié de Proposal and decision. Son texte, en français et en anglais, est un libellé `ui.*` des fichiers de messages (composant `foundry`). L'écran de revue (composant `webui`) le dit avec le nom de la technique (« Valeurs limites ») et non son code, et le fait qu'elle n'a pas tourné parce que l'équipe l'a désactivée.
- `ListAlgorithms` (inchangée), lue en plus par l'écran « Générer » à travers l'interface que la fonctionnalité `generate` possède : une technique dont l'algorithme est à l'état `OFF` est affichée non cochée, non sélectionnable, avec « désactivée par votre équipe » rattaché à sa case (nom ou description accessible). Elle n'est ni envoyée à la génération ni écrite dans la commande de pipeline affichée. La correspondance entre technique et algorithme est tenue hors de la vue. Les autres techniques ne changent pas. Le libellé, en français et en anglais, est dans les fichiers de messages (composant `foundry`).
- Documentation du comportement : la tranche « Generate without a switched-off technique » de l'event model `algorithm-catalogue` dit aujourd'hui que la technique écartée ne laisse aucune trace ; elle doit dire la note et ce que montre « Générer ». Le brief ne la modifie pas.

## Scenario groups

1. `GenerateExamples` puis `ProposalReview` : AC-01 (note pour la technique écartée avec son nom à la revue, exemples nominaux présents), puis AC-02 (aucune note quand l'équipe n'a rien désactivé).
2. `ListAlgorithms` sur l'écran « Générer » : AC-03.

## Assumptions

- La « proposition » le dit par une note sur la proposition entière, et non par une notice ou un manque de couverture par opération.
- Une technique désactivée mais non demandée ne donne aucune note.
- Si seules des techniques désactivées sont demandées, la proposition reste sans exemple et porte une note par technique.
- Un appel à l'API qui demande une technique désactivée reste accepté : pas de refus.
- `foundry generate` garde sa sortie de terminal actuelle ; la note n'est portée que par la proposition qu'il soumet.
- Toute technique désactivable (partitions d'équivalence, transitions d'état) est traitée comme les valeurs limites, dans la note et sur l'écran.
- Si l'écran « Générer » ne peut pas lire l'état des algorithmes, il propose les techniques comme aujourd'hui ; la note de la proposition reste la garantie.
