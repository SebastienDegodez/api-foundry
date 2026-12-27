#language: fr
@api-deletions
Fonctionnalité: Supprimer une API du catalogue de Foundry, puis la rétablir (A2.9)
  Un administrateur de l'instance retire une API de tout ce que Foundry montre. Foundry n'écrit rien dans Microcks : l'API y reste, et
  aucune relecture ni aucun import ne la ramène. Rétablie, elle revient avec son équipe, ses ouvertures, ses masques et sa visibilité.

  Contexte:
    Étant donné l'API api-legacy en version 2.0.0, propriété de paiements
    Et l'API api-paiement en version 2.3.0, propriété de paiements
    Et que l'API api-legacy est ouverte à Lumen Bank
    Et que Nadia est administratrice de l'instance et Claire Contributrice de paiements

  Règle: Une API supprimée n'est plus dans ce que Foundry montre
    Scénario: L'API supprimée quitte le catalogue et la recherche, le journal dit qui et quand (AC-01)
      Quand Nadia supprime api-legacy le 2027-02-03, ayant lu Lumen Bank
      Alors le catalogue montre seulement api-paiement
      Et la recherche de « legacy » ne trouve rien
      Et le journal des suppressions montre « api-legacy supprimée, Nadia, 2027-02-03 »

    Scénario: Les partenaires ne la voient plus, et Nadia avait lu leur nom (AC-05)
      Quand la passe des partenaires tourne
      Alors Lumen Bank voit api-legacy
      Quand Nadia supprime api-legacy le 2027-02-03, n'ayant lu aucun partenaire
      Alors la suppression est refusée en nommant Lumen Bank
      Et le catalogue montre api-legacy et api-paiement
      Quand Nadia supprime api-legacy le 2027-02-03, ayant lu Lumen Bank
      Alors Lumen Bank ne voit plus api-legacy

    Scénario: Un partenaire arrivé depuis la lecture est annoncé avant la suppression
      Étant donné que Nadia a lu les partenaires de api-legacy
      Et que l'API api-legacy est ouverte à Orfeo
      Quand Nadia supprime api-legacy le 2027-02-03, ayant lu Lumen Bank
      Alors la suppression est refusée en nommant Lumen Bank, Orfeo

    Plan du scénario: Une API qu'aucun partenaire ne lit se supprime sans rien confirmer
      Étant donné que l'API api-legacy <état>
      Quand Nadia supprime api-legacy le 2027-02-03, n'ayant lu aucun partenaire
      Alors le catalogue montre seulement api-paiement
      Exemples:
        | état                                  |
        | est privée, Nadia étant de paiements  |
        | n'a plus de propriétaire              |

  Règle: Rien de ce que Microcks fait ne ramène une API supprimée
    Scénario: Foundry relit Microcks (AC-02)
      Étant donné api-legacy supprimée par Nadia
      Quand Foundry relit Microcks trois fois
      Alors le catalogue montre seulement api-paiement
      Et Foundry garde api-legacy en version 2.0.0

    Scénario: Une nouvelle version est importée (exemple 6)
      Étant donné api-legacy supprimée par Nadia
      Quand Microcks importe api-legacy en version 2.1.0
      Et que Foundry relit Microcks une fois
      Alors le catalogue montre seulement api-paiement
      Et l'administration montre « api-legacy · 2.1.0 » parmi les API supprimées

    Scénario: La passe des partenaires garde l'API dans ce qu'elle écrit, sans qu'aucun ne la lise
      Étant donné api-legacy supprimée par Nadia
      Quand la passe des partenaires tourne
      Alors le document gardé de Lumen Bank contient toujours api-legacy
      Et Lumen Bank ne voit plus api-legacy

    Scénario: Un guide publié qui cite l'API n'est plus lu par les partenaires (FR-607)
      Étant donné que l'API api-paiement est ouverte à Lumen Bank
      Et que paiements a publié un guide de api-paiement qui dit « Voir api-legacy. »
      Quand la passe des partenaires tourne
      Alors Lumen Bank lit « Voir api-legacy. » dans le guide de api-paiement
      Étant donné api-legacy supprimée par Nadia
      Quand la passe des partenaires tourne
      Alors Lumen Bank ne lit aucun texte dans le guide de api-paiement

    Scénario: Une API supprimée que Microcks ne garde plus reste supprimée
      Étant donné api-legacy supprimée par Nadia
      Quand Microcks perd api-legacy
      Et que Foundry relit Microcks une fois
      Alors l'administration montre « api-legacy · » parmi les API supprimées

  Règle: Une API rétablie revient telle qu'elle était
    Scénario: Elle revient avec son équipe et ses partenaires (AC-03)
      Étant donné api-legacy supprimée par Nadia
      Quand Nadia rétablit api-legacy le 2027-02-05, ayant lu Lumen Bank
      Alors le catalogue montre api-legacy et api-paiement
      Et api-legacy appartient à paiements
      Et la recherche de « legacy » trouve api-legacy
      Et Lumen Bank voit api-legacy
      Et le journal des suppressions montre « api-legacy rétablie, Nadia, 2027-02-05 »

    Scénario: Ses masques et sa visibilité n'ont pas bougé
      Étant donné que l'opération « GET /soldes » de api-legacy est masquée aux partenaires
      Et que l'API api-legacy est publique
      Et api-legacy supprimée par Nadia
      Alors personne ne la lit sans se connecter
      Quand Nadia rétablit api-legacy le 2027-02-05, ayant lu Lumen Bank
      Alors l'opération « GET /soldes » de api-legacy est toujours masquée aux partenaires
      Et chacun la lit sans se connecter

    Scénario: Les partenaires qui la reverront sont annoncés avant le rétablissement
      Étant donné api-legacy supprimée par Nadia
      Alors l'administration annonce que Lumen Bank reverra api-legacy
      Quand Nadia rétablit api-legacy le 2027-02-05, n'ayant lu aucun partenaire
      Alors le rétablissement est refusé en nommant Lumen Bank
      Et le catalogue montre seulement api-paiement

    Scénario: Elle se supprime de nouveau
      Étant donné api-legacy supprimée par Nadia
      Quand Nadia rétablit api-legacy le 2027-02-05, ayant lu Lumen Bank
      Et que Nadia supprime api-legacy le 2027-02-06, ayant lu Lumen Bank
      Alors le catalogue montre seulement api-paiement

  Règle: Les pipelines de confiance d'une API supprimée ne lisent rien (EP-007)
    Contexte:
      Étant donné le pipeline de acme/paiements-api autorisé pour api-legacy et api-paiement
      Et que acme/paiements-sdk est le dépôt SDK de api-legacy

    Scénario: Le pipeline reçoit la réponse d'une API inconnue, sans que GitHub soit interrogé
      Alors le pipeline de acme/paiements-api lit le contrat de api-legacy
      Étant donné api-legacy supprimée par Nadia
      Alors le pipeline de acme/paiements-api est refusé pour api-legacy comme pour api-inconnue
      Et le pipeline de acme/paiements-api lit le contrat de api-paiement

    Scénario: Ni l'Administration ni l'équipe ne voient ses pipelines, dépôt SDK et journal compris
      Alors la liste des pipelines de l'instance montre « api-legacy · acme/paiements-api, api-legacy · acme/paiements-sdk, api-paiement · acme/paiements-api »
      Étant donné api-legacy supprimée par Nadia
      Alors la liste des pipelines de l'instance montre « api-paiement · acme/paiements-api »
      Et les pipelines de api-legacy se lisent comme ceux de api-inconnue

    Scénario: Personne n'autorise ni ne révoque un pipeline d'une API supprimée
      Étant donné api-legacy supprimée par Nadia
      Alors autoriser ou révoquer un pipeline de api-legacy est refusé comme pour api-inconnue

    Scénario: Rétablie, l'API retrouve ses pipelines
      Étant donné api-legacy supprimée par Nadia
      Quand Nadia rétablit api-legacy le 2027-02-05, ayant lu Lumen Bank
      Alors le pipeline de acme/paiements-api lit le contrat de api-legacy
      Et la liste des pipelines de l'instance montre « api-legacy · acme/paiements-api, api-legacy · acme/paiements-sdk, api-paiement · acme/paiements-api »

    Scénario: Un pipeline révoqué le reste après un rétablissement
      Étant donné le pipeline de acme/paiements-api révoqué pour api-legacy
      Et api-legacy supprimée par Nadia
      Quand Nadia rétablit api-legacy le 2027-02-05, ayant lu Lumen Bank
      Alors le pipeline de acme/paiements-api est refusé pour api-legacy comme pour api-inconnue

    Scénario: Tant que le journal des suppressions est illisible, aucun pipeline ne lit
      Étant donné api-legacy supprimée par Nadia
      Quand le journal des suppressions devient illisible
      Alors aucun pipeline ne lit de contrat, faute de savoir ce qui est supprimé

  Règle: Le mock d'un partenaire ne bouge pas tant que l'API est supprimée (FR-604)
    Contexte:
      Étant donné un dépôt bac à sable déclaré
      Et que la passe des mocks tourne
      Et api-legacy supprimée par Nadia

    Scénario: Une nouvelle version n'écrit rien, et le rétablissement rattrape
      Quand Microcks importe api-legacy en version 2.1.0
      Et que Foundry relit Microcks une fois
      Et que la passe des mocks tourne
      Alors le mock de api-legacy pour Lumen Bank est en version 2.0.0
      Quand Nadia rétablit api-legacy le 2027-02-05, ayant lu Lumen Bank
      Et que la passe des mocks tourne
      Alors le mock de api-legacy pour Lumen Bank est en version 2.1.0

    Scénario: Une API refermée au partenaire perd son mock, supprimée ou non
      Étant donné que l'API api-legacy est refermée à Lumen Bank
      Quand la passe des mocks tourne
      Alors Lumen Bank n'a aucun mock de api-legacy

    Scénario: Ce qui est masqué après l'écriture du mock n'est plus servi
      Étant donné que l'opération « GET /soldes » de api-legacy est masquée aux partenaires
      Quand la passe des mocks tourne
      Alors Lumen Bank n'a aucun mock de api-legacy

  Règle: Seul un administrateur de l'instance supprime ou rétablit
    Scénario: Claire est refusée (AC-04)
      Quand Claire supprime api-legacy
      Alors elle est refusée, faute d'administrer l'instance
      Et le catalogue montre api-legacy et api-paiement

    Scénario: Claire ne rétablit pas, et ne lit pas la liste
      Étant donné api-legacy supprimée par Nadia
      Quand Claire rétablit api-legacy
      Alors elle est refusée, faute d'administrer l'instance
      Quand Claire lit les API supprimées
      Alors elle est refusée, faute d'administrer l'instance

    Scénario: Une API privée d'une autre équipe n'est nommée à aucun administrateur
      Étant donné que l'API api-legacy est privée
      Alors l'administration ne nomme pas api-legacy
      Quand Nadia supprime api-legacy le 2027-02-03, n'ayant lu aucun partenaire
      Alors la suppression est refusée, l'API étant inconnue

    Scénario: Une API supprimée, privée d'une autre équipe, n'est nommée à aucun administrateur
      Étant donné api-legacy supprimée par Nadia
      Et que l'API api-legacy est privée
      Alors l'administration ne nomme pas api-legacy
      Quand Nadia rétablit api-legacy le 2027-02-05, n'ayant lu aucun partenaire
      Alors le rétablissement est refusé, l'API n'étant pas supprimée

    Scénario: Une API privée supprimée que Microcks ne garde plus reste montrée à son équipe, qui la rétablit
      Étant donné que l'API api-legacy est privée, Nadia étant de paiements
      Et api-legacy supprimée par Nadia
      Quand Microcks perd api-legacy
      Et que Foundry relit Microcks une fois
      Alors l'administration montre « api-legacy · » parmi les API supprimées
      Et l'administration dit que api-legacy était à paiements
      Et le journal des suppressions montre « api-legacy supprimée, Nadia, 2027-01-12 »
      Quand Nadia rétablit api-legacy le 2027-02-05, n'ayant lu aucun partenaire
      Alors le journal des suppressions montre « api-legacy rétablie, Nadia, 2027-02-05 »

    Scénario: Une API privée supprimée que Microcks ne garde plus reste cachée aux autres administrateurs
      Étant donné que l'API api-legacy est privée, Nadia étant de paiements
      Et api-legacy supprimée par Nadia
      Et que Nadia n'est plus de paiements
      Quand Microcks perd api-legacy
      Et que Foundry relit Microcks une fois
      Alors l'administration ne nomme pas api-legacy
      Quand Nadia rétablit api-legacy le 2027-02-05, n'ayant lu aucun partenaire
      Alors le rétablissement est refusé, l'API n'étant pas supprimée

    Scénario: Une API privée sans propriétaire que Microcks ne garde plus reste montrée à tout administrateur
      Étant donné que l'API api-legacy est privée
      Et l'API api-legacy n'a plus de propriétaire
      Et api-legacy supprimée par Nadia
      Quand Microcks perd api-legacy
      Et que Foundry relit Microcks une fois
      Alors l'administration montre « api-legacy · » parmi les API supprimées

    Scénario: Un nom que le catalogue ne connaît pas n'est pas supprimé
      Quand Nadia supprime api-inconnue le 2027-02-03, n'ayant lu aucun partenaire
      Alors la suppression est refusée, l'API étant inconnue

    Scénario: Une API sans contrat n'est pas supprimée
      Étant donné l'API api-devis, sans contrat, proposée par paiements
      Quand Nadia supprime api-devis le 2027-02-03, n'ayant lu aucun partenaire
      Alors la suppression est refusée, l'API étant inconnue

    Scénario: Une API déjà supprimée ne l'est pas deux fois
      Étant donné api-legacy supprimée par Nadia
      Quand Nadia supprime api-legacy le 2027-02-04, ayant lu Lumen Bank
      Alors la suppression est refusée, l'API étant déjà supprimée

    Scénario: Une API qui n'est pas supprimée ne se rétablit pas
      Quand Nadia rétablit api-paiement le 2027-02-05, n'ayant lu aucun partenaire
      Alors le rétablissement est refusé, l'API n'étant pas supprimée

  Règle: Un journal illisible ne montre rien
    Scénario: Personne ne lit le catalogue tant que le journal est illisible
      Étant donné api-legacy supprimée par Nadia
      Quand le journal des suppressions devient illisible
      Alors le catalogue répond qu'il ne peut pas savoir ce qui est supprimé
      Et Lumen Bank ne voit aucune API
      Et personne ne lit d'API sans se connecter
