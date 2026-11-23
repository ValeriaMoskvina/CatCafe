#!/usr/bin/env bash
set -euo pipefail

export DEBIAN_FRONTEND=noninteractive

sudo sysctl -w net.ipv6.conf.all.disable_ipv6=1
sudo sysctl -w net.ipv6.conf.default.disable_ipv6=1
sudo ip link set dev eth0 mtu 1400
sudo iptables -t mangle -C POSTROUTING -p tcp --tcp-flags SYN,RST SYN -j TCPMSS --clamp-mss-to-pmtu 2>/dev/null || sudo iptables -t mangle -A POSTROUTING -p tcp --tcp-flags SYN,RST SYN -j TCPMSS --clamp-mss-to-pmtu

echo "==> Installing K3s dependencies..."
sudo apt-get update -y
sudo apt-get install -y curl ca-certificates iptables

sudo mkdir -p /etc/rancher/k3s
cat <<'EOF' | sudo tee /etc/rancher/k3s/registries.yaml
mirrors:
  docker.io:
    endpoint:
      - "https://cr.yandex/mirror"
EOF

if ! command -v k3s >/dev/null 2>&1; then
    echo "==> Installing K3s..."
    if [ -f "$HOME/CatCafeAPI/bin-k3s" ]; then
        sudo install -m 0755 "$HOME/CatCafeAPI/bin-k3s" /usr/local/bin/k3s
        INSTALL_K3S_SKIP_DOWNLOAD=true INSTALL_K3S_EXEC="--write-kubeconfig-mode 644" sh "$HOME/CatCafeAPI/k3s-install.sh"
    else
        curl -sfL https://get.k3s.io | INSTALL_K3S_EXEC="--write-kubeconfig-mode 644" sh -
    fi
fi

sudo mkdir -p "$HOME/.kube"
sudo cp /etc/rancher/k3s/k3s.yaml "$HOME/.kube/config"
sudo chown -R "$USER:$USER" "$HOME/.kube"

echo "==> Waiting for the node to become ready..."
sudo k3s kubectl wait --for=condition=Ready node --all --timeout=300s

sudo k3s kubectl get nodes -o wide
