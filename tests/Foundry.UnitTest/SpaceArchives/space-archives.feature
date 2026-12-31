# language: fr
@space-archives
Fonctionnalité: Archiver un espace dont les API sont transférées, puis le rétablir
  En tant qu'administratrice de l'instance
  Je veux archiver l'espace d'une équipe une fois ses API transférées, et pouvoir le rétablir
  Afin qu'une équipe dissoute n'ait plus d'espace, sans rien perdre de ce qu'elle a laissé

  Contexte:
    Étant donné que Nadia administre l'instance
    Et l'espace livraison, affiché « Équipe Livraison », dont le dépôt est acme/livraison-api
    Et l'espace paiements, connu des seuls réglages, dont le dépôt est acme/paiements-api
    Et que Karim est Contributeur de livraison, Claire Contributrice de paiements et Inès Administratrice de paiements
    Et que le catalogue a été lu

  @AC-01
  Scénario: un espace sans API est archivé
    Quand Nadia archive livraison le 2027-01-20
    Alors Karim ne voit plus livraison
    Et le journal des archivages montre « livraison archivé · Nadia, 2027-01-20 »
    Et l'administration ne liste plus livraison parmi les espaces, et le montre archivé par Nadia sous le nom « Équipe Livraison »

  @AC-02
  Scénario: un espace qui possède des API n'est pas archivé
    Étant donné api-paiement, importée de acme/paiements-api
    Et api-facture, importée de acme/paiements-api
    Quand Nadia tente d'archiver paiements
    Alors elle lit « 2 API à transférer d'abord : api-facture, api-paiement »
    Et en anglais « 2 APIs to transfer first: api-facture, api-paiement »
    Et Claire est Contributrice de paiements

  Scénario: une seule API à transférer se lit au singulier
    Étant donné api-facture, importée de acme/paiements-api
    Quand Nadia tente d'archiver paiements
    Alors elle lit « 1 API à transférer d'abord : api-facture »
    Et en anglais « 1 API to transfer first: api-facture »

  Scénario: une API privée à l'espace l'empêche aussi, sans que son nom soit dit
    Étant donné api-secrete, importée de acme/paiements-api et privée
    Quand Nadia tente d'archiver paiements
    Alors elle lit « API privées à l'espace, à transférer d'abord : 1. Seuls ses membres lisent leurs noms : donnez-vous un rôle dans l'espace pour les lire »
    Étant donné api-facture, importée de acme/paiements-api
    Quand Nadia tente d'archiver paiements
    Alors elle lit « API à transférer d'abord : api-facture, et des API privées à l'espace : 1. Seuls ses membres lisent les noms de celles-ci : donnez-vous un rôle dans l'espace pour les lire »

  Scénario: une fois ses API transférées, l'espace est archivé, même connu des seuls réglages
    Étant donné api-facture, importée de acme/paiements-api
    Et que Nadia affecte api-facture à livraison
    Quand Nadia archive paiements le 2027-01-20
    Alors Claire ne voit plus paiements
    Et api-facture appartient à livraison

  Scénario: une API seulement affectée à l'espace compte parmi celles à transférer
    Étant donné api-facture, importée de acme/paiements-api
    Et que Nadia affecte api-facture à livraison
    Quand Nadia tente d'archiver livraison
    Alors elle lit « 1 API à transférer d'abord : api-facture »

  Scénario: aucun espace n'est archivé tant que Foundry ne sait pas quelles API il possède
    Étant donné que le catalogue n'a pas encore été lu
    Quand Nadia tente d'archiver livraison
    Alors elle lit « Le catalogue n'a pas encore été lu : réessayez dans quelques minutes »
    Et Karim est Contributeur de livraison

  Scénario: une API affectée à l'espace que Microcks n'a plus compte encore parmi celles à transférer
    Étant donné api-colis, importée de acme/livraison-api
    Et api-stock, importée de acme/stock-api
    Et que Nadia affecte api-stock à livraison
    Et que Microcks n'a plus api-stock
    Quand Nadia tente d'archiver livraison
    Alors elle lit « 2 API à transférer d'abord : api-colis, api-stock »

  Scénario: une API privée que Microcks n'a plus compte aussi, sans que son nom soit dit
    Étant donné api-secrete, importée de acme/stock-api et privée
    Et que Nadia affecte api-secrete à livraison
    Et que Microcks n'a plus api-secrete
    Quand Nadia tente d'archiver livraison
    Alors elle lit « API privées à l'espace, à transférer d'abord : 1. Seuls ses membres lisent leurs noms : donnez-vous un rôle dans l'espace pour les lire »

  Scénario: une API affectée à l'espace, supprimée puis perdue par Microcks, ne compte plus
    Étant donné api-stock, importée de acme/stock-api
    Et que Nadia affecte api-stock à livraison
    Et api-stock supprimée par Nadia
    Et que Microcks n'a plus api-stock
    Quand Nadia archive livraison le 2027-01-20
    Alors Karim ne voit plus livraison

  @AC-03
  Scénario: un espace rétabli rend à chacun le rôle qu'il avait
    Étant donné livraison archivé par Nadia
    Quand Nadia rétablit livraison le 2027-02-03
    Alors Karim est Contributeur de livraison
    Et le journal des archivages montre « livraison rétabli · Nadia, 2027-02-03 »
    Et aucun espace n'est archivé

  @AC-04
  Scénario: une administratrice d'espace n'archive pas son espace
    Quand Inès tente d'archiver paiements
    Alors elle est refusée, faute d'administrer l'instance
    Et Claire est Contributrice de paiements

  Scénario: seule une administratrice de l'instance rétablit un espace et lit ceux qui sont archivés
    Étant donné paiements archivé par Nadia
    Quand Inès tente de rétablir paiements
    Alors elle est refusée, faute d'administrer l'instance
    Quand Inès tente de lire les espaces archivés
    Alors elle est refusée, faute d'administrer l'instance

  Scénario: on n'archive ni un espace archivé, ni un inconnu, et on ne rétablit que ce qui est archivé
    Étant donné livraison archivé par Nadia
    Quand Nadia tente d'archiver livraison
    Alors elle lit « L'espace livraison est déjà archivé »
    Quand Nadia tente d'archiver fantome
    Alors elle lit « Foundry ne connaît aucun espace fantome »
    Quand Nadia tente de rétablir paiements
    Alors elle lit « L'espace paiements n'est pas archivé »

  Plan du Scénario: l'identifiant d'un espace archivé ne sert jamais à un autre
    Étant donné <espace> archivé par Nadia
    Quand Nadia tente de créer l'espace <espace>
    Alors elle lit « Cet identifiant est déjà pris »

    Exemples:
      | espace    |
      | livraison |
      | paiements |

  Scénario: rien ne se décide dans un espace archivé, qui revient tel qu'il était
    Étant donné api-colis, importée de acme/livraison-api
    Et que Nadia affecte api-colis à livraison
    Et que Karim peut modifier api-colis dans livraison
    Et api-stock, importée de acme/stock-api
    Et api-colis supprimée par Nadia
    Et livraison archivé par Nadia
    Et que Nadia restaure api-colis
    Quand Nadia tente de renommer livraison
    Alors elle lit « L'espace livraison est archivé : rien n'y change tant qu'il n'est pas rétabli »
    Et en anglais « Space livraison is archived: nothing changes in it until it is restored »
    Quand Nadia tente de donner un rôle à Claire dans livraison
    Alors elle lit « L'espace livraison est archivé : rien n'y change tant qu'il n'est pas rétabli »
    Quand Nadia tente de retirer le droit de Karim sur api-colis dans livraison
    Alors elle lit « L'espace livraison est archivé : rien n'y change tant qu'il n'est pas rétabli »
    Quand Nadia tente de rattacher acme/stock-api à livraison
    Alors elle lit « L'espace livraison est archivé : rien n'y change tant qu'il n'est pas rétabli »
    Quand Nadia tente de détacher acme/livraison-api de livraison
    Alors elle lit « L'espace livraison est archivé : rien n'y change tant qu'il n'est pas rétabli »
    Quand Nadia tente d'affecter api-stock à livraison
    Alors elle lit « L'espace livraison est archivé : rien n'y change tant qu'il n'est pas rétabli »
    Quand Nadia tente de retirer api-colis à l'espace auquel elle est affectée
    Alors elle lit « L'espace livraison est archivé : rien n'y change tant qu'il n'est pas rétabli »
    Quand Claire tente de demander à rejoindre livraison
    Alors elle lit « Foundry ne connaît aucun espace livraison »
    Quand Nadia rétablit livraison le 2027-02-03
    Alors Karim est Contributeur de livraison
    Et Karim peut encore modifier api-colis dans livraison
    Et livraison a pour dépôt acme/livraison-api
    Et api-colis appartient à livraison

  Scénario: une API confiée à un autre espace emporte les droits donnés sur elle dans l'espace archivé
    Étant donné api-colis, importée de acme/livraison-api
    Et que Karim peut modifier api-colis dans livraison
    Et api-colis supprimée par Nadia
    Et livraison archivé par Nadia
    Et que Nadia restaure api-colis
    Quand Nadia affecte api-colis à paiements
    Alors api-colis appartient à paiements
    Et livraison ne donne plus aucun droit sur api-colis

  Scénario: rattacher à un autre espace le dépôt d'un espace archivé se confirme, et son rétablissement dit qui le partage
    Étant donné livraison archivé par Nadia
    Quand Nadia tente de rattacher acme/livraison-api à paiements
    Alors elle lit « Noté aussi pour livraison, archivé, qui le partagera s'il est rétabli »
    Et en anglais « Also noted for livraison, archived, which will share it once restored »
    Quand Nadia rattache acme/livraison-api à paiements après avoir lu livraison
    Et Microcks importe api-colis de acme/livraison-api
    Alors api-colis appartient à paiements
    Quand Nadia rétablit livraison le 2027-02-03
    Alors Nadia lit que livraison partage acme/livraison-api avec paiements
    Et api-colis appartient à livraison et à paiements

  Scénario: un espace rétabli dont personne n'a pris les dépôts ne partage rien
    Étant donné livraison archivé par Nadia
    Quand Nadia rétablit livraison le 2027-02-03
    Alors Nadia lit que livraison ne partage aucun dépôt

  Scénario: une API importée ensuite d'un dépôt de l'espace archivé est sans propriétaire
    Étant donné livraison archivé par Nadia
    Quand Microcks importe api-colis de acme/livraison-api
    Alors api-colis est sans propriétaire
    Et livraison ne reçoit aucune pull request
    Quand Nadia rétablit livraison le 2027-02-03
    Alors api-colis appartient à livraison

  Scénario: il en est de même quand un réglage rattache le dépôt
    Étant donné paiements archivé par Nadia
    Quand Microcks importe api-facture de acme/paiements-api
    Alors api-facture est sans propriétaire

  Scénario: les demandes en attente se closent avec l'espace, pour de bon
    Étant donné que Claire a demandé à rejoindre livraison
    Quand Nadia archive livraison le 2027-01-20
    Alors Claire lit « Demande close : espace archivé » pour livraison
    Et Nadia n'a aucune demande à accepter
    Quand Nadia rétablit livraison le 2027-02-03
    Alors Claire peut demander à rejoindre livraison
    Et Nadia n'a aucune demande à accepter

  Scénario: une demande faite après le rétablissement attend une réponse
    Étant donné livraison archivé par Nadia
    Et livraison rétabli par Nadia
    Et que Claire a demandé à rejoindre livraison
    Alors Nadia a une demande à accepter, de Claire

  Scénario: les revendications en attente se closent avec l'espace, pour de bon
    Étant donné api-stock, importée de acme/stock-api
    Et que Karim a revendiqué api-stock pour livraison
    Quand Nadia archive livraison le 2027-01-20
    Alors Karim lit « Demande close : espace archivé » pour api-stock
    Et Claire ne lit rien de cette revendication
    Et Nadia n'a aucune revendication à valider
    Et api-stock est sans propriétaire
    Quand Nadia rétablit livraison le 2027-02-03
    Alors Karim ne lit plus de revendication close
    Et Nadia n'a aucune revendication à valider
    Et Karim peut revendiquer api-stock pour livraison

  Scénario: un espace archivé ne compte plus comme une autre équipe, et recompte une fois rétabli
    Étant donné api-stock, importée de acme/stock-api
    Et que Claire a revendiqué api-stock pour paiements
    Alors Karim lit à valider « api-stock pour paiements »
    Étant donné livraison archivé par Nadia
    Alors Karim ne lit rien à valider
    Quand Karim tente de valider la revendication de paiements
    Alors elle lit « Il faut être Contributeur ou Administrateur d'une autre équipe »
    Et api-stock est sans propriétaire
    Quand Nadia rétablit livraison le 2027-02-03
    Alors Karim lit à valider « api-stock pour paiements »
    Quand Karim tente de valider la revendication de paiements
    Alors api-stock appartient à paiements

  Scénario: un espace archivé pendant que la validation s'enregistre ne compte déjà plus
    Étant donné api-stock, importée de acme/stock-api
    Et que Claire a revendiqué api-stock pour paiements
    Et que pendant la validation, Nadia archive livraison
    Quand Karim tente de valider la revendication de paiements
    Alors elle lit « Il faut être Contributeur ou Administrateur d'une autre équipe »
    Et api-stock est sans propriétaire

  Scénario: une revendication d'un espace archivé n'est plus à valider, ni comptée parmi plusieurs équipes, même une fois l'espace rétabli
    Étant donné api-stock, importée de acme/stock-api
    Et l'espace checkout, dont Léa est Contributrice
    Et que Karim a revendiqué api-stock pour livraison
    Alors Léa lit à valider « api-stock pour livraison »
    Étant donné que Claire a revendiqué api-stock pour paiements
    Alors Léa lit à valider « api-stock pour livraison : Plusieurs équipes la revendiquent, un administrateur tranche, api-stock pour paiements : Plusieurs équipes la revendiquent, un administrateur tranche »
    Étant donné livraison archivé par Nadia
    Alors Léa lit à valider « api-stock pour paiements »
    Quand Léa tente de valider la revendication de livraison
    Alors elle lit « Cette revendication n'attend plus de réponse : quelqu'un l'a tranchée ou retirée, ou l'API a reçu un propriétaire »
    Quand Nadia rétablit livraison le 2027-02-03
    Alors Léa lit à valider « api-stock pour paiements »
    Quand Léa tente de valider la revendication de livraison
    Alors elle lit « Cette revendication n'attend plus de réponse : quelqu'un l'a tranchée ou retirée, ou l'API a reçu un propriétaire »
    Quand Léa tente de valider la revendication de paiements
    Alors api-stock appartient à paiements

  Scénario: une revendication dont l'espace est archivé pendant la validation n'est pas validée
    Étant donné api-stock, importée de acme/stock-api
    Et que Karim a revendiqué api-stock pour livraison
    Et que pendant la validation, Nadia archive livraison
    Quand Claire tente de valider la revendication de livraison
    Alors elle lit « Cette revendication n'attend plus de réponse : quelqu'un l'a tranchée ou retirée, ou l'API a reçu un propriétaire »
    Et api-stock est sans propriétaire

  Scénario: un espace archivé n'est plus celui de qui a revendiqué, et le redevient une fois rétabli
    Étant donné api-stock, importée de acme/stock-api
    Et que Karim est aussi Contributeur de paiements
    Et que Karim a revendiqué api-stock pour livraison
    Alors Karim lit à valider « api-stock pour livraison : Vous êtes membre de l'équipe qui revendique »
    Étant donné livraison archivé par Nadia
    Alors Karim ne lit rien à valider
    Et livraison n'est plus un espace de Karim, même relu pendant une validation
    Quand Nadia rétablit livraison le 2027-02-03
    Alors livraison est un espace de Karim, même relu pendant une validation
    Étant donné que Karim a revendiqué api-stock pour livraison
    Alors Karim lit à valider « api-stock pour livraison : Vous êtes membre de l'équipe qui revendique »
    Quand Karim tente de valider la revendication de livraison
    Alors elle lit « Vous êtes membre de l'équipe qui revendique »

  Scénario: une revendication validée avant l'archivage n'est pas dite close par lui
    Étant donné api-stock, importée de acme/stock-api
    Et que Karim a revendiqué api-stock pour livraison
    Et que Nadia valide la revendication de api-stock
    Et que Nadia affecte api-stock à paiements
    Quand Nadia archive livraison le 2027-01-20
    Alors Karim ne lit plus de revendication close

  Scénario: une revendication déjà close par une affectation n'est pas dite close par l'archivage
    Étant donné api-stock, importée de acme/stock-api
    Et que Karim a revendiqué api-stock pour livraison
    Et que Nadia affecte api-stock à paiements
    Quand Nadia archive livraison le 2027-01-20
    Alors Karim ne lit plus de revendication close

  Scénario: une revendication déjà close par le rattachement du dépôt n'est pas dite close par l'archivage
    Étant donné api-stock, importée de acme/stock-api
    Et que Karim a revendiqué api-stock pour livraison
    Et que Nadia rattache acme/stock-api à paiements
    Quand Nadia archive livraison le 2027-01-20
    Alors Karim ne lit plus de revendication close

  Scénario: une API supprimée ne compte pas parmi celles à transférer, et revient sans propriétaire
    Étant donné api-colis, importée de acme/livraison-api
    Et api-colis supprimée par Nadia
    Quand Nadia archive livraison le 2027-01-20
    Et Nadia restaure api-colis
    Alors api-colis est sans propriétaire

  Scénario: les partenaires ne lisent plus une API restaurée sans propriétaire, et la relisent avec son espace
    Étant donné api-colis, importée de acme/livraison-api et ouverte à Lumen Bank
    Et api-colis supprimée par Nadia
    Et livraison archivé par Nadia
    Quand Nadia restaure api-colis
    Alors Lumen Bank ne lit aucune API
    Quand Nadia rétablit livraison le 2027-02-03
    Alors Lumen Bank lit api-colis

  Scénario: une API affectée pendant l'archivage l'emporte
    Étant donné api-stock, importée de acme/stock-api
    Et que pendant l'archivage, Nadia affecte api-stock à livraison
    Quand Nadia tente d'archiver livraison
    Alors elle lit « 1 API à transférer d'abord : api-stock »
    Et Karim est Contributeur de livraison

  Scénario: un dépôt rattaché pendant l'archivage ne laisse aucune API à l'espace archivé
    Étant donné api-stock, importée de acme/stock-api
    Et que pendant l'archivage, Nadia rattache acme/stock-api à livraison
    Quand Nadia archive livraison le 2027-01-20
    Alors api-stock est sans propriétaire

  Scénario: un jeton personnel de l'espace archivé n'ouvre plus rien
    Étant donné un jeton de Karim pour livraison
    Quand Nadia archive livraison le 2027-01-20
    Alors le jeton de Karim est refusé
    Quand Nadia rétablit livraison le 2027-02-03
    Alors le jeton de Karim ouvre livraison

  Scénario: un pipeline de confiance de l'espace archivé ne lit plus de contrat
    Étant donné api-colis, importée de acme/livraison-api
    Et le pipeline de acme/livraison-api autorisé pour api-colis
    Et api-colis supprimée par Nadia
    Et livraison archivé par Nadia
    Quand Nadia restaure api-colis
    Alors le pipeline de acme/livraison-api est refusé pour api-colis
    Quand Nadia rétablit livraison le 2027-02-03
    Alors le pipeline de acme/livraison-api lit le contrat de api-colis

  Scénario: un espace archivé n'est plus averti des changements des API qu'il suit
    Étant donné que livraison suit api-facture
    Et que livraison déclare le service expedition
    Quand Nadia archive livraison le 2027-01-20
    Alors personne n'est averti pour api-facture
    Et personne n'est averti pour le service expedition
    Quand Nadia rétablit livraison le 2027-02-03
    Alors livraison est averti pour api-facture
    Et livraison est averti pour le service expedition

  Scénario: les pull requests d'un espace archivé ne sont plus suivies jusqu'à son rétablissement
    Étant donné une pull request ouverte par livraison
    Quand Nadia archive livraison le 2027-01-20
    Alors aucune pull request n'est suivie
    Et la pull request de livraison est toujours notée
    Quand Nadia rétablit livraison le 2027-02-03
    Alors les pull requests de livraison sont suivies

  Scénario: une pull request qui attendait sa fusion automatique n'est plus fusionnée, même une fois l'espace rétabli
    Étant donné une pull request de livraison dont la fusion automatique attend GitHub
    Quand Nadia archive livraison le 2027-01-20
    Et Foundry relance les fusions en attente, GitHub disant la pull request prête
    Alors la fusion automatique est arrêtée, le dépôt n'étant plus à livraison
    Quand Nadia rétablit livraison le 2027-02-03
    Et Foundry relance les fusions en attente, GitHub disant la pull request prête
    Alors GitHub n'a fusionné aucune pull request

  Scénario: un journal des affectations illisible n'empêche pas de rétablir un espace, et c'est lui qui est nommé
    Étant donné livraison archivé par Nadia
    Quand le journal des affectations devient illisible
    Et Nadia tente d'archiver paiements
    Alors elle lit « Foundry ne sait plus à quel espace appartient chaque API : le journal des affectations ne se lit plus. Un opérateur doit le réparer »
    Quand Nadia rétablit livraison le 2027-02-03
    Alors Karim est Contributeur de livraison
    Et Nadia lit que livraison ne partage aucun dépôt

  Scénario: un journal illisible n'ouvre rien et n'archive rien
    Étant donné api-colis, importée de acme/livraison-api
    Et livraison toujours ouvert
    Quand le journal des archivages devient illisible
    Alors personne ne lit son espace
    Et personne ne peut dire à qui est api-colis
    Quand Nadia tente d'archiver paiements
    Alors elle lit « Foundry ne sait plus quels espaces sont archivés : le journal des archivages ne se lit plus, personne n'y travaille donc. Réessayez ; si cela dure, un opérateur doit le réparer »

  Scénario: un administrateur de l'instance consulte encore un espace archivé
    Étant donné livraison archivé par Nadia
    Quand Nadia consulte livraison
    Alors elle lit « (aucun refus) »
