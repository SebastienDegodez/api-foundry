# language: fr
@microcks-as-the-person
Fonctionnalité: Lire Microcks au nom de la personne
  Ce que Foundry montre de Microcks à une personne est lu avec un jeton à elle, pour que Microcks applique ses droits (PRD-access A1.5). Ce
  que Foundry fait de lui-même, et la règle qui protège l'API d'une équipe, gardent le compte de service.

  Contexte:
    Étant donné un Microcks protégé, que Foundry lit avec son compte de service

  # AC-01
  Scénario: Claire lit les API importées avec son jeton
    Étant donné Claire, qui a un jeton pour Microcks
    Quand elle liste les API importées
    Alors Microcks n'a reçu que le jeton de Claire

  # AC-01
  Scénario: Le contrat que Claire télécharge du catalogue est lu avec son jeton
    Étant donné Claire, qui a un jeton pour Microcks
    Quand elle télécharge le contrat d'une API du catalogue
    Alors Microcks n'a reçu que le jeton de Claire

  # AC-02, AC-04
  Scénario: Sans jeton de la personne, le compte de service lit
    Étant donné une lecture que personne ne demande, ou dont la personne n'a pas de jeton pour Microcks
    Quand elle liste les API importées
    Alors Microcks n'a reçu que le jeton du compte de service

  # AC-03
  Scénario: Un Microcks sans connexion ne reçoit aucun jeton
    Étant donné un Microcks sans adresse de jeton réglée
    Et Claire, qui a un jeton pour Microcks
    Quand elle liste les API importées
    Alors Microcks n'a reçu aucun jeton

  # AC-06
  Plan du scénario: Un refus reste un refus
    Étant donné Claire, qui a un jeton pour Microcks
    Et un Microcks qui répond <réponse>
    Quand elle liste les API importées
    Alors la lecture est refusée : <refus>
    Et Microcks n'a reçu que le jeton de Claire

    Exemples:
      | réponse | refus                 |
      | 401     | MicrocksAccessRefused |
      | 403     | MicrocksAccessRefused |
      | 404     | MicrocksUnavailable   |
      | 500     | MicrocksUnavailable   |

  Scénario: Le compte de service refusé reste un Microcks indisponible
    Étant donné une lecture que personne ne demande, ou dont la personne n'a pas de jeton pour Microcks
    Et un Microcks qui répond 403
    Quand elle liste les API importées
    Alors la lecture est refusée : MicrocksUnavailable

  # Un jeton qui voit moins d'API ne doit pas faire passer l'API d'une autre équipe pour une API sans propriétaire.
  Scénario: La règle qui protège l'API d'une équipe lit tout Microcks
    Étant donné Claire, qui a un jeton pour Microcks
    Quand Foundry cherche à qui est l'API que Claire veut changer
    Alors Microcks n'a reçu que le jeton du compte de service

  # RFC 7523 : Microcks a son propre realm.
  Plan du scénario: Le realm de Microcks échange l'attestation de Claire contre un jeton
    Étant donné un realm de Microcks qui répond <réponse>
    Quand Foundry lui présente l'attestation de Claire
    Alors l'échange donne « <résultat> »

    Exemples:
      | réponse | résultat              |
      | 200     | jeton pour 300 s      |
      | 400     | MicrocksAccessRefused |
      | 401     | MicrocksAccessRefused |
      | 403     | MicrocksAccessRefused |
      | 404     | MicrocksUnavailable   |
      | 503     | MicrocksUnavailable   |

  Scénario: Une réponse sans jeton n'est pas un jeton
    Étant donné un realm de Microcks qui répond 200 sans jeton
    Quand Foundry lui présente l'attestation de Claire
    Alors l'échange donne « MicrocksUnavailable »
