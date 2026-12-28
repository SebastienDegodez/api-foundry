# language: fr
@repeatable-calls
Fonctionnalité: Redemander une création sans la faire deux fois
  Un agent qui n'a pas reçu la réponse d'une création la redemande avec la même clé : il lit la première
  réponse, sur chaque réplique, et rien n'est créé une deuxième fois.

  Contexte:
    Étant donné que nous sommes le 2027-01-01 à 09:00:00

  Scénario: AC-01 La même clé et le même contenu rendent la première réponse
    Étant donné que Karim a créé « contrat A » avec la clé « k-1 » et lu « proposition 12 »
    Quand il redemande « contrat A » avec la clé « k-1 » sur une autre réplique
    Alors il lit « proposition 12 »

  Scénario: AC-02 La même clé avec un autre contenu est refusée
    Étant donné que Karim a créé « contrat A » avec la clé « k-1 » et lu « proposition 12 »
    Quand il redemande « contrat B » avec la clé « k-1 » sur une autre réplique
    Alors il est refusé avec « a déjà servi pour une autre demande »

  Plan du scénario: AC-01 Une clé est propre à la personne et à l'espace où elle travaille
    Étant donné que Karim a créé « contrat A » avec la clé « k-1 » et lu « proposition 12 »
    Quand <qui> demande « contrat A » avec la clé « <clé> » dans <espace>
    Alors rien n'a encore été répondu

    Exemples:
      | qui   | clé | espace    |
      | Lina  | k-1 | checkout  |
      | Karim | k-1 | paiements |
      | Karim | k-1 | aucun     |
      | Karim | k-2 | checkout  |

  Scénario: AC-04 Une demande encore en cours est un doublon connu
    Étant donné que Karim demande « contrat A » avec la clé « k-1 », sans réponse encore
    Quand il redemande « contrat A » avec la clé « k-1 » sur une autre réplique
    Alors il est refusé avec « n'a pas encore de réponse »

  Scénario: AC-04 De deux demandes parties ensemble, une seule crée
    Étant donné que Karim demande « contrat A » avec la clé « k-1 », sans réponse encore
    Quand la même demande commence sur une autre réplique
    Alors il est refusé avec « n'a pas encore de réponse »

  Scénario: AC-05 Un secret montré une seule fois n'est jamais rejoué
    Étant donné que Karim a créé « jeton » avec la clé « k-1 » et lu un secret
    Quand il redemande « jeton » avec la clé « k-1 » sur une autre réplique
    Alors il est refusé avec « ne montre qu'une fois »

  Scénario: Une demande refusée peut être redemandée avec la même clé
    Étant donné que Karim demande « contrat A » avec la clé « k-1 », sans réponse encore
    Et que cette demande est refusée
    Quand il redemande « contrat B » avec la clé « k-1 » sur une autre réplique
    Alors rien n'a encore été répondu

  Plan du scénario: Une réponse est rendue pendant 24 heures
    Étant donné que Karim a créé « contrat A » avec la clé « k-1 » et lu « proposition 12 »
    Quand nous sommes le 2027-01-02 à <heure>
    Et qu'il redemande « contrat A » avec la clé « k-1 » sur une autre réplique
    Alors <issue>

    Exemples:
      | heure    | issue                         |
      | 08:59:59 | il lit « proposition 12 »     |
      | 09:00:00 | rien n'a encore été répondu   |

  Plan du scénario: Une demande que Foundry n'a pas finie rend sa clé après une heure
    Étant donné que Karim demande « contrat A » avec la clé « k-1 », sans réponse encore
    Quand nous sommes le 2027-01-01 à <heure>
    Et qu'il redemande « contrat A » avec la clé « k-1 » sur une autre réplique
    Alors <issue>

    Exemples:
      | heure    | issue                                               |
      | 09:59:59 | il est refusé avec « n'a pas encore de réponse »    |
      | 10:00:00 | rien n'a encore été répondu                         |
