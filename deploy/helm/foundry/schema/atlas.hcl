# The schema of Foundry's state, managed by Atlas (declarative: the desired state, never a migration). The chart's
# schema Job runs the same command with the SQLite database of the pod:
#   atlas schema apply --env sqlite --url "sqlite:///var/lib/foundry/state/foundry.db"
env "sqlite" {
  src = "file://sqlite/schema.sql"
  dev = "sqlite://dev?mode=memory"
}
