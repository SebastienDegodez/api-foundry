# language: fr
@agent-review
Fonctionnalité: Un agent propose, une personne décide
  Un agent agit au nom de la personne qui l'a connecté. Ce qu'il propose est relu par une personne avant de partir en PR : il ne décide
  jamais lui-même, quels que soient les droits de cette personne.

  Contexte:
    Étant donné Karim, contributeur de payments-team

  # AC-01
  Scénario: Ce qu'un agent propose attend une relecture
    Quand son agent propose des exemples pour cart-api
    Alors la proposition attend une relecture

  # AC-02
  Plan du scénario: Un agent ne décide pas
    Étant donné une proposition pour cart-api
    Quand son agent <décision>
    Alors c'est refusé, car une personne doit relire
    Et la proposition attend une relecture

    Exemples:
      | décision                          |
      | accepte un exemple                |
      | refuse un exemple                 |
      | corrige un exemple                |
      | annule une acceptation            |
      | approuve la proposition           |
      | réécrit le texte de la PR         |
      | accepte un contrat proposé        |
      | rejette un contrat proposé        |
      | accepte un guide de migration     |
      | rejette un guide de migration     |
      | initialise un dépôt SDK           |

  # AC-03
  Scénario: Un agent n'ouvre pas de PR
    Étant donné une proposition pour cart-api
    Et Karim accepte ses exemples depuis la page web
    Quand son agent ouvre la PR
    Alors c'est refusé, car une personne doit relire

  # AC-02
  Scénario: Un programme qui a le jeton de Karim ne décide pas non plus
    Étant donné une proposition pour cart-api
    Quand un programme accepte un exemple avec le jeton de Karim
    Alors c'est refusé, car une personne doit relire
    Et la proposition attend une relecture

  # AC-04
  Plan du scénario: Karim garde ses droits
    Étant donné une proposition pour cart-api
    Quand Karim accepte un exemple <moyen>
    Alors l'exemple est accepté

    Exemples:
      | moyen                                 |
      | depuis la page web                    |
      | avec un jeton personnel « Proposition » |
      | depuis une page déclarée              |
