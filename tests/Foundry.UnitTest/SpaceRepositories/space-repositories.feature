# language: fr
@space-repositories
Fonctionnalité: Rattacher un dépôt à un espace d'équipe
  L'administratrice de l'instance rattache un dépôt à un espace sans toucher aux réglages, et le détache.
  Les API importées de ce dépôt appartiennent à l'espace dès la requête suivante, chaque décision est tracée.

  Contexte:
    Étant donné les espaces paiements et checkout

  Scénario: AC-01 Rattacher un dépôt donne ses API à l'espace
    Étant donné api-paiement, importée de acme/payments-api, qui n'est rattaché à rien
    Quand Nadia rattache acme/payments-api à paiements le 2026-12-25
    Alors api-paiement appartient à paiements
    Et le journal des dépôts de paiements affiche « Nadia · 2026-12-25 · acme/payments-api rattaché »

  Scénario: AC-02 Détacher un dépôt retire ses API et sa lecture à la requête suivante
    Étant donné api-paiement, importée de acme/payments-api
    Et que Nadia a rattaché acme/payments-api à paiements le 2026-12-25
    Et Claire, Contributrice de paiements, choisit acme/payments-api pour lire un contrat
    Quand Nadia détache acme/payments-api de paiements le 2026-12-26
    Alors api-paiement n'appartient plus à paiements
    Et Claire ne peut plus choisir acme/payments-api pour lire un contrat
    Et le journal des dépôts de paiements affiche « Nadia · 2026-12-26 · acme/payments-api détaché »

  Scénario: AC-03 Un dépôt rattaché par les réglages ne se détache pas ici
    Étant donné acme/checkout-api, rattaché à checkout par les réglages de l'instance
    Alors les dépôts de checkout sont « acme/checkout-api · réglage de l'instance »
    Quand Nadia tente de détacher acme/checkout-api de checkout le 2026-12-26
    Alors elle lit « Les réglages de l'instance rattachent ce dépôt : retirez-le des réglages pour le détacher »
    Et les dépôts de checkout sont « acme/checkout-api · réglage de l'instance »

  Plan du Scénario: AC-04 L'administratrice d'un espace ne rattache ni ne détache aucun dépôt, quoi qu'elle tente
    Étant donné que Nadia a rattaché acme/payments-api à paiements le 2026-12-25
    Quand Inès, administratrice de paiements seulement, tente de <tentative>
    Alors elle est refusée car elle n'administre pas l'instance
    Et les dépôts de paiements sont « acme/payments-api »

    Exemples:
      | tentative                               |
      | rattacher acme/ledger à paiements       |
      | rattacher acme/ledger à inconnu         |
      | rattacher https://acme à paiements      |
      | détacher acme/payments-api de paiements |
      | lire les dépôts de paiements            |

  Scénario: AC-05 Un dépôt déjà rattaché ailleurs demande une confirmation, puis se partage
    Étant donné api-commune, importée de acme/shared-api
    Et que Nadia a rattaché acme/shared-api à checkout le 2026-12-25
    Quand Nadia tente de rattacher acme/shared-api à paiements le 2026-12-26
    Alors elle lit « Déjà rattaché à checkout »
    Et paiements n'a aucun dépôt
    Quand Nadia confirme le rattachement de acme/shared-api à paiements, ayant lu « checkout »
    Alors api-commune appartient à checkout, paiements

  Scénario: AC-05 Un espace qui a reçu le dépôt depuis la lecture demande une nouvelle confirmation
    Étant donné l'espace livraison
    Et que Nadia a rattaché acme/shared-api à checkout le 2026-12-25
    Et que Nadia a lu « checkout », puis Karim, administrateur de l'instance, a rattaché acme/shared-api à livraison
    Quand Nadia confirme le rattachement de acme/shared-api à paiements, ayant lu « checkout »
    Alors elle lit « Déjà rattaché à checkout, livraison »
    Et paiements n'a aucun dépôt

  Scénario: Un dépôt qu'un autre espace tient par une règle plus large demande une confirmation, puis change d'espace
    Étant donné api-paiement, importée de acme/payments-api
    Et acme/*, rattaché à checkout par les réglages de l'instance
    Quand Nadia tente de rattacher acme/payments-api à paiements le 2026-12-26
    Alors elle lit « Déjà rattaché à checkout »
    Quand Nadia confirme le rattachement de acme/payments-api à paiements, ayant lu « checkout »
    Alors api-paiement appartient à paiements

  Scénario: Un dépôt que l'espace tient déjà par une règle plus large se rattache sans confirmation, et lui reste une fois détaché
    Étant donné api-paiement, importée de acme/payments-api
    Et acme/*, rattaché à paiements par les réglages de l'instance
    Quand Nadia rattache acme/payments-api à paiements le 2026-12-25
    Et Nadia détache acme/payments-api de paiements le 2026-12-26
    Alors api-paiement appartient à paiements
    Et les dépôts de paiements sont « acme/* · réglage de l'instance »

  Scénario: Les réglages d'abord, chaque dépôt une seule fois, puis ceux rattachés ici par leur nom
    Étant donné que Nadia a rattaché acme/payments-api à paiements le 2026-12-25
    Et que Nadia a rattaché acme/ledger à paiements le 2026-12-25
    Et que Nadia a rattaché acme/accounts à paiements le 2026-12-25
    Et acme/payments-api, rattaché à paiements par les réglages de l'instance
    Alors les dépôts de paiements sont « acme/payments-api · réglage de l'instance, acme/accounts, acme/ledger »

  Scénario: Une adresse de clonage GitHub nomme le dépôt sans son .git
    Étant donné api-paiement, importée de acme/payments-api
    Quand Nadia rattache acme/payments-api.git à paiements le 2026-12-25
    Alors api-paiement appartient à paiements
    Et les dépôts de paiements sont « acme/payments-api »
    Quand Nadia détache acme/payments-api.GIT de paiements le 2026-12-26
    Alors paiements n'a aucun dépôt

  Scénario: Sur Azure DevOps, .git fait partie du nom
    Quand Nadia rattache contoso/Payments/order-api.git d'Azure DevOps à paiements le 2026-12-25
    Alors les dépôts de paiements sont « contoso/Payments/order-api.git »

  Scénario: Exemple 6 Un dépôt Azure DevOps se rattache par son organisation, son projet et son nom
    Étant donné api-commande, importée de contoso/Payments/order-api sur Azure DevOps
    Quand Nadia rattache contoso/Payments/order-api d'Azure DevOps à paiements le 2026-12-25
    Alors api-commande appartient à paiements
    Et le journal des dépôts de paiements affiche « Nadia · 2026-12-25 · contoso/Payments/order-api rattaché »

  Scénario: La casse du nom ne fait pas un autre dépôt
    Étant donné api-paiement, importée de acme/payments-api
    Quand Nadia rattache Acme/Payments-API à paiements le 2026-12-25
    Alors api-paiement appartient à paiements
    Quand Nadia tente de rattacher acme/payments-api à paiements le 2026-12-26
    Alors elle lit « Cet espace a déjà ce dépôt »
    Quand Nadia détache acme/PAYMENTS-api de paiements le 2026-12-26
    Alors paiements n'a aucun dépôt

  Plan du Scénario: Un nom que Foundry ne peut pas garder, ou un espace inconnu, est refusé
    Quand Nadia tente de rattacher <dépôt> à <espace> le 2026-12-26
    Alors elle lit « <refus> »
    Et paiements n'a aucun dépôt

    Exemples:
      | dépôt                                 | espace    | refus                                                                                                                                     |
      | payments-api                          | paiements | Le dépôt s'écrit propriétaire/dépôt sur GitHub, organisation/projet/dépôt sur Azure DevOps. Foundry rattache un dépôt à la fois, sans * ni adresse, et ne lit que les lettres sans accent, les chiffres, le point, « _ » et « - » |
      | acme/*                                | paiements | Le dépôt s'écrit propriétaire/dépôt sur GitHub, organisation/projet/dépôt sur Azure DevOps. Foundry rattache un dépôt à la fois, sans * ni adresse, et ne lit que les lettres sans accent, les chiffres, le point, « _ » et « - » |
      | https://github.com/acme/payments-api  | paiements | Le dépôt s'écrit propriétaire/dépôt sur GitHub, organisation/projet/dépôt sur Azure DevOps. Foundry rattache un dépôt à la fois, sans * ni adresse, et ne lit que les lettres sans accent, les chiffres, le point, « _ » et « - » |
      | acme/.git                             | paiements | Le dépôt s'écrit propriétaire/dépôt sur GitHub, organisation/projet/dépôt sur Azure DevOps. Foundry rattache un dépôt à la fois, sans * ni adresse, et ne lit que les lettres sans accent, les chiffres, le point, « _ » et « - » |
      | acme/payments-api                     | inconnu   | Foundry ne connaît aucun espace inconnu                                                                                                    |

  Scénario: Un dépôt que rien ne rattache ne se détache pas
    Quand Nadia tente de détacher acme/ledger de paiements le 2026-12-26
    Alors elle lit « Cet espace n'a pas ce dépôt »

  Scénario: Un journal illisible n'ouvre aucun droit, et Foundry ne décide plus rien tant qu'il n'est pas réparé
    Étant donné api-paiement, importée de acme/payments-api
    Et acme/*, rattaché à paiements par les réglages de l'instance
    Et une ligne du journal des dépôts que rien ne permet de lire
    Alors personne ne sait à qui api-paiement appartient, et aucun espace ne peut la changer
    Et choisir acme/payments-api pour lire un contrat de paiements échoue
    Et lire le dossier d'équipe de paiements échoue
    Et les noms à taire aux partenaires sont inconnus
    Et l'exploitant lit une seule fois pourquoi
    Quand Nadia tente de rattacher acme/ledger à paiements le 2026-12-26
    Alors elle lit « Foundry ne sait plus à quel espace appartient chaque dépôt : son journal ne se lit plus. Un opérateur doit le réparer »

  Scénario: Un dépôt détaché reste un nom de l'entreprise à taire aux partenaires
    Étant donné que Nadia a rattaché acme/payments-api à paiements le 2026-12-25
    Quand Nadia détache acme/payments-api de paiements le 2026-12-26
    Alors acme/payments-api fait partie des noms à taire aux partenaires

  Scénario: Détacher le dernier dépôt d'une API ouverte nomme d'abord les partenaires qui la perdent
    Étant donné api-facture, importée de acme/facture-api
    Et api-devis, importée de acme/facture-api
    Et api-interne, importée de acme/facture-api
    Et api-facture est ouverte à Lumen Bank
    Et api-facture est ouverte à Nova Pay
    Et api-devis est ouverte à Lumen Bank
    Et que Nadia a rattaché acme/facture-api à paiements le 2026-12-25
    Quand Nadia tente de détacher acme/facture-api de paiements le 2026-12-26
    Alors elle lit « Accès perdu pour des partenaires : api-devis (Lumen Bank), api-facture (Lumen Bank, Nova Pay) »
    Et les dépôts de paiements sont « acme/facture-api »
    Quand Nadia confirme le détachement de acme/facture-api de paiements, ayant lu « lumen-bank:api-facture, lumen-bank:api-devis »
    Alors elle lit « Accès perdu pour des partenaires : api-devis (Lumen Bank), api-facture (Lumen Bank, Nova Pay) »
    Quand Nadia confirme le détachement de acme/facture-api de paiements, ayant lu « lumen-bank:api-facture, nova-pay:api-facture, lumen-bank:api-devis »
    Alors aucun refus
    Et paiements n'a aucun dépôt

  Scénario: Un détachement qui ne retire aucune API à un partenaire ne demande rien
    Étant donné api-partagee, importée de acme/facture-api et de acme/devis-api
    Et api-affectee, importée de acme/facture-api
    Et api-privee, importée de acme/facture-api
    Et api-orpheline, importée de acme/autre-api
    Et api-partagee est ouverte à Lumen Bank
    Et api-affectee est ouverte à Lumen Bank
    Et api-privee est ouverte à Lumen Bank
    Et api-orpheline est ouverte à Lumen Bank
    Et api-privee est privée
    Et que Nadia a affecté api-affectee à checkout
    Et que Nadia a rattaché acme/facture-api à paiements le 2026-12-25
    Et que Nadia a rattaché acme/devis-api à checkout le 2026-12-25
    Quand Nadia détache acme/facture-api de paiements le 2026-12-26
    Alors api-partagee appartient à checkout
    Et paiements n'a aucun dépôt

  Scénario: Deux dépôts d'une même API ouverte, détachés au même instant : le second demande de lire la perte
    Étant donné api-partagee, importée de acme/facture-api et de acme/devis-api
    Et api-partagee est ouverte à Lumen Bank
    Et que Nadia a rattaché acme/facture-api à paiements le 2026-12-25
    Et que Nadia a rattaché acme/devis-api à checkout le 2026-12-25
    Et que Karim, administrateur de l'instance, détache acme/devis-api de checkout au même instant
    Quand Nadia tente de détacher acme/facture-api de paiements le 2026-12-26
    Alors elle lit « Accès perdu pour des partenaires : api-partagee (Lumen Bank) »
    Et api-partagee appartient à paiements
