#!/usr/bin/env bash
set -euo pipefail

export DEBIAN_FRONTEND=noninteractive

echo "==> [1/5] Updating packages and installing dependencies..."
sudo apt-get update -y
sudo apt-get install -y curl git ufw ca-certificates gnupg docker.io

sudo usermod -aG docker "$USER" || true
sudo systemctl enable --now docker || true

echo "==> [2/5] Configuring Docker registry mirror..."
sudo mkdir -p /etc/docker
cat <<EOF | sudo tee /etc/docker/daemon.json
{
  "registry-mirrors": [
    "https://cr.yandex/mirror"
  ]
}
EOF
sudo systemctl daemon-reload || true
sudo systemctl restart docker || true

echo "==> [3/5] Configuring K3s registry mirror..."
sudo mkdir -p /etc/rancher/k3s
cat <<EOF | sudo tee /etc/rancher/k3s/registries.yaml
mirrors:
  docker.io:
    endpoint:
      - "https://cr.yandex/mirror"
EOF

echo "==> [4/5] Installing K3s..."
if ! command -v k3s &> /dev/null; then
    curl -sfL https://get.k3s.io | INSTALL_K3S_EXEC="--write-kubeconfig-mode 644" sh -
fi

echo "==> [5/5] Configuring Firewall and Kubeconfig..."
sudo ufw allow 22/tcp || true
sudo ufw allow 80/tcp || true
sudo ufw allow 443/tcp || true
sudo ufw allow 6443/tcp || true
sudo ufw default allow routed || true
sudo ufw allow from 10.42.0.0/16 to any || true
sudo ufw allow from 10.43.0.0/16 to any || true
sudo ufw --force enable || true

mkdir -p "$HOME/.kube"
sudo cp /etc/rancher/k3s/k3s.yaml "$HOME/.kube/config"
sudo chown -R "$USER:$USER" "$HOME/.kube"
export KUBECONFIG=/etc/rancher/k3s/k3s.yaml

echo "==> K3s installation completed successfully!"
kubectl cluster-info || true
kubectl get nodes -o wide || true
