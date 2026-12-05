#!/usr/bin/env bash
set -euo pipefail

DEPLOY_DIR="$HOME/CatCafeAPI"
IMAGES_ARCHIVE="$DEPLOY_DIR/images.tar.gz"
K3S_KUBECTL=(sudo k3s kubectl)

on_error() {
    echo "==> Deployment failed, collecting diagnostics..."
    "${K3S_KUBECTL[@]}" -n catcafe get pods -o wide || true
    "${K3S_KUBECTL[@]}" -n catcafe describe pods || true
    "${K3S_KUBECTL[@]}" -n catcafe logs deployment/catcafe-server --tail=100 || true
    "${K3S_KUBECTL[@]}" -n catcafe logs deployment/postgres --tail=100 || true
    "${K3S_KUBECTL[@]}" -n catcafe logs deployment/rabbitmq --tail=100 || true
    "${K3S_KUBECTL[@]}" -n catcafe logs deployment/kibana --tail=50 || true
    "${K3S_KUBECTL[@]}" -n catcafe logs deployment/elasticsearch --tail=50 || true
}
trap on_error ERR

if ! command -v k3s >/dev/null 2>&1; then
    bash "$DEPLOY_DIR/deployments/k3s/install-k3s.sh"
fi

if [ ! -f "$IMAGES_ARCHIVE" ]; then
    echo "Missing $IMAGES_ARCHIVE" >&2
    exit 1
fi

echo "==> [1/3] Importing container images into K3s containerd..."
gzip -dc "$IMAGES_ARCHIVE" | sudo k3s ctr -n k8s.io images import -
rm -f "$IMAGES_ARCHIVE"

echo "==> [2/3] Applying Kubernetes manifests..."
existing_deploy=1
if ! "${K3S_KUBECTL[@]}" -n catcafe get deployment catcafe-server >/dev/null 2>&1; then
    existing_deploy=0
fi

"${K3S_KUBECTL[@]}" apply -k "$DEPLOY_DIR/deployments/k8s"

echo "==> [3/3] Waiting for workloads to become ready..."
for workload in postgres rabbitmq; do
    "${K3S_KUBECTL[@]}" -n catcafe rollout status "deployment/$workload" --timeout=180s
done

if [ "$existing_deploy" -eq 1 ]; then
    pg_user=$("${K3S_KUBECTL[@]}" -n catcafe get secret catcafe-secrets -o jsonpath='{.data.POSTGRES_USER}' | base64 -d)
    pg_pass=$("${K3S_KUBECTL[@]}" -n catcafe get secret catcafe-secrets -o jsonpath='{.data.POSTGRES_PASSWORD}' | base64 -d)
    "${K3S_KUBECTL[@]}" -n catcafe exec deployment/postgres -- psql -U "$pg_user" -d postgres -c "ALTER USER \"$pg_user\" WITH PASSWORD '$pg_pass';" 2>/dev/null || true

    for deployment in catcafe-cats-brain catcafe-cats-worker postgres-exporter otel-collector jaeger prometheus grafana catcafe-frontend; do
        "${K3S_KUBECTL[@]}" -n catcafe rollout restart "deployment/$deployment" || true
    done

    for deployment in catcafe-cats-brain catcafe-cats-worker; do
        "${K3S_KUBECTL[@]}" -n catcafe rollout status "deployment/$deployment" --timeout=180s
    done

    "${K3S_KUBECTL[@]}" -n catcafe rollout restart deployment/catcafe-server || true
fi

for workload in catcafe-server catcafe-cats-brain catcafe-cats-worker catcafe-frontend otel-collector jaeger prometheus postgres-exporter grafana elasticsearch kibana; do
    "${K3S_KUBECTL[@]}" -n catcafe rollout status "deployment/$workload" --timeout=240s
done
"${K3S_KUBECTL[@]}" -n catcafe rollout status daemonset/fluent-bit --timeout=180s

internal_api_key=$("${K3S_KUBECTL[@]}" -n catcafe get secret catcafe-secrets -o jsonpath='{.data.InternalAuth__ApiKey}' | base64 -d || true)
sync_headers=()
if [ -n "$internal_api_key" ]; then
    sync_headers=(-H "X-Internal-Api-Key: $internal_api_key")
fi

for i in $(seq 1 10); do
    if curl -fsS "${sync_headers[@]}" -X POST http://127.0.0.1/api/v1/cafe/sync-cats >/dev/null 2>&1 || "${K3S_KUBECTL[@]}" -n catcafe exec deployment/catcafe-server -- curl -fsS "${sync_headers[@]}" -X POST http://localhost:80/api/v1/cafe/sync-cats >/dev/null 2>&1; then
        echo "==> Cat synchronization completed"
        break
    fi
    sleep 2
done

echo "==> Deployment completed successfully!"
"${K3S_KUBECTL[@]}" -n catcafe get all
"${K3S_KUBECTL[@]}" -n catcafe get ingress
echo "==> Server logs:"
"${K3S_KUBECTL[@]}" -n catcafe logs deployment/catcafe-server --tail=100 || true
echo "==> Postgres logs:"
"${K3S_KUBECTL[@]}" -n catcafe logs deployment/postgres --tail=50 || true
