# language: fr
@agent-connection
Fonctionnalité: La personne coche ce que son agent peut faire, dans un seul espace
  Un agent n'a que ce que sa personne lui a donné en le connectant. Foundry garde ces droits et les relit à chaque requête.
  Karim est contributeur de payments-team et de checkout, lecteur de loyalty.

  Contexte:
    Étant donné Karim, connecté à la page web

  Scénario: Un agent qui se présente attend que sa personne le connecte
    Quand l'agent « claude-code » de Karim se présente
    Alors la page montre à Karim l'agent « claude-code »
    Et elle lui propose les espaces « checkout, loyalty (lecture), payments-team »
    Et l'agent « claude-code » n'est pas connecté

  Scénario: Le dernier agent à demander est montré en premier
    Étant donné l'agent « claude-code » de Karim qui attend
    Et dix minutes passent
    Quand l'agent « assistant » de Karim se présente
    Alors la page montre à Karim les agents « assistant, claude-code »

  # AC-01
  Scénario: Rien de plus que ce qui est coché
    Étant donné l'agent « claude-code » connecté pour lire « payments-team »
    Alors l'agent « claude-code » lit payments-team
    Et proposer pour payments-team lui est refusé avec « AgentMayNotPropose »
    Et ce qui n'est pas ouvert aux agents lui est refusé avec « AgentNotAccepted »

  Scénario: Un agent à qui on a donné de proposer
    Étant donné l'agent « claude-code » connecté pour proposer dans « payments-team »
    Alors l'agent « claude-code » lit payments-team
    Et il propose pour payments-team
    Et il ne valide rien et n'administre rien

  # AC-02
  Scénario: Un seul espace
    Étant donné l'agent « claude-code » connecté pour proposer dans « payments-team »
    Alors l'agent « claude-code » ne lit pas checkout, dont Karim est pourtant membre

  # AC-03
  Scénario: Jamais plus que la personne
    Étant donné l'agent « claude-code » connecté pour proposer dans « payments-team »
    Quand Karim quitte payments-team
    Alors l'agent « claude-code » n'y peut plus rien

  Scénario: Un lecteur ne donne pas le droit de proposer
    Étant donné l'agent « claude-code » de Karim qui attend
    Quand Karim le connecte pour proposer dans « loyalty »
    Alors c'est refusé avec « ReaderMayNotChange »
    Et l'agent « claude-code » n'est pas connecté

  Scénario: Un lecteur à qui on a confié une seule API donne le droit de proposer
    Étant donné Karim, à qui on a confié cart-api dans loyalty
    Et l'agent « claude-code » de Karim qui attend
    Alors elle lui propose les espaces « checkout, loyalty, payments-team »
    Quand Karim le connecte pour proposer dans « loyalty »
    Alors l'agent « claude-code » est connecté

  Scénario: Un espace dont la personne n'est pas membre
    Étant donné l'agent « claude-code » de Karim qui attend
    Quand Karim le connecte pour lire « orders »
    Alors c'est refusé avec « NotATeamSpaceMember »

  # AC-04
  Scénario: Refuser
    Étant donné l'agent « claude-code » de Karim qui attend
    Quand Karim refuse l'agent « claude-code »
    Alors l'agent « claude-code » n'est pas connecté
    Et la page ne montre à Karim aucun agent

  Scénario: Un agent refusé peut demander de nouveau
    Étant donné l'agent « claude-code » de Karim qui attend
    Et Karim refuse l'agent « claude-code »
    Quand l'agent « claude-code » de Karim se présente
    Alors la page montre à Karim l'agent « claude-code »

  Scénario: Deux agents de la même personne ont chacun leurs droits
    Étant donné l'agent « claude-code » connecté pour proposer dans « payments-team »
    Quand l'agent « assistant » de Karim se présente
    Alors la page montre à Karim l'agent « assistant »
    Et la page sait qu'un agent de Karim est connecté
    Et l'agent « assistant » n'est pas connecté
    Et l'agent « claude-code » lit payments-team

  Scénario: L'agent de quelqu'un d'autre
    Étant donné l'agent « claude-code » d'Omar qui attend
    Alors la page ne montre à Karim aucun agent
    Quand Karim le connecte pour lire « payments-team »
    Alors c'est refusé avec « AgentNotWaiting »

  Scénario: La page ne dit rien des agents connectés de quelqu'un d'autre
    Étant donné l'agent « assistant » d'Omar, connecté
    Et l'agent « claude-code » de Karim qui attend
    Alors la page sait qu'aucun agent de Karim n'est connecté

  Scénario: Un appel qui mêle l'agent de quelqu'un et l'identité d'un autre
    Étant donné l'agent « claude-code » connecté pour lire « payments-team »
    Quand l'agent « claude-code » d'Omar appelle avec l'identité de Karim
    Alors c'est refusé avec « AgentNotConnected »

  Plan du scénario: Quelqu'un d'une entreprise partenaire n'a pas d'agent
    Étant donné Karim, qui vient d'une entreprise partenaire
    Quand <geste>
    Alors c'est refusé avec « NotAnInternalUser »

    Exemples:
      | geste                   |
      | son agent se présente   |
      | il refuse son agent     |

  Scénario: Un agent ne se connecte pas lui-même
    Étant donné l'agent « claude-code » de Karim qui attend
    Quand l'agent se connecte lui-même pour lire « payments-team »
    Alors c'est refusé avec « WebSignInRequired »

  Scénario: Un agent connecté ne demande plus rien
    Étant donné l'agent « claude-code » connecté pour lire « payments-team »
    Quand l'agent « claude-code » de Karim se présente
    Alors la page ne montre à Karim aucun agent
    Et la page sait qu'un agent de Karim est connecté

  Scénario: Une demande oubliée s'efface de la page
    Étant donné l'agent « claude-code » de Karim qui attend
    Quand une heure passe
    Alors la page ne montre à Karim aucun agent
    Quand l'agent « claude-code » de Karim se présente
    Alors la page montre à Karim l'agent « claude-code »

  Scénario: Un agent qui insiste n'est demandé qu'une fois
    Quand l'agent « claude-code » de Karim se présente
    Et l'agent « claude-code » de Karim se présente
    Alors une seule demande est gardée
