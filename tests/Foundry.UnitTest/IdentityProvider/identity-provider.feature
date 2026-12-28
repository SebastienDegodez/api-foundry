# language: fr
@identity-provider
Fonctionnalité: Voir le fournisseur d'identité et ce qu'il envoie
  L'administrateur de l'instance lit quel fournisseur connecte les personnes, et ce que ce fournisseur envoie pour lui : son identifiant, son
  nom, son e-mail et ses groupes, tels que reçus. Il sait ainsi quel nom de groupe associer à un espace.
  Nadia administre l'instance ; Claire est membre de payments-team.

  # AC-01, AC-02
  Scénario: Nadia lit le fournisseur OIDC et ce qu'il envoie pour elle
    Étant donné Nadia connectée par le fournisseur OIDC https://id.acme.example/realms/acme avec les groupes « foundry-admins, GRP-SEC-PAY-0042 »
    Quand Nadia lit le fournisseur d'identité
    Alors elle lit un fournisseur « oidc » à l'adresse https://id.acme.example/realms/acme, sans organisation
    Et elle lit « 7c1e · Nadia Platform · nadia@acme.example »
    Et elle lit les groupes « foundry-admins, GRP-SEC-PAY-0042 »

  # AC-02
  Plan du scénario: Ce que le fournisseur n'envoie pas n'est pas inventé
    Étant donné Nadia connectée par le fournisseur OIDC https://id.acme.example/realms/acme avec les groupes « foundry-admins »
    Et que le fournisseur n'envoie pas la revendication <revendication>
    Quand Nadia lit le fournisseur d'identité
    Alors elle lit « <identité> »

    Exemples:
      | revendication | identité                           |
      | name          | 7c1e · rien · nadia@acme.example   |
      | email         | 7c1e · Nadia Platform · rien       |

  # AC-03
  Scénario: Nadia lit les organisations GitHub admises et ses équipes
    Étant donné une instance connectée à GitHub qui admet les organisations « partners, acme »
    Et Nadia connectée par GitHub avec les équipes « acme/platform, acme/payments »
    Quand Nadia lit le fournisseur d'identité
    Alors elle lit un fournisseur « github » à l'adresse https://github.com/, avec les organisations « acme, partners »
    Et elle lit les groupes « acme/platform, acme/payments »

  # Q1 : dans Microcks, la personne présente le jeton de Microcks, même quand la page autonome se connecte à GitHub.
  Scénario: L'identité lue est celle de la personne, d'où qu'elle vienne
    Étant donné une instance connectée à GitHub qui admet les organisations « acme »
    Et Nadia connectée par le fournisseur OIDC https://id.acme.example/realms/microcks avec les groupes « foundry-admins »
    Et que ce fournisseur envoie aussi la revendication foundry_provider
    Quand Nadia lit le fournisseur d'identité
    Alors elle lit un fournisseur « oidc » à l'adresse https://id.acme.example/realms/microcks, sans organisation

  # AC-04 : l'administrateur se reconnaît aujourd'hui à son groupe ; ce cas l'admet par un autre moyen.
  Scénario: Le fournisseur n'envoie aucun groupe
    Étant donné Nadia connectée par le fournisseur OIDC https://id.acme.example/realms/acme avec les groupes « »
    Et que Nadia administre l'instance sans passer par un groupe
    Quand Nadia lit le fournisseur d'identité
    Alors elle ne lit aucun groupe

  # AC-05
  Scénario: Claire, qui n'administre pas l'instance, est refusée
    Étant donné Claire connectée par le fournisseur OIDC https://id.acme.example/realms/acme avec les groupes « payments-team »
    Quand Claire lit le fournisseur d'identité
    Alors c'est refusé : administrateur requis
