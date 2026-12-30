# 1.1 · Un contrat depuis le trafic

Greenhouse Lab, un service de soin des plantes, tourne sans contrat. Il est branché à OpenTelemetry : à partir de ses
traces, Foundry propose le contrat OpenAPI que son trafic suppose. Seule la structure est gardée, jamais une valeur.

```bash
GUIDE_LANG=fr bash samples/docker-compose/walkthroughs/1-discover-with-opentelemetry/1-contract-from-traffic/play.sh
```

## 1. Démarrer

Le script démarre Foundry, Keycloak et Microcks, puis relance l'API de Foundry : aucun trafic n'est encore gardé.

## 2. Démarrer un service sans contrat

Greenhouse démarre sous le nom `greenhouse-lab`. Aucun contrat ne porte ce nom. Ses traces partent vers un
[collecteur OpenTelemetry](../../../otel-collector/config.yaml), qui les envoie à Foundry.

## 3. Lui envoyer des appels

[traffic.sh](../../../greenhouse/traffic.sh) joue toujours la même session : lister les plantes, en lire quelques-unes,
planter de la ciboulette, arroser deux plantes, demander une plante qui n'existe pas (404).

## 4. Nommer les chemins

Connectez-vous en tant que `nadia` (mot de passe `nadia-password`) et ouvrez **Réglages** › **Sources**. Dans **Motifs de chemin**,
cliquez sur **Confirmer** pour chacun des trois motifs, ou **Corriger** si besoin. Seul un motif confirmé devient une
opération du contrat.

## 5. Prévisualiser le contrat

Ouvrez **Exemples** et choisissez **Contrat depuis le trafic**. Dans la liste **Flux**, choisissez `greenhouse-lab`, puis
cliquez sur **Prévisualiser les changements**. Vous voyez quatre opérations avec leurs paramètres et leurs schémas, et
tous les contrôles sont passés. **Télécharger l'OpenAPI** donne le fichier.

## 6. Décider

Ouvrez **Vue d'ensemble**. Sous **Contrats proposés**, le contrat de `greenhouse-lab` vous attend : **Relire**, puis
**Accepter** ou **Rejeter**.

## Dans la page

**Tutoriel** › **Construire un contrat depuis le trafic** montre le même chemin.
