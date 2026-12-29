# language: fr
@agent-history
Fonctionnalité: La personne lit ce que son agent a fait
  Chaque appel d'un agent connecté est gardé 90 jours : quand, quoi, sur quoi, avec quel droit, et s'il a été refusé.
  Karim est contributeur de payments-team. Nadia administre l'instance.

  Contexte:
    Étant donné l'agent « claude-code » de Karim, connecté pour lire « payments-team »

  # AC-01, AC-02
  Scénario: Chaque appel, refus compris, le dernier d'abord
    Quand l'agent « claude-code » de Karim appelle Foundry
      | jour       | heure | appel                                      | sur quoi | droit demandé | réponse |
      | 2027-01-14 | 10:08 | GET /api/portal/apis/{name}/context.md     | cart-api | reading       | servi   |
      | 2027-01-14 | 10:12 | POST /api/proposals                        |          | generation    | refusé  |
      | 2027-01-14 | 10:13 | POST /api/admin/team-spaces/{space}/roles  | loyalty  |               | refusé  |
      | 2027-01-14 | 10:15 | GET /api/portal/apis/{name}/context.md     | secrets  | reading       | échoué  |
    Alors Karim lit l'historique de l'agent « claude-code »
      | heure | appel                                      | sur quoi | avec le droit | résultat |
      | 10:15 | GET /api/portal/apis/{name}/context.md     | secrets  | reading       | failed   |
      | 10:13 | POST /api/admin/team-spaces/{space}/roles  | loyalty  | aucun         | refused  |
      | 10:12 | POST /api/proposals                        |          | aucun         | refused  |
      | 10:08 | GET /api/portal/apis/{name}/context.md     | cart-api | reading       | done     |

  Scénario: Un historique vide
    Alors Karim lit un historique vide de l'agent « claude-code »

  Scénario: L'historique se lit page par page
    Quand l'agent « claude-code » de Karim appelle Foundry 5 fois
    Alors la page 2 de l'historique, de 2 lignes, montre les appels « 3, 2 » sur 5

  Scénario: 90 jours, puis l'appel est oublié
    Quand l'agent « claude-code » de Karim appelle Foundry
      | jour       | heure | appel                  | sur quoi | droit demandé | réponse |
      | 2027-01-14 | 10:00 | GET /api/portal/search |          | reading       | servi   |
      | 2027-01-15 | 10:00 | GET /api/portal/search |          | reading       | servi   |
    Et le jour est le « 2027-04-14 »
    Alors l'historique de l'agent « claude-code » garde 2 appels
    Quand le jour est le « 2027-04-15 »
    Alors l'historique de l'agent « claude-code » garde 1 appels

  Scénario: Un agent qui s'emballe ne remplit pas le disque, et n'efface rien
    Quand l'agent « claude-code » de Karim appelle Foundry 2005 fois
    Alors l'historique de l'agent « claude-code » garde 2000 appels
    Et le premier appel y est encore

  Scénario: Un agent déconnecté garde son historique
    Quand l'agent « claude-code » de Karim appelle Foundry 1 fois
    Et Karim déconnecte l'agent « claude-code »
    Alors l'historique de l'agent « claude-code » garde 1 appels

  # AC-03
  Scénario: Une administratrice de l'instance le lit aussi
    Quand l'agent « claude-code » de Karim appelle Foundry 1 fois
    Alors « Nadia » lit 1 appels de l'agent « claude-code » de Karim

  Plan du scénario: Personne d'autre
    Quand l'agent « claude-code » de Karim appelle Foundry 1 fois
    Et <qui> ouvre l'historique de l'agent « <agent> » de Karim
    Alors c'est refusé avec « <refus> »

    Exemples:
      | qui          | agent       | refus             |
      | Omar         | claude-code | AgentNotFound     |
      | Karim        | inconnu     | AgentNotFound     |
      | Nadia        | inconnu     | AgentNotFound     |
      | l'agent même | claude-code | WebSignInRequired |
