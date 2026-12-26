# language: fr
@api-assignments
Fonctionnalité: Affecter une API à un espace, la transférer ou retirer son affectation
  L'administratrice de l'instance donne une API à un seul espace, quel que soit le dépôt d'où elle est importée.
  L'affectation l'emporte sur le dépôt dès la requête suivante, chaque décision est tracée.

  Contexte:
    Étant donné les espaces paiements et checkout
    Et acme/checkout-api, rattaché à checkout par les réglages de l'instance

  Scénario: AC-01 Une API affectée appartient à l'espace choisi
    Étant donné api-paiement, importée sans dépôt rattaché
    Et les API sans propriétaire sont « api-paiement »
    Quand Nadia affecte api-paiement à paiements le 2026-12-25
    Alors la page d'api-paiement montre paiements comme équipe
    Et aucune API n'est sans propriétaire
    Et le journal des affectations affiche « Nadia · 2026-12-25 · api-paiement affectée à paiements »
    Et Claire, Contributrice de paiements, peut modifier api-paiement

  Scénario: AC-02 Une affectation l'emporte sur le dépôt
    Étant donné api-facture, importée de acme/checkout-api
    Et la page d'api-facture montre checkout comme équipe
    Quand Nadia affecte api-facture à paiements le 2026-12-25
    Alors Claire, Contributrice de paiements, peut modifier api-facture
    Et Karim, Contributeur de checkout seulement, ne peut plus modifier api-facture

  Scénario: AC-03 Retirer l'affectation rend l'API à l'espace de son dépôt
    Étant donné api-facture, importée de acme/checkout-api
    Et que Nadia a affecté api-facture à paiements le 2026-12-25
    Quand Nadia retire l'affectation d'api-facture le 2026-12-26
    Alors la page d'api-facture montre checkout comme équipe
    Et le journal des affectations affiche « Nadia · 2026-12-26 · api-facture retirée de paiements »

  Plan du Scénario: AC-04 Seul un administrateur de l'instance affecte une API, quoi qu'il tente
    Étant donné api-stock, importée sans dépôt rattaché
    Quand Inès, administratrice de paiements seulement, tente de <tentative>
    Alors elle est refusée car elle n'administre pas l'instance
    Et les API sans propriétaire sont « api-stock »

    Exemples:
      | tentative                         |
      | affecter api-stock à paiements    |
      | affecter api-inconnue à inconnu   |
      | retirer l'affectation d'api-stock |
      | lire les affectations             |

  Scénario: AC-05 Sans dépôt rattaché, l'API redevient sans propriétaire
    Étant donné api-paiement, importée sans dépôt rattaché
    Et que Nadia a affecté api-paiement à paiements le 2026-12-25
    Quand Nadia retire l'affectation d'api-paiement le 2026-12-26
    Alors api-paiement n'a plus de propriétaire
    Et les API sans propriétaire sont « api-paiement »

  Scénario: Exemple 6 Un droit sur une seule API ne suit pas l'API, et ne revient pas avec elle
    Étant donné api-facture, importée de acme/checkout-api
    Et Karim, Lecteur de checkout, a reçu le droit « Modifier » sur la seule api-facture
    Quand Nadia affecte api-facture à paiements le 2026-12-25
    Alors Karim ne peut plus modifier api-facture
    Et le journal des droits de checkout affiche « Nadia · 2026-12-25 · api-facture : droit retiré à karim@acme.example »
    Quand Nadia retire l'affectation d'api-facture le 2026-12-26
    Alors la page d'api-facture montre checkout comme équipe
    Et Karim ne peut plus modifier api-facture

  Scénario: Un droit sur une seule API de l'espace choisi reste, puis cesse avec l'affectation
    Étant donné api-paiement, importée sans dépôt rattaché
    Et que Nadia a affecté api-paiement à paiements le 2026-12-25
    Et Karim, Lecteur de paiements, a reçu le droit « Modifier » sur la seule api-paiement
    Quand Nadia retire l'affectation d'api-paiement le 2026-12-26
    Alors aucun droit sur api-paiement ne reste dans paiements

  Scénario: Un droit reste quand l'espace garde l'API par son dépôt
    Étant donné api-facture, importée de acme/checkout-api
    Et Karim, Lecteur de checkout, a reçu le droit « Modifier » sur la seule api-facture
    Et que Nadia a affecté api-facture à checkout le 2026-12-25
    Quand Nadia retire l'affectation d'api-facture le 2026-12-26
    Alors Karim, Lecteur de checkout, peut encore modifier api-facture

  Scénario: Exemple 7 La confirmation nomme les partenaires, et leur accès suit l'API
    Étant donné api-paiement, importée sans dépôt rattaché
    Et que Nadia a affecté api-paiement à paiements le 2026-12-25
    Et api-paiement est ouverte à Lumen Bank
    Quand Nadia tente d'affecter api-paiement à checkout le 2026-12-26
    Alors elle lit « Ouverte à Lumen Bank : cet accès suit l'API »
    Et la page d'api-paiement montre paiements comme équipe
    Quand Nadia confirme l'affectation d'api-paiement à checkout, ayant lu « Lumen Bank »
    Alors la page d'api-paiement montre checkout comme équipe
    Et api-paiement reste ouverte à Lumen Bank

  Scénario: Exemple 7 Un partenaire arrivé depuis la lecture demande une nouvelle confirmation
    Étant donné api-paiement, importée sans dépôt rattaché
    Et api-paiement est ouverte à Lumen Bank
    Et que Nadia a lu « Lumen Bank », puis api-paiement est ouverte à Nordia
    Quand Nadia confirme l'affectation d'api-paiement à checkout, ayant lu « Lumen Bank »
    Alors elle lit « Ouverte à Lumen Bank, Nordia : cet accès suit l'API »
    Et api-paiement n'a plus de propriétaire

  Scénario: Exemple 7 Un partenaire arrivé pendant que la décision s'enregistre demande une nouvelle confirmation
    Étant donné api-paiement, importée sans dépôt rattaché
    Et que Nadia a affecté api-paiement à paiements le 2026-12-25
    Et api-paiement s'ouvre à Lumen Bank pendant que la décision s'enregistre
    Quand Nadia tente d'affecter api-paiement à checkout le 2026-12-26
    Alors elle lit « Ouverte à Lumen Bank : cet accès suit l'API »
    Quand Nadia tente de retirer l'affectation d'api-paiement le 2026-12-26
    Alors elle lit « Accès perdu pour des partenaires : api-paiement (Lumen Bank) »
    Et la page d'api-paiement montre paiements comme équipe

  Scénario: Exemple 7 Un retrait nomme aussi les partenaires
    Étant donné api-paiement, importée sans dépôt rattaché
    Et que Nadia a affecté api-paiement à paiements le 2026-12-25
    Et api-paiement est ouverte à Lumen Bank
    Quand Nadia tente de retirer l'affectation d'api-paiement le 2026-12-26
    Alors elle lit « Accès perdu pour des partenaires : api-paiement (Lumen Bank) »
    Et la page d'api-paiement montre paiements comme équipe

  Scénario: Une API affectée passe d'un seul espace à un seul autre
    Étant donné api-paiement, importée sans dépôt rattaché
    Et que Nadia a affecté api-paiement à paiements le 2026-12-25
    Quand Nadia affecte api-paiement à checkout le 2026-12-26
    Alors la page d'api-paiement montre checkout comme équipe

  Scénario: L'affectation tient à toutes les versions, et à l'API réimportée sous le même nom
    Étant donné api-facture, importée de acme/checkout-api
    Et que Nadia a affecté api-facture à paiements le 2026-12-25
    Et api-facture est ouverte à Lumen Bank
    Quand api-facture disparaît du catalogue
    Alors l'affectation d'api-facture à paiements se lit encore, ouverte à Lumen Bank
    Quand api-facture revient en version 2.0, importée de acme/checkout-api
    Alors la page d'api-facture montre paiements comme équipe

  Plan du Scénario: Une demande qui ne change rien, ou que Foundry ne connaît pas, est refusée
    Étant donné api-paiement, importée sans dépôt rattaché
    Et que Nadia a affecté api-paiement à paiements le 2026-12-25
    Quand Nadia tente d'affecter <API> à <espace> le 2026-12-26
    Alors elle lit « <refus> »

    Exemples:
      | API          | espace    | refus                                              |
      | api-paiement | paiements | Cette API est déjà affectée à cet espace           |
      | api-inconnue | paiements | Le catalogue n'a aucune API api-inconnue à affecter |
      | api-paiement | inconnu   | Foundry ne connaît aucun espace inconnu            |

  Scénario: Une API que rien n'affecte ne se retire pas
    Étant donné api-facture, importée de acme/checkout-api
    Quand Nadia tente de retirer l'affectation d'api-facture le 2026-12-26
    Alors elle lit « Cette API n'est affectée à aucun espace »

  Scénario: Une API privée d'une autre équipe n'est ni nommée ni affectée, une API privée sans propriétaire l'est
    Étant donné api-facture, importée de acme/checkout-api et privée
    Et Nadia ne lit pas le nom d'api-facture dans les affectations
    Quand Nadia tente d'affecter api-facture à paiements le 2026-12-25
    Alors elle lit « Le catalogue n'a aucune API api-facture à affecter »
    Étant donné api-paiement, importée sans dépôt rattaché et privée
    Et les API sans propriétaire sont « api-paiement »
    Quand Nadia affecte api-paiement à paiements le 2026-12-25
    Alors la page d'api-paiement montre paiements comme équipe
    Et Nadia ne lit pas le nom d'api-paiement dans les affectations

  Scénario: Une API privée affectée au mauvais espace se retrouve en se donnant un rôle dans cet espace
    Étant donné api-paiement, importée sans dépôt rattaché et privée
    Et que Nadia a affecté api-paiement à paiements le 2026-12-25
    Et Nadia ne lit pas le nom d'api-paiement dans les affectations
    Quand Nadia se donne un rôle dans paiements
    Alors Nadia lit encore l'affectation d'api-paiement à paiements
    Quand Nadia affecte api-paiement à checkout le 2026-12-26
    Alors la page d'api-paiement montre checkout comme équipe

  Scénario: L'affectation d'une API privée absente du catalogue se retire, depuis l'espace qui l'a
    Étant donné api-paiement, importée sans dépôt rattaché et privée
    Et que Nadia a affecté api-paiement à paiements le 2026-12-25
    Quand api-paiement disparaît du catalogue
    Alors Nadia ne lit pas le nom d'api-paiement dans les affectations
    Quand Nadia tente de retirer l'affectation d'api-paiement le 2026-12-26
    Alors elle lit « Cette API n'est affectée à aucun espace »
    Quand Nadia se donne un rôle dans paiements
    Alors Nadia lit encore l'affectation d'api-paiement à paiements
    Quand Nadia retire l'affectation d'api-paiement le 2026-12-26
    Alors api-paiement n'est plus affectée à aucun espace
    Et Nadia ne lit pas le nom d'api-paiement dans les affectations

  Scénario: Une affectation compte même quand Microcks ne répond pas
    Étant donné api-facture, importée de acme/checkout-api
    Et que Nadia a affecté api-facture à paiements le 2026-12-25
    Quand Microcks ne répond plus
    Alors Karim, Contributeur de checkout seulement, ne peut pas proposer un contrat d'api-facture
    Et Claire, Contributrice de paiements, peut proposer un contrat d'api-facture

  Scénario: Un journal illisible n'ouvre aucun droit, et Foundry ne décide plus rien tant qu'il n'est pas réparé
    Étant donné api-facture, importée de acme/checkout-api
    Et une ligne du journal des affectations que rien ne permet de lire
    Alors personne ne sait à qui api-facture appartient
    Et Karim, Contributeur de checkout seulement, ne peut pas proposer un contrat d'api-facture car le journal ne se lit plus
    Et les noms à taire aux partenaires sont inconnus
    Quand Nadia tente d'affecter api-facture à paiements le 2026-12-26
    Alors elle lit « Foundry ne sait plus à quel espace appartient chaque API : le journal des affectations ne se lit plus. Un opérateur doit le réparer »
    Et l'exploitant lit une seule fois pourquoi

  Scénario: L'espace d'une affectation retirée reste un nom de l'entreprise à taire aux partenaires
    Étant donné api-paiement, importée sans dépôt rattaché
    Et que Nadia a affecté api-paiement à paiements le 2026-12-25
    Quand Nadia retire l'affectation d'api-paiement le 2026-12-26
    Alors paiements fait partie des noms à taire aux partenaires

  Scénario: Exemple 1 Retirer la dernière équipe d'une API ouverte nomme d'abord les partenaires qui la perdent
    Étant donné api-facture, importée sans dépôt rattaché
    Et que Nadia a affecté api-facture à checkout le 2026-12-25
    Et api-facture est ouverte à Lumen Bank
    Alors avant de retirer l'affectation d'api-facture, Nadia lit « Lumen Bank n'y aura plus accès »
    Quand Nadia tente de retirer l'affectation d'api-facture le 2026-12-26
    Alors elle lit « Accès perdu pour des partenaires : api-facture (Lumen Bank) »
    Et la page d'api-facture montre checkout comme équipe
    Quand Nadia confirme le retrait de l'affectation d'api-facture, ayant lu « Lumen Bank n'y aura plus accès »
    Alors aucun refus
    Et api-facture n'a plus de propriétaire
    Et api-facture reste ouverte à Lumen Bank

  Scénario: Exemple 1 Un partenaire arrivé depuis la lecture demande une nouvelle confirmation
    Étant donné api-facture, importée sans dépôt rattaché
    Et que Nadia a affecté api-facture à checkout le 2026-12-25
    Et api-facture est ouverte à Lumen Bank
    Et que api-facture s'ouvre à Nova Pay pendant que la décision s'enregistre
    Quand Nadia confirme le retrait de l'affectation d'api-facture, ayant lu « Lumen Bank n'y aura plus accès »
    Alors elle lit « Accès perdu pour des partenaires : api-facture (Lumen Bank, Nova Pay) »
    Et la page d'api-facture montre checkout comme équipe
    Et avant de retirer l'affectation d'api-facture, Nadia lit « Lumen Bank n'y aura plus accès. Nova Pay n'y aura plus accès »

  Scénario: Une API que son dépôt rend à un espace garde ses partenaires, et Nadia le lit
    Étant donné api-facture, importée de acme/checkout-api
    Et que Nadia a affecté api-facture à paiements le 2026-12-25
    Et api-facture est ouverte à Lumen Bank
    Alors avant de retirer l'affectation d'api-facture, Nadia lit « Ouverte à Lumen Bank : cet accès suit l'API »
    Quand Nadia tente de retirer l'affectation d'api-facture le 2026-12-26
    Alors elle lit « Ouverte à Lumen Bank : cet accès suit l'API »
    Quand Nadia confirme le retrait de l'affectation d'api-facture, ayant lu « Ouverte à Lumen Bank : cet accès suit l'API »
    Alors aucun refus
    Et la page d'api-facture montre checkout comme équipe

  Scénario: Avoir lu que l'accès suit l'API ne confirme pas sa perte, son dépôt ayant été détaché depuis
    Étant donné api-facture, importée de acme/facture-api
    Et que acme/facture-api est rattaché à checkout par un administrateur
    Et que Nadia a affecté api-facture à paiements le 2026-12-25
    Et api-facture est ouverte à Lumen Bank
    Alors avant de retirer l'affectation d'api-facture, Nadia lit « Ouverte à Lumen Bank : cet accès suit l'API »
    Quand un autre administrateur détache acme/facture-api de checkout
    Et Nadia confirme le retrait de l'affectation d'api-facture, ayant lu « Ouverte à Lumen Bank : cet accès suit l'API »
    Alors elle lit « Accès perdu pour des partenaires : api-facture (Lumen Bank) »
    Et la page d'api-facture montre paiements comme équipe
    Quand Nadia confirme le retrait de l'affectation d'api-facture, ayant lu « Lumen Bank n'y aura plus accès »
    Alors aucun refus
    Et api-facture n'a plus de propriétaire

  Scénario: Un dépôt détaché pendant que le retrait s'enregistre demande de lire la perte
    Étant donné api-facture, importée de acme/facture-api
    Et que acme/facture-api est rattaché à checkout par un administrateur
    Et que Nadia a affecté api-facture à paiements le 2026-12-25
    Et api-facture est ouverte à Lumen Bank
    Et que acme/facture-api est détaché de checkout pendant que la décision s'enregistre
    Quand Nadia confirme le retrait de l'affectation d'api-facture, ayant lu « Ouverte à Lumen Bank : cet accès suit l'API »
    Alors elle lit « Accès perdu pour des partenaires : api-facture (Lumen Bank) »
    Et la page d'api-facture montre paiements comme équipe

  Scénario: Tant que le journal des dépôts ne se lit pas, le retrait est refusé et la perte annoncée
    Étant donné api-facture, importée sans dépôt rattaché
    Et que Nadia a affecté api-facture à paiements le 2026-12-25
    Et api-facture est ouverte à Lumen Bank
    Quand une ligne du journal des dépôts ne se lit plus
    Alors avant de retirer l'affectation d'api-facture, Nadia lit « Lumen Bank n'y aura plus accès »
    Quand Nadia confirme le retrait de l'affectation d'api-facture, ayant lu « Lumen Bank n'y aura plus accès »
    Alors elle lit « Foundry ne sait plus à quel espace appartient chaque dépôt : son journal ne se lit plus. Un opérateur doit le réparer »
    Et api-facture reste affectée à paiements

  Scénario: Une API privée, qu'aucun partenaire ne lit, n'annonce aucune perte
    Étant donné api-facture, importée sans dépôt rattaché et privée
    Et que Nadia a affecté api-facture à paiements le 2026-12-25
    Et api-facture est ouverte à Lumen Bank
    Quand Nadia se donne un rôle dans paiements
    Alors avant de retirer l'affectation d'api-facture, Nadia lit « Ouverte à Lumen Bank : cet accès suit l'API »
