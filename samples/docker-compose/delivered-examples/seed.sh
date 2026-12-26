#!/bin/sh
# Writes the sample data once, in the volume Foundry (user 1654, the chiseled image's app user) then writes in: the delivered
# examples of claims-team, and the team space of each API, since an API without owner shows no detail and nobody changes it.
# A journal already there is the teams' own, never rewritten.
set -eu
decisions=/data/decisions

once() { # <what> <file of the sample> <journal>
  if [ -e "$3" ]; then
    echo "$1: already there"
    return
  fi
  mkdir -p "$(dirname "$3")"
  cp "/delivered-examples/$2" "$3"
  chown 1654:1654 "$decisions" "$(dirname "$3")" "$3"
  echo "$1: written"
}

once "delivered examples" underwriting-cases.jsonl "$decisions/claims-team/delivered-examples.jsonl"
once "team spaces of the APIs" api-assignments.jsonl "$decisions/.access/api-assignments.jsonl"
