# The schema of Foundry's state, managed by Atlas (declarative: the desired state, never a migration). The chart's
# schema Job runs the same command with the SQLite database of the pod:
#   atlas schema apply --env sqlite --url "sqlite:///var/lib/foundry/state/foundry.db"
env "sqlite" {
  src = "file://sqlite/schema.sql"
  dev = "sqlite://dev?mode=memory"
}

# PostgreSQL: the URL is the connection string of the Secret the schema Job mounts read-only, read from its file, never
# given as an argument nor an environment variable:
#   atlas schema apply --env postgresql
# Atlas manages the schema public only, so that a database holding other schemas keeps them. Its dev database, where it
# evaluates the desired state, is the ephemeral PostgreSQL the schema Job runs beside it, never the instance's database.
data "runtimevar" "postgresql" {
  url = "file:///var/run/secrets/foundry/postgresql/connection-uri?decoder=string"
}

env "postgresql" {
  src     = "file://postgresql/schema.sql"
  url     = data.runtimevar.postgresql
  dev     = "postgres://atlas@localhost:5432/atlas?sslmode=disable"
  schemas = ["public"]
}
