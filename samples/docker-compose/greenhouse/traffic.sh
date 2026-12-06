#!/bin/sh
# Plays a short, repeatable session against Greenhouse: reads, plants, waterings and an unknown plant.
# Run by the demo-traffic service; set GREENHOUSE_URL to play it against another address.
set -eu
greenhouse="${GREENHOUSE_URL:-http://greenhouse:8080}"

i=0
until curl -fs -o /dev/null "$greenhouse/plants"; do
  i=$((i + 1)); [ "$i" -lt 60 ] || { echo "Greenhouse did not answer at $greenhouse" >&2; exit 1; }
  sleep 1
done

call() { # <method> <path> [json body]
  if [ $# -eq 3 ]; then
    curl -s -o /dev/null -w "%{http_code} $1 $2\n" -X "$1" "$greenhouse$2" -H 'Content-Type: application/json' -d "$3"
  else
    curl -s -o /dev/null -w "%{http_code} $1 $2\n" -X "$1" "$greenhouse$2" -H 'Accept: application/json'
  fi
}

for round in 1 2 3; do
  call GET /plants
  for id in 1 2 3 4; do call GET "/plants/$id"; done
  call POST /plants "{\"name\":\"Chive $round\",\"species\":\"Allium schoenoprasum\"}"
  call POST /plants/1/waterings '{"liters":0.5}'
  call POST /plants/2/waterings "{\"liters\":1.$round}"
  call GET /plants/99
done
echo "session played"
