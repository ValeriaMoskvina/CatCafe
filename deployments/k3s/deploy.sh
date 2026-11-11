#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$ROOT_DIR"

echo "==> [1/3] Building container images..."
docker build -t catcafe-server:latest -f apps/server/Dockerfile .
docker build -t catcafe-cats-brain:latest -f apps/cats-brain/Dockerfile .
docker build -t catcafe-cats-worker:latest -f apps/cats-worker/Dockerfile .
docker build -t catcafe-frontend:latest -f apps/frontend/Dockerfile .

echo "==> [2/3] Applying Kubernetes manifests..."
kubectl apply -k deployments/k8s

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
