#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$ROOT_DIR"

if [ -f "$HOME/.kube/config" ]; then
    export KUBECONFIG="$HOME/.kube/config"
else
    export KUBECONFIG=/etc/rancher/k3s/k3s.yaml
fi

DOCKER_CMD="docker"
if ! docker info &>/dev/null; then
    DOCKER_CMD="sudo docker"
fi

echo "==> [1/3] Building container images..."
$DOCKER_CMD build -t catcafe-server:latest -f apps/server/Dockerfile .
$DOCKER_CMD build -t catcafe-cats-brain:latest -f apps/cats-brain/Dockerfile .
$DOCKER_CMD build -t catcafe-cats-worker:latest -f apps/cats-worker/Dockerfile .
$DOCKER_CMD build -t catcafe-frontend:latest -f apps/frontend/Dockerfile .

echo "==> Importing images into K3s containerd..."
$DOCKER_CMD save catcafe-server:latest | sudo k3s ctr -n k8s.io images import -
$DOCKER_CMD save catcafe-cats-brain:latest | sudo k3s ctr -n k8s.io images import -
$DOCKER_CMD save catcafe-cats-worker:latest | sudo k3s ctr -n k8s.io images import -
$DOCKER_CMD save catcafe-frontend:latest | sudo k3s ctr -n k8s.io images import -

echo "==> [2/3] Applying Kubernetes manifests..."
kubectl apply -k deployments/k8s

kubectl -n catcafe rollout restart deployment/catcafe-server || true
kubectl -n catcafe rollout restart deployment/catcafe-cats-brain || true
kubectl -n catcafe rollout restart deployment/catcafe-cats-worker || true
kubectl -n catcafe rollout restart deployment/catcafe-frontend || true

echo "==> [3/3] Waiting for deployments to become ready..."
kubectl -n catcafe rollout status deployment/postgres --timeout=120s
kubectl -n catcafe rollout status deployment/rabbitmq --timeout=120s
kubectl -n catcafe rollout status deployment/minio --timeout=120s
kubectl -n catcafe rollout status deployment/catcafe-server --timeout=180s
kubectl -n catcafe rollout status deployment/catcafe-cats-brain --timeout=120s
kubectl -n catcafe rollout status deployment/catcafe-cats-worker --timeout=120s
kubectl -n catcafe rollout status deployment/catcafe-frontend --timeout=120s

echo "==> CatCafe cluster deployed successfully!"
kubectl -n catcafe get all
kubectl -n catcafe get ingress
