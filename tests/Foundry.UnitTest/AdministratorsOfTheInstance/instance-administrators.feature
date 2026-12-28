# language: fr
@instance-administrators
Fonctionnalité: Reconnaître les administrateurs de l'instance
  Les premiers administrateurs viennent de la configuration : un groupe du fournisseur d'identité, ou des personnes nommées par leur
  e-mail. Une instance dont le fournisseur n'envoie aucun groupe a ainsi des administrateurs.
  Une adresse ne vaut que si le fournisseur dit l'avoir vérifiée.

  Contexte:
    Étant donné une instance dont le groupe des administrateurs est « foundry-admins »

  # AC-01
  Scénario: Nadia, nommée par son e-mail, administre l'instance sans aucun groupe
    Étant donné une configuration qui nomme « nadia@acme.example »
    Et une personne connectée avec l'e-mail vérifié « nadia@acme.example », sans aucun groupe
    Quand elle ouvre l'Administration
    Alors elle administre l'instance
    Et elle n'appartient à aucun espace

  # AC-01
  Plan du scénario: L'adresse se compare sans tenir compte des majuscules ni des espaces de la liste
    Étant donné une configuration qui nomme « <liste> »
    Et une personne connectée avec l'e-mail vérifié « <e-mail> », sans aucun groupe
    Quand elle ouvre l'Administration
    Alors <réponse>

    Exemples:
      | liste                                    | e-mail               | réponse                      |
      | paul@acme.example , , nadia@acme.example | nadia@acme.example   | elle administre l'instance   |
      | Nadia@Acme.example                       | nadia@acme.example   | elle administre l'instance   |
      | nadia@acme.example                       | NADIA@acme.example   | elle administre l'instance   |
      | nadia@acme.example                       | claire@acme.example  | l'Administration est refusée |
      | nadia@acme.example                       | xnadia@acme.example  | l'Administration est refusée |
      | nadia@acme.example                       | nadia@acme.example.x | l'Administration est refusée |

  # Q2
  Scénario: Une personne connectée par GitHub est reconnue par la même règle
    Étant donné une configuration qui nomme « nadia@acme.example »
    Et une personne connectée par GitHub avec l'e-mail vérifié « nadia@acme.example »
    Quand elle ouvre l'Administration
    Alors elle administre l'instance

  # AC-02
  Scénario: Le groupe garde son effet
    Étant donné une configuration qui nomme « nadia@acme.example »
    Et Paul connecté avec le groupe « foundry-admins »
    Quand il ouvre l'Administration
    Alors il administre l'instance

  # AC-02
  Scénario: Sans personne nommée, une adresse vérifiée n'ouvre rien
    Étant donné une configuration qui ne nomme personne
    Et une personne connectée avec l'e-mail vérifié « nadia@acme.example », sans aucun groupe
    Quand elle ouvre l'Administration
    Alors l'Administration est refusée

  # AC-03, Q1
  Plan du scénario: Une adresse que le fournisseur ne dit pas vérifiée ne donne rien
    Étant donné une configuration qui nomme « nadia@acme.example »
    Et une personne connectée avec l'e-mail « nadia@acme.example » dont le fournisseur dit : <vérification>
    Quand elle ouvre l'Administration
    Alors l'Administration est refusée

    Exemples:
      | vérification |
      | non vérifié  |
      | rien         |
      | peut-être    |

  # AC-04
  Scénario: Un partenaire qui porte la même adresse n'administre jamais l'instance
    Étant donné une configuration qui nomme « nadia@acme.example »
    Et une personne de l'entreprise partenaire Lumen Bank connectée avec l'e-mail vérifié « nadia@acme.example »
    Quand elle ouvre l'Administration
    Alors l'Administration est refusée

  # AC-04
  Scénario: Un partenaire dont l'entreprise n'est plus connue n'administre jamais l'instance
    Étant donné une configuration qui nomme « nadia@acme.example »
    Et une personne d'une entreprise partenaire retirée, connectée avec l'e-mail vérifié « nadia@acme.example »
    Quand elle ouvre l'Administration
    Alors l'Administration est refusée

  # AC-04
  Scénario: Le jeton personnel de Nadia n'administre jamais l'instance
    Étant donné une configuration qui nomme « nadia@acme.example »
    Et un jeton personnel de « nadia@acme.example »
    Quand il ouvre l'Administration
    Alors l'Administration est refusée

  # AC-06
  Plan du scénario: Une valeur qui n'est pas un e-mail arrête le démarrage
    Étant donné une configuration qui nomme « <liste> »
    Quand Foundry démarre
    Alors il s'arrête et nomme « <valeur> » à corriger dans foundry.admin.emails

    Exemples:
      | liste                                 | valeur                                |
      | nadia                                 | nadia                                 |
      | paul@acme.example, nadia              | nadia                                 |
      | nadia@acme.example;paul@acme.example  | nadia@acme.example;paul@acme.example  |
      | nadia@acme.example;paul               | nadia@acme.example;paul               |
      | <nadia@acme.example>                  | <nadia@acme.example>                  |
      | "nadia@acme.example"                  | "nadia@acme.example"                  |
