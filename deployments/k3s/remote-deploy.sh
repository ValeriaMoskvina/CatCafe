#!/usr/bin/env bash
set -euo pipefail

DEPLOY_DIR="$HOME/CatCafeAPI"
IMAGES_ARCHIVE="$DEPLOY_DIR/images.tar.gz"
K3S_KUBECTL=(sudo k3s kubectl)

on_error() {
    echo "==> Deployment failed, collecting diagnostics..."
    "${K3S_KUBECTL[@]}" -n catcafe get pods -o wide || true
    "${K3S_KUBECTL[@]}" -n catcafe describe pods || true
    "${K3S_KUBECTL[@]}" -n catcafe logs deployment/postgres --tail=100 || true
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

if [ "$existing_deploy" -eq 1 ]; then
    for workload in postgres rabbitmq catcafe-server catcafe-cats-brain catcafe-cats-worker catcafe-frontend; do
        "${K3S_KUBECTL[@]}" -n catcafe rollout status "deployment/$workload" --timeout=300s || true
    done

    for deployment in catcafe-server catcafe-cats-brain catcafe-cats-worker catcafe-frontend; do
        "${K3S_KUBECTL[@]}" -n catcafe rollout restart "deployment/$deployment"
    done
fi

echo "==> [3/3] Waiting for workloads to become ready..."
for workload in postgres rabbitmq catcafe-server catcafe-cats-brain catcafe-cats-worker catcafe-frontend; do
    "${K3S_KUBECTL[@]}" -n catcafe rollout status "deployment/$workload" --timeout=300s
done

echo "==> Deployment completed successfully!"
"${K3S_KUBECTL[@]}" -n catcafe get all
"${K3S_KUBECTL[@]}" -n catcafe get ingress
