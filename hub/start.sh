#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
umask 077
if [[ ! -e .env ]]; then
  network=${CADDY_NETWORK:-inventory-hub-net}
  docker network inspect "$network" >/dev/null
  read_key=$(openssl rand -hex 32)
  write_key=$(openssl rand -hex 32)
  (set -C; printf 'READ_TOKEN=%s\nWRITE_TOKEN=%s\nCADDY_NETWORK=%s\n' "$read_key" "$write_key" "$network" > .env)
fi
chmod 600 .env
chmod 644 server.mjs index.html app.js style.css
docker compose -p service-broker up -d --force-recreate
docker compose -p service-broker exec -T broker node --input-type=module <<'JS'
import assert from 'node:assert/strict'
const base='http://service-broker:8080/broker'
const res=await fetch(base,{signal:AbortSignal.timeout(6000)})
assert.equal(res.status,200)
assert.match(await res.text(),/Service Broker/)
assert.equal((await fetch(base+'/result')).status,401)
console.log('Service Broker OK')
JS
