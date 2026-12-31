# 1.2 · Compléter un contrat existant

Cette fois Greenhouse a un contrat, écrit avant ses derniers changements. Le trafic montre ce que le contrat ne dit pas.
Pour chaque écart l'équipe décide qui a raison, et Foundry écrit la mise à jour.

```bash
GUIDE_LANG=fr bash samples/docker-compose/walkthroughs/1-discover-with-opentelemetry/2-complete-a-contract/play.sh
```

## 1. Démarrer

Le script relance l'API de Foundry : aucun trafic n'est encore gardé.

## 2. Lire le contrat actuel

[greenhouse-api-1.0.yaml](../../../contracts/greenhouse-api-1.0.yaml) a trois opérations, les statuts `seedling`,
`growing` et `ready`, et une espèce obligatoire. Pas d'arrosage, pas de `moisture`, pas de 404.

## 3. Envoyer des appels au service

Greenhouse démarre sous le nom `greenhouse-api` : Foundry relie son trafic au contrat Greenhouse API par ce nom.

## 4. Voir ce que le contrat ne dit pas

Connectez-vous en tant que `nadia` et ouvrez **Qualité**, type **Trafic**. Le champ `moisture` et le 404 ne sont pas
déclarés. Deux écarts attendent une décision : `status` hors de son énumération, `species` hors de son type. À côté des
constats, l'onglet **Couverture du trafic** liste `POST /plants/{plantId}/waterings`, que le contrat ignore.

## 5. Décider qui a raison

Cliquez sur **Examiner** pour `GET /plants/{id}`. Dans la liste **Écart**, choisissez d'abord `200 · species` : une
fougère n'en a pas, alors que le contrat l'exige. Cliquez sur **L'implémentation semble fausse**, puis
**Proposer le test Microcks**. Choisissez ensuite `200 · status` (`flowering`) : cliquez sur
**Le contrat est en retard**, puis **Créer la PR sur git**.

## 6. Lire la mise à jour

La différence ajoute `flowering` à l'énumération et tous les contrôles sont passés. Ce contrat vient de Microcks, pas
d'un dépôt git, il n'y a donc pas de pull request à ouvrir : **Télécharger le contrat corrigé** donne le fichier.

## Bon à savoir

- Seule une décision change une ligne : `moisture` et le 404 ne changent rien. Pour les arrosages, **Proposer l'ajout**
  donne l'extrait à ajouter.
- Une décision reste : au deuxième passage elle est déjà prise. `demo.sh reset` l'oublie.
- **Tutoriel** › **Découvrir ce que le contrat ne dit pas** montre le même chemin dans la page.
