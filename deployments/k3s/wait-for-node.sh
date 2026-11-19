#!/usr/bin/env bash
set -euo pipefail

K3S_KUBECTL=(sudo k3s kubectl)
API_TIMEOUT="${API_TIMEOUT:-300}"
READY_TIMEOUT="${READY_TIMEOUT:-300s}"
POLL_INTERVAL="${POLL_INTERVAL:-2}"

deadline=$((SECONDS + API_TIMEOUT))
while :; do
    nodes=$("${K3S_KUBECTL[@]}" get nodes -o name 2>/dev/null || true)
    if [ -n "$nodes" ]; then
        break
    fi
    if [ "$SECONDS" -ge "$deadline" ]; then
        echo "Timed out waiting for Kubernetes API after ${API_TIMEOUT}s" >&2
        exit 1
    fi
    sleep "$POLL_INTERVAL"
done

"${K3S_KUBECTL[@]}" wait --for=condition=Ready node --all --timeout="$READY_TIMEOUT"
"${K3S_KUBECTL[@]}" get nodes -o wide
