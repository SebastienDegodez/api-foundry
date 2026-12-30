# API Foundry, phase 2 : le portail de vos API : exigences produit

| | |
|---|---|
| Statut | **Validé** : prêt pour le découpage en épics et stories |
| Date | 2026-12-09 (brouillon du 2026-12-07), revu le 2026-12-14 pour l'accès |
| Rapport au PRD existant | Complète `docs/PRD.md` sans le modifier. Ce document décrit la phase 2 ; le PRD existant reste la référence de la phase 1. |
| Maquettes | Toutes les maquettes de ce document sont des maquettes : rien de ce qu'elles montrent n'existe encore |

## 1. Résumé

La phase 1 fabrique, à côté de Microcks, des contrats audités, des exemples conçus et relus, des écarts avec le trafic et des workflows. Ce savoir reste aujourd'hui dans les espaces d'équipe et dans les PR.

La phase 2 l'ouvre à ceux qui **consomment** les API, dans l'entreprise et chez ses **partenaires** : un **portail** où chaque API a son contrat en vigueur, ses exemples vérifiés, son mock prêt à l'emploi, ses changements et son équipe responsable. Le même contenu est servi aux **agents IA** (serveur MCP, contexte Markdown) et outillé pour les **développeurs** (SDK typés et CLI générés depuis le contrat vérifié, aide à la migration entre versions).

Ce que le portail apporte et qu'on ne trouve pas ailleurs : tout ce qu'il affiche est **vérifié** (rejoué dans Microcks, confronté au trafic de recette, relu par l'équipe), et chaque essai se fait **d'abord contre un mock réaliste**, sans risque.

```mermaid
flowchart LR
  subgraph P1[Phase 1 : produire]
    C[Contrats audités]
    E[Exemples relus]
    T[Écarts trafic]
    W[Workflows]
  end
  subgraph P2[Phase 2 : servir]
    PO[Portail<br/>catalogue, opérations, changements]
    AG[Agents IA<br/>MCP, Markdown]
    SDK[SDK typés]
    CLI[CLI]
  end
  M[(Microcks<br/>mocks)]
  P1 --> PO
  P1 --> AG
  P1 --> SDK
  P1 --> CLI
  M --- PO
  M --- SDK
  M --- CLI
  M --- AG
```

## 2. Problème et valeur

**Problème.**

- Un développeur qui consomme une API qu'il ne connaît pas cherche le bon contrat, des exemples crédibles, une adresse où essayer et la personne à qui parler. Il trouve souvent une page de wiki périmée et des exemples d'une ligne.
- Un agent IA qui code contre une API qu'il ne connaît pas **devine** : un champ, une valeur d'énumération, une erreur. Ses tests passent contre ses propres suppositions.
- Un changement cassant se découvre en recette, voire plus tard. Le consommateur ne sait ni ce qui casse chez lui, ni comment migrer.
- Les SDK écrits à la main dérivent du contrat ; ceux générés sans vérification sont typés mais pas éprouvés.

**Valeur visée.**

- Un seul endroit, lisible par un humain et par un agent, où chaque information est vérifiée et datée.
- Un mock réaliste disponible pour chaque API dès que son contrat existe : on code et on teste sans attendre le service.
- Des SDK et une CLI générés depuis le contrat vérifié, par un générateur éprouvé contre le mock Microcks (P4.4).
- Une migration guidée : ce qui casse, rejoué par Microcks sur des exemples tirés du trafic de recette, et les appels à corriger dans le code du consommateur.

**Mesures de succès** (cibles à fixer avec les équipes pilotes) :

- délai entre la découverte d'une API dans le portail et un premier appel réussi (mock puis recette) ;
- part des API du catalogue avec propriétaire, exemples vérifiés et mock ;
- part des changements cassants dont les consommateurs ont été prévenus avant la fusion ;
- nombre de propositions de contrat venues d'agents et acceptées par l'équipe propriétaire.

## 3. Utilisateurs

| Rôle | Ce qu'il fait avec le portail | Persona |
|---|---|---|
| Développeur consommateur | Trouve une API, lit ses opérations et exemples, essaie sur le mock, installe le SDK, migre | Karim, développeur du service checkout |
| Agent IA de code | Interroge le catalogue, récupère contrat, exemples et mock, propose une évolution de contrat | L'agent de Karim |
| Équipe propriétaire | Publie son API, relit les propositions, annonce un changement, suit qui a migré | Inès, propriétaire de l'API paiements |
| QA | Retrouve les exemples par technique, s'en sert pour ses scénarios | Claire, QA de l'équipe paiements |
| Partenaire externe | Intègre les API ouvertes à son entreprise, essaie sur le bac à sable, demande un accès à la recette, outille ses agents | Léa, développeuse chez un partenaire bancaire |
| Plateforme | Ouvre le portail, règle les droits, branche les registres de paquets, accueille les partenaires | Nadia, ingénieure plateforme |

## 4. Principes

Les principes de la phase 1 restent vrais. La phase 2 en ajoute :

1. **Rien de non vérifié.** Chaque élément affiché porte sa preuve : rejoué dans Microcks, confronté au trafic, relu par telle équipe, à telle date. Ce qui n'est pas vérifié est signalé comme tel.
2. **Le mock d'abord.** Tout essai (page d'opération, SDK, CLI, agent) vise le mock Microcks par défaut. Viser la recette est un choix explicite ; la production n'est jamais branchée.
3. **Un contenu, plusieurs lecteurs.** La page HTML, le Markdown, le serveur MCP, le SDK et la CLI sortent du même contrat et des mêmes exemples. Aucun ne dit autre chose que les autres.
4. **Lecture pour les agents, proposition pour l'écriture.** Un agent lit avec les droits que la personne lui a consentis : un espace et des permissions, jamais plus que ses propres droits. Sa seule écriture est une proposition, relue dans Foundry par l'équipe propriétaire comme toute autre. Une exception : il administre ce que la personne lui a donné exprès, une API ou les rôles d'un espace, pour une durée limitée (PRD des accès, A6.8).
5. **Contexte d'équipe privé.** Chaque espace d'équipe reste isolé, comme en phase 1. Une autre équipe interne voit d'une API interne son contrat, ses exemples relus, des comptes de trafic, ses écarts et le résumé daté de son audit (nombre d'erreurs et d'avertissements). Le détail de l'audit reste à l'équipe propriétaire. Elle ne voit jamais les dictionnaires, la mémoire, les règles ni les skills de l'équipe. Une API privée n'est vue que de son espace ; une API sans propriétaire ne montre que son nom, sa version, son protocole et sa date d'import.
6. **Microcks sert, Foundry publie.** Microcks sert les mocks ; Foundry ne sert aucune réponse simulée lui-même.
7. **La sécurité avant tout pour l'externe.** Rien n'est ouvert à un partenaire par défaut : chaque API est ouverte explicitement par son équipe propriétaire, à une entreprise nommée. Un partenaire ne voit ni trafic, ni contexte d'équipe, ni nom interne. Ses clés sont limitées, expirantes, révocables et jamais exposées à un agent.
8. **Les bons outils pour les partenaires.** Un partenaire reçoit les mêmes outils qu'une équipe interne (SDK, CLI, MCP, Markdown), générés depuis la seule partie des contrats qui lui est ouverte.

**Ce qui change par rapport à la phase 1.** Ces évolutions sont voulues :

- Foundry publie désormais un portail et un serveur MCP. La phase 1 mettait MCP de côté comme protocole à simuler. Ici, rien n'est simulé : le serveur MCP est une porte du portail pour les agents, en lecture, avec une seule écriture, la proposition, plus ce que la personne a donné exprès à administrer à son agent (P2.4).
- Foundry ne sert toujours aucun mock et n'exécute aucun test lui-même. Microcks sert les mocks et exécute les rejeux ; Foundry prépare les entrées et affiche les résultats.
- Les espaces d'équipe restent isolés (principe 5). Seuls les écarts et le résumé d'audit deviennent visibles des autres équipes internes ; le détail de l'audit reste privé.
- Foundry reste en lecture seule sur Microcks. Ce qu'il prépare pour Microcks (exemples de rejeu, contrat filtré d'un partenaire) passe par git : une PR, puis l'importeur de Microcks. Le test est lancé par la CI de l'équipe ; Foundry en lit le résultat.
- La phase 1 n'utilise aucun code tiers. Pour le code client, une exception est assumée : un générateur libre (NSwag ou un autre) retenu après un essai Native AOT, un générateur maison en repli (P4.10).
- Une proposition de contrat venue d'un agent suit la même revue humaine que toute autre : diff relu, puis PR.

## 5. Glossaire

| Terme | Définition |
|---|---|
| Portail | Interface de consultation des API, pour humains et agents |
| Catalogue | Liste des API visibles par l'utilisateur, avec leur état de vérification |
| Exemple vérifié | Exemple relu par l'équipe et rejoué avec succès dans Microcks |
| Contexte agent | Représentation Markdown d'une API ou d'une opération (contrat et ses règles métier, exemples, mock), lisible par un agent |
| SDK | Bibliothèque cliente typée, générée depuis le contrat vérifié, par langage |
| CLI d'API | Ligne de commande générée depuis les contrats, une commande par opération |
| Guide de migration | Ce qui change entre deux versions d'un contrat et comment adapter un appel, avec un exemple avant / après |
| Rejeu d'impact | Rejeu exécuté par Microcks contre le mock de la version suivante, avec les exemples vérifiés et des échantillons de trafic d'une version. Foundry prépare les entrées et affiche le résultat |
| Partenaire | Entreprise externe à qui des API sont ouvertes explicitement |
| Bac à sable | Accès d'un partenaire au mock Microcks d'une API, sans données réelles |
| Application partenaire | Ce qu'un partenaire enregistre pour obtenir des clés, par environnement |
| Règles de génération | Fichier à côté du contrat qui règle nommage, regroupement, pagination, authentification et opérations masquées, sans modifier le contrat |

## 6. Exigences par tranche

Chaque tranche est utile seule. Ordre décidé (§12) : P1 et P2, puis P3, puis P4 et P5.

### P1 : Catalogue et pages d'opération

D'où viennent les données du catalogue, comment elles sont calculées et rafraîchies : voir l'étude [etude-catalogue.md](portal/etude-catalogue.md).

| ID | Exigence |
|---|---|
| P1.1 | Le catalogue liste les API visibles par l'utilisateur, filtrables par « Toutes », « Mes API », « Sans propriétaire », protocole, état (écarts, sans contrat, contrat proposé) |
| P1.2 | La carte d'une API montre son nom, son protocole, sa description, son équipe et sa version ; sa seule alerte est « changement cassant ». Le reste se lit à la demande, sur la page de l'API où chaque fait est daté : ses écarts contrat / trafic (cassants et non cassants, par exemple « 0 écart contrat / trafic », ou « pas de trafic observé »), le nombre d'exemples vérifiés et le résumé de l'audit (nombre d'erreurs et d'avertissements, le détail reste à l'équipe propriétaire). Une API « Sans propriétaire » ne montre rien d'autre que son nom, sa version, son protocole et sa date d'import |
| P1.3 | Une page d'opération montre champs, types, règles métier portées par le contrat, et pour chaque champ des comptes tirés du trafic de recette (nombre d'appels où il apparaît), jamais de valeur brute |
| P1.4 | La page montre les exemples vérifiés, nominaux et d'erreur, avec la technique qui les a produits, la provenance des valeurs et qui les a relus |
| P1.5 | La page donne l'adresse du mock Microcks de l'API ; un essai depuis la page vise le mock par défaut |
| P1.6 | Une recherche couvre API, opérations et champs |
| P1.7 | Une API sans contrat, déduite du trafic, apparaît comme telle avec son contrat proposé |

### P2 : Contexte pour les agents

On commence petit (décidé, §12) : le Markdown et l'index (P2.1, P2.2) d'abord, le serveur MCP (P2.3 à P2.6) ensuite.

| ID | Exigence |
|---|---|
| P2.1 | Chaque API et chaque opération existe en Markdown, au même contenu que la page |
| P2.2 | Un index du catalogue lisible par un agent (fichier texte à la racine du portail) pointe vers chaque API |
| P2.3 | Un serveur MCP, API Foundry MCP, expose le catalogue en outils de lecture : chercher une API, lire une opération, obtenir l'adresse du mock, lire les comptes de trafic et les écarts, obtenir un extrait SDK, lire les changements. Les outils « extrait de code » et « changements » arrivent avec P4 et P3. Le contexte d'une équipe (dictionnaires, mémoire, règles, skills) n'est lisible que par un agent connecté par un membre de cette équipe |
| P2.4 | Une seule écriture, réservée aux équipes internes : proposer une évolution de contrat, envoyée en revue à l'équipe propriétaire. S'y ajoute ce que la personne a donné exprès à administrer à son agent (PRD des accès, A6.8). Un partenaire est en lecture seule |
| P2.5 | Le serveur MCP applique les droits du jeton de l'agent : l'espace et les permissions que la personne a consentis en le connectant, bornés à chaque appel par ses droits actuels. Le contexte d'équipe lu est celui de cet espace seul |
| P2.6 | La page « Pour les agents » donne l'adresse du serveur et la manière de connecter un agent (flux d'autorisation, aucun jeton à copier), et renvoie vers « Agents connectés » ; chaque page d'opération a un bouton qui copie son contexte pour un agent |

### P3 : Changements et migration

| ID | Exigence |
|---|---|
| P3.1 | Chaque nouvelle version de contrat est comparée à la précédente ; chaque changement est classé cassant ou compatible (algorithme de la phase 1) |
| P3.2 | Foundry prépare le rejeu : les exemples vérifiés de la version précédente et des échantillons de trafic, écrits comme exemples dans git (dédoublonnés, valeurs masquées remplacées), proposés en PR puis importés par l'importeur de Microcks. La CI de l'équipe lance le test Microcks contre le mock de la nouvelle version. Foundry ne rejoue rien et n'écrit rien dans Microcks ; le portail montre ce qui échoue, d'après le résultat de Microcks |
| P3.3 | Le portail montre qui consomme l'opération touchée et prévient ces équipes avant la fusion. Un consommateur est repéré par le nom du service appelant dans le trafic ; à défaut, par un abonnement qu'il déclare |
| P3.4 | Pour chaque changement cassant, un guide de migration est proposé (avant / après, dans le langage du SDK), relu par l'équipe propriétaire avant publication |
| P3.5 | Le portail montre le calendrier : nouvelle version disponible sur le mock, ancienne version servie jusqu'à une date, équipes migrées |

### P4 : Code client typé (SDK)

Forme décidée (§8, §12) : le code typé est généré à la demande dans le dépôt du consommateur et relu en PR. Un paquet publié reste une option pour plus tard.

| ID | Exigence |
|---|---|
| P4.1 | Le code client typé est généré depuis le contrat vérifié, par langage, et régénérable par une seule commande dès que le contrat change |
| P4.2 | Il est idiomatique : noms de méthodes et de groupes lisibles, énumérations et erreurs déclarées typées ; authentification, pagination, reprises et idempotence fournies par une petite bibliothèque d'exécution commune |
| P4.3 | Les règles de nommage et de regroupement vivent à côté du contrat, sans le modifier |
| P4.4 | Le générateur est éprouvé : pour chaque contrat de référence, les tests d'acceptance du générateur, dans la CI de l'équipe API Foundry, génèrent le code complet et l'appellent avec les exemples vérifiés contre le mock servi par Microcks ; un échec bloque la livraison du générateur. Foundry n'exécute pas ce code chez le consommateur et ne teste aucune implémentation. Une génération partielle est extraite d'une génération complète vérifiée |
| P4.5 | Un fichier de verrouillage fixe la version du contrat, celle du générateur et les opérations générées : deux générations avec le même verrou donnent le même code |
| P4.6 | Le code généré n'est jamais modifié à la main ; on l'étend à côté (classes partielles, enveloppes). Une régénération ne crée donc pas de conflit |
| P4.7 | Avec le code, un index compact des signatures (Markdown) est produit pour les agents |
| P4.8 | Les textes du contrat (descriptions, exemples) sont échappés dans le code généré : un contrat ne peut pas y injecter de code ni d'instructions pour un agent |
| P4.9 | Les exemples de code des pages d'opération sont tirés du même générateur, avec les valeurs des exemples vérifiés |
| P4.10 | Le code est d'abord généré pour .NET, avec un générateur libre (NSwag ou un autre, retenu après un essai Native AOT) ; Python et Java viennent ensuite |
| P4.11 | Le portail donne, pour chaque langage, la commande de génération à lancer |

### P5 : CLI d'API

| ID | Exigence |
|---|---|
| P5.1 | Une seule CLI, `foundry`, prend l'API en argument (`foundry generate acme-payments …`, `foundry call acme-payments refunds.create …`) ; elle découvre les API et les opérations visibles par l'équipe depuis le catalogue, sans binaire par API |
| P5.2 | Chaque commande vise le mock par défaut ; viser la recette est une option explicite ; la production n'est jamais visée |
| P5.3 | Chaque commande décrit ses entrées, sorties et erreurs en JSON (pour un agent) et sort en JSON ou en tableau |
| P5.4 | La CLI produit, par groupe de commandes, une fiche à donner à un agent |
| P5.5 | Une commande de migration analyse le code du consommateur, liste les appels touchés par un changement cassant et propose les correctifs sans rien appliquer d'office |
| P5.6 | Hors mock, l'écriture est désactivée par défaut |

### P6 : Ouverture aux partenaires

| ID | Exigence |
|---|---|
| P6.1 | Chaque API est interne par défaut ; son équipe propriétaire l'ouvre à une ou plusieurs entreprises partenaires nommées, par une décision tracée |
| P6.2 | L'équipe peut masquer des opérations, des champs ou des exemples aux partenaires ; contenu, SDK, CLI et MCP partenaires sont générés depuis la partie ouverte seulement |
| P6.3 | Un partenaire s'authentifie avec l'identité de son entreprise (fédération) ; ses comptes et leurs droits sont gérés par entreprise |
| P6.4 | Un partenaire enregistre une application et obtient sans attente une clé de bac à sable, qui vise un mock dédié à son entreprise, isolé du mock interne et des autres partenaires. Le contrat filtré (P6.2) arrive dans Microcks par git et l'importeur, jamais par une écriture de Foundry. Ce mock est protégé par une passerelle de la plateforme placée devant Microcks (clé, débit, journal) ; Foundry ne relaie aucun appel |
| P6.5 | L'accès à la recette est une demande, accordée ou refusée par l'équipe propriétaire ; la production reste hors du portail |
| P6.6 | Les clés sont limitées à des API et des droits, expirent, se révoquent ; le serveur MCP partenaire utilise un jeton délégué, jamais la clé |
| P6.7 | Le portail partenaire n'expose ni trafic, ni dictionnaires, ni mémoire, ni règles, ni skills d'équipe, ni noms de dépôts ou d'équipes internes |
| P6.8 | Chaque accès et chaque appel au bac à sable sont journalisés, visibles par le partenaire pour les siens et par l'équipe propriétaire ; le débit est limité |
| P6.9 | Un partenaire est prévenu d'un changement cassant sur une API qui lui est ouverte, avec le guide de migration |

## 7. Exigences transverses

| ID | Exigence |
|---|---|
| NFR-P01 | Le portail fonctionne en autonome, avec la langue et le thème clair / sombre de l'identité API Foundry |
| NFR-P02 | Aucune donnée de trafic brute n'est exposée : le portail montre des comptes et des valeurs déjà relues. Hors de son équipe, le contexte d'une équipe (dictionnaires, mémoire, règles, skills) n'est jamais exposé, ni par le portail, ni par le Markdown, ni par le serveur MCP |
| NFR-P03 | Toute page affiche la date de sa dernière vérification ; au-delà d'un seuil, elle est signalée comme ancienne |
| NFR-P04 | Le serveur MCP et la CLI n'exposent jamais un secret d'accès à un environnement réel |
| NFR-P05 | Contenu HTML, Markdown, MCP, SDK et CLI générés depuis la même source : un test vérifie leur cohérence |
| NFR-P06 | Le portail partenaire est une surface exposée à Internet : revue de sécurité (catégories de l'OWASP API Top 10) avant toute ouverture, tests d'isolation entre partenaires et entre partenaire et interne |
| NFR-P07 | Un partenaire ne peut ni deviner ni énumérer une API qui ne lui est pas ouverte : même réponse qu'une API inexistante |
| NFR-P08 | Les secrets (clés partenaires, jetons de publication des registres) ne sont jamais stockés en clair ni affichés après leur création |

## 8. SDK et transition : analyse

### Les trois transitions

Le portail et ses outils accompagnent trois transitions, toutes visées :

| | Transition | Ce dont le développeur ou l'agent a besoin |
|---|---|---|
| A | D'une version d'API à la suivante | Savoir ce qui casse chez lui, et corriger ses appels |
| B | D'appels écrits à la main à du code typé | Un client typé, à jour, qu'il n'écrit pas |
| C | Vers le développement avec des agents | Découvrir l'API, un schéma restreint aux opérations utiles, un mock, et un typage qui l'empêche d'inventer |

L'idée de départ : quand une API change, régénérer le code client par une commande fait gagner l'agent (moins de jetons, moins de suppositions). L'analyse la précise : régénérer ne coûte presque rien ; ce qui coûte, c'est de corriger les appels du consommateur. L'agent gagne surtout grâce au **retour du compilateur** sur le code régénéré et à un **index compact des signatures**, pas grâce à un paquet dont il ne voit pas le source.

### Cinq formes possibles

| Critère | 1. Paquet publié | 2. Généré à la volée pour l'agent | 3. Paquet + à la volée | 4. Généré dans le dépôt, relu en PR | 5. Pas de SDK : CLI et MCP avec schéma |
|---|---|---|---|---|---|
| Développeur humain (B) | + | − | + | ~ | − |
| Agent : jetons | − lit le paquet ou devine | + opérations utiles seulement | + | + | + |
| Agent : retour du compilateur | + | + | + | + | − |
| Reproductible | + version figée | − sans verrou | − deux chemins | + diff dans le dépôt | ~ |
| Dérive code / contrat visible | + par la version | − silencieuse | − | + en PR | − |
| Migration (A) | + version majeure, erreurs de compilation | ~ | ~ | + diff exact et erreurs de compilation | − |
| Vérifié avant livraison | + | − sous-ensemble non rejoué | ~ | ~ si le générateur est éprouvé | + |
| Sécurité partenaires | − registre public : API énumérable, impossible à dépublier | ~ | − | + rien n'est publié | + |
| Hors ligne, réseau isolé | + miroir | − Foundry doit être joignable | − | + | − |
| Coût de maintenance | − paquet × langage × version × partenaire | ~ | − − | + | + |

Légende : + favorable, − défavorable, ~ dépend.

### Recommandation

**Retenue : la forme 4 au cœur, la génération à la volée comme simple commande qui la produit.**

```mermaid
flowchart LR
  A[Agent ou développeur] -->|foundry generate --ops ...| G[Générateur]
  C[Contrat vérifié<br/>+ règles de génération] --> G
  G --> F[Code typé des seules<br/>opérations utiles]
  G --> L[Fichier de verrouillage]
  G --> X[Index des signatures<br/>pour l'agent]
  F & L & X --> PR[PR dans le dépôt<br/>du consommateur]
  PR --> K[Compilation : la liste<br/>des appels à corriger]
  RT[Bibliothèque d'exécution<br/>auth, reprises, pagination] -.-> F
```

- Une commande écrit dans le dépôt du consommateur le code typé des seules opérations qu'il utilise, un fichier de verrouillage et un index des signatures pour l'agent. Le tout passe par une PR relue.
- Le code généré reste fin. Il s'appuie sur une **petite bibliothèque d'exécution par langage**, écrite à la main et empaquetée (authentification, reprises, pagination, idempotence). Elle change rarement, se publie sur un flux interne ou privé et s'audite facilement.
- Le générateur porte peu de logique. Pour .NET, on retient un générateur libre après un essai Native AOT (P4.10), un générateur maison sur notre modèle intermédiaire en repli (beaucoup sérialisent par réflexion, ce qui casse en Native AOT ; les unions et les énumérations tolérantes s'y traduisent mal).
- Le **paquet publié** reste une option, plus tard, pour un partenaire qui l'exige : sur un flux privé par partenaire, jamais sur un registre public (décidé, §12).
- Générateur et bibliothèque sont aussi livrables **hors ligne** (binaire et lot de contrats signé).

Par transition : A : la régénération donne le diff exact, la compilation la liste de travail, le guide de migration (P3.4) et la commande de migration (P5.5) font le reste. B : un agent ou un développeur s'en sert comme d'un client ; les humains qui veulent un paquet l'auront en option. C : l'agent découvre par MCP, génère les seules opérations utiles, code contre le mock, et le compilateur l'empêche d'inventer.

### Points de vigilance

- **Responsabilité** (décidé, §12) : l'équipe API Foundry corrige le générateur ; l'équipe propriétaire répond à ses partenaires.
- **Licences** : en-tête de licence explicite sur le code livré aux partenaires ; licences des modèles de génération tiers vérifiées.
- **Chaîne d'approvisionnement** : signature et provenance du générateur et de la bibliothèque, noms de paquets réservés, jetons de publication protégés.
- **Taille des diffs** : une régénération complète produit des diffs illisibles ; générer seulement les opérations utilisées.

## 9. Hors périmètre

- Servir des mocks ou des réponses simulées, exécuter un test ou un rejeu : rôle de Microcks.
- Une console d'appel vers la production.
- La facturation et les offres commerciales aux partenaires.
- L'accès des partenaires à la production : le portail s'arrête à la recette.
- La garantie de compatibilité entre code généré et bibliothèque d'exécution (cible : service hébergé, comme un SaaS).

## 10. Questions ouvertes

| ID | Question | Pourquoi elle compte |
|---|---|---|
| Q15 | Des échantillons de trafic remis à Microcks pour le rejeu (P3.2) doivent-ils être relus avant ? La phase 1 ne sort rien sans validation | Données de recette |
| Q16 | Si l'IA rédige un guide de migration ou un correctif (P3.4, P5.5), sa sortie est séparée et signalée comme en phase 1 ; d'accord ? | Principe « déterministe d'abord » |
| Q17 | L'authentification de Microcks couvre-t-elle les appels aux mocks ? Si oui, elle s'ajoute à la passerelle (étude §6) | Sécurité du bac à sable |

## 11. Risques

| Risque | Parade |
|---|---|
| Le portail affiche une information périmée | Date de vérification partout, signalement au-delà d'un seuil (NFR-P03) |
| SDK générés peu idiomatiques, rejetés par les développeurs | Règles de nommage à côté du contrat (P4.3), relecture en PR |
| Coût de maintenance de plusieurs générateurs de SDK | .NET seul au départ (P4.10), générateur éprouvé par les exemples rejoués |
| Un agent écrit là où il ne devrait pas | Lecture seule, proposition en revue, administration seulement par un droit donné exprès et limité dans le temps, mock par défaut (P2.4, P5.6 ; PRD des accès, A6.8) |
| Fuite de données de recette par le portail | Comptes et valeurs relues seulement (NFR-P02) |
| Un partenaire voit ce qui ne lui est pas destiné | Fermé par défaut, ouverture explicite par API et par entreprise, tests d'isolation, revue de sécurité (P6.1, NFR-P06, NFR-P07) |
| Une clé partenaire fuit | Clés limitées, expirantes, révocables, bac à sable sans données réelles, journal (P6.6, P6.8) |
| Le générateur stagne ou produit un code médiocre | Générateur libre retenu après essai Native AOT, maison en repli ; bibliothèque d'exécution écrite à la main ; le générateur se remplace par langage |
| Un contrat injecte du code ou des instructions dans le code généré | Échappement des textes du contrat, génération vérifiée (P4.8) |
| Génération non reproductible | Fichier de verrouillage (P4.5) |

## 12. Décisions

| Sujet | Décision |
|---|---|
| Partenaires externes (2026-12-07) | Le portail peut être ouvert à des partenaires, avec les bons outils et la sécurité avant tout (P6) |
| Forme du code client (2026-12-07) | Généré à la demande dans le dépôt du consommateur, relu en PR, avec verrou et index pour l'agent ; petite bibliothèque d'exécution empaquetée ; paquet publié en option plus tard (§8) |
| Ordre des tranches (2026-12-07) | P1 et P2 d'abord, puis P3, puis P4 et P5 ; P6 livré en entier avant d'ouvrir le portail au premier partenaire |
| Langages du code client (2026-12-07) | .NET, Python et Java |
| Partenaires et code client (2026-12-07) | Code généré dans le dépôt du partenaire ; bibliothèque d'exécution sur flux privé ; aucun paquet sur registre public |
| Écriture des partenaires (2026-12-07) | Lecture seule : un partenaire ou son agent ne propose pas d'évolution de contrat |
| Bac à sable partenaire (2026-12-07) | Un mock dédié par partenaire, isolé du mock interne et des autres partenaires |
| Native AOT (2026-12-07) | Obligatoire pour le code client .NET et sa bibliothèque d'exécution |
| Responsabilités (2026-12-07) | L'équipe API Foundry possède le générateur ; l'équipe propriétaire d'une API supporte ses partenaires |
| Bac à sable partenaire protégé (2026-12-08) | Par une passerelle de la plateforme devant Microcks, choix sûr tant qu'on n'a pas confirmé que l'authentification de Microcks couvre les appels aux mocks ; Foundry ne relaie aucun appel |
| Consommateurs à prévenir (2026-12-08) | Le nom du service appelant vu dans le trafic ; à défaut, un abonnement déclaré par l'équipe consommatrice (P3.3) |
| Contexte d'équipe (2026-12-08) | Reste privé à l'équipe : les autres voient contrat, exemples relus, comptes de trafic et écarts (principe 5) |
| Rejeu (2026-12-08) | Exécuté par Microcks ; Foundry prépare les entrées et affiche le résultat (P3.2) |
| Audit visible (2026-12-09) | Résumé daté visible des autres équipes internes ; détail réservé à l'équipe propriétaire |
| Microcks en lecture seule (2026-12-09) | Foundry n'écrit jamais dans Microcks : git, PR, importeur ; la CI de l'équipe lance le test, Foundry lit le résultat |
| Générateur .NET (2026-12-09) | Exception assumée à « aucun code tiers » : générateur libre retenu après essai Native AOT, maison en repli |
| Vocabulaire (2026-12-08) | Pas de « conforme » : on affiche des écarts contrat / trafic datés, comme en phase 1 |
| Commencer petit (2026-12-08) | Markdown et index avant le serveur MCP ; .NET avant Python et Java |
| Compatibilité du code généré (2026-12-08) | Rien pour l'instant ; commande de génération donnée par langage ; cible : service hébergé, comme un SaaS (P4.11) |
| Lieu du portail (2026-12-07) | Dans Foundry autonome, avec son identité, sa langue et son thème clair / sombre |
| CLI (2026-12-07) | Une seule CLI `foundry`, l'API en argument (P5.1) |
| Transition (2026-12-07) | Les trois transitions sont visées : d'une version à la suivante, d'appels à la main à du code typé, vers les agents. Régénérer le code client par une commande dès que l'API change est un objectif (§8) |
| Pages libres (2026-12-10) | Les équipes peuvent écrire des pages libres (guides, tutoriels) en Markdown, dans leur dépôt, relues en PR. Elles sont marquées comme non vérifiées par Microcks ni par le trafic (ancienne Q18) |
| Contenu et état (2026-12-10) | Modèle hybride : ce qu'un humain rédige et que Microcks consomme (contrats, exemples, règles de génération, pages, réglages d'équipe) vit dans git et change par PR. Le reste (catalogue, comptes de trafic, audits, décisions, propositions, applications et clés partenaires, journal des exemples livrés) va en base et n'est jamais commité |
| Accès (2026-12-14) | Identité, espaces, propriété et visibilité des API, jetons et connexion des agents sont réglés au niveau de l'instance : « Communes » devient « Sans propriétaire », une API peut être privée, un agent agit avec un espace et des permissions consentis, par API Foundry MCP |
| Stockage de l'état (2026-12-10) | Deux modes derrière les mêmes repositories : fichiers sur le volume partagé (actuel, gardé) ou SQLite. Pas de base serveur pour l'instant. SQLite est accédée par Microsoft.Data.Sqlite et Dapper.AOT derrière les repositories ; une seule réplique écrit. EF Core est écarté tant que son support Native AOT reste expérimental. Passer à PostgreSQL = un nouvel adaptateur (voir l'étude §9) |

## 13. Maquettes

### Catalogue

Une carte par API : son nom, son protocole, sa description, son équipe et sa version, avec une seule alerte, « changement cassant ». Aucun indicateur : les écarts, les exemples et l'audit se lisent sur la page de l'API, les changements récents sous l'onglet « Changements » du catalogue. L'équipe propriétaire suit ses constats sous « Qualité ». Les filtres par protocole et par état s'ouvrent à la demande. Couvre P1.1, P1.2, P1.7.

<img src="portal/maquettes/portal-catalogue.png" alt="Maquette du catalogue des API" width="880">

### Page d'opération

Corps de la requête avec les comptes tirés du trafic et les écarts contrat / trafic, exemples vérifiés rejoués dans Microcks, fiche de l'API, adresse du mock et contexte à copier pour un agent. Couvre P1.3 à P1.5, P2.6.

<img src="portal/maquettes/portal-api.png" alt="Maquette d'une page d'opération" width="880">

### Connecter un agent

Adresse du serveur MCP, accès de l'équipe, outils exposés et une session d'agent qui propose une évolution de contrat plutôt que d'inventer. Couvre P2.3 à P2.6.

<img src="portal/maquettes/portal-agents.png" alt="Maquette de la page Pour les agents" width="880">

### SDK d'une API

La commande qui génère le code des opérations utilisées dans le dépôt, l'appel typé, la bibliothèque d'exécution par langage, la provenance et les vérifications. Couvre P4. État cible : .NET d'abord (P4.10).

<img src="portal/maquettes/portal-sdk.png" alt="Maquette de l'onglet SDK d'une API" width="880">

### Changements et migration

Un changement cassant rejoué par Microcks sur les exemples et des échantillons de trafic, les consommateurs touchés, un guide avant / après et la commande de migration. Couvre P3 et P5.5.

<img src="portal/maquettes/portal-changes.png" alt="Maquette de la page Changements d'une API avec guide de migration" width="880">

### CLI d'API

La même opération au terminal avec la CLI unique `foundry` : sur le mock, en erreur déclarée, décrite en JSON pour un agent, puis sur la recette. Couvre P5.

<img src="portal/maquettes/portal-cli.png" alt="Maquette de la CLI générée depuis les contrats" width="880">

### Portail partenaires

Un partenaire ne voit que les API ouvertes à son entreprise. Bac à sable immédiat sur le mock, recette sur accord de l'équipe propriétaire, production hors du portail ; ses outils et la sécurité du portail. Couvre P6.

<img src="portal/maquettes/portal-partners.png" alt="Maquette du portail partenaires : applications, clés par environnement, outils et sécurité" width="880">
