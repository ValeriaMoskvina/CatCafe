#!/usr/bin/env bash
set -euo pipefail

export DEBIAN_FRONTEND=noninteractive

sudo sysctl -w net.ipv6.conf.all.disable_ipv6=1 || true
sudo sysctl -w net.ipv6.conf.default.disable_ipv6=1 || true
sudo ufw disable || true
sudo ip link set dev eth0 mtu 1400 || true
sudo iptables -t mangle -A POSTROUTING -p tcp --tcp-flags SYN,RST SYN -j TCPMSS --clamp-mss-to-pmtu || true

echo "==> [1/4] Updating packages and installing dependencies..."
sudo apt-get update -y
sudo apt-get install -y curl ca-certificates gnupg docker.io

sudo usermod -aG docker "$USER" || true
sudo systemctl enable --now docker || true

echo "==> [2/4] Configuring Docker registry mirror and MTU..."
sudo mkdir -p /etc/docker
cat <<EOF | sudo tee /etc/docker/daemon.json
{
  "registry-mirrors": [
    "https://cr.yandex/mirror"
  ],
  "mtu": 1400
}
EOF
sudo systemctl daemon-reload || true
sudo systemctl restart docker || true

echo "==> [3/4] Configuring K3s registry mirror..."
sudo mkdir -p /etc/rancher/k3s
cat <<EOF | sudo tee /etc/rancher/k3s/registries.yaml
mirrors:
  docker.io:
    endpoint:
      - "https://cr.yandex/mirror"
EOF

echo "==> [4/4] Installing K3s..."
if ! command -v k3s &> /dev/null; then
    if [ -f "$HOME/CatCafeAPI/bin-k3s" ]; then
        sudo cp "$HOME/CatCafeAPI/bin-k3s" /usr/local/bin/k3s
        sudo chmod +x /usr/local/bin/k3s
    elif [ -f "./bin-k3s" ]; then
        sudo cp "./bin-k3s" /usr/local/bin/k3s
        sudo chmod +x /usr/local/bin/k3s
    fi

    INSTALL_SCRIPT=""
    if [ -f "$HOME/CatCafeAPI/k3s-install.sh" ]; then
        INSTALL_SCRIPT="$HOME/CatCafeAPI/k3s-install.sh"
    elif [ -f "./k3s-install.sh" ]; then
        INSTALL_SCRIPT="./k3s-install.sh"
    fi

    if [ -f "/usr/local/bin/k3s" ] && [ -n "$INSTALL_SCRIPT" ]; then
        INSTALL_K3S_SKIP_DOWNLOAD=true INSTALL_K3S_EXEC="--write-kubeconfig-mode 644" sh "$INSTALL_SCRIPT"
    else
        curl -sfL https://get.k3s.io | INSTALL_K3S_EXEC="--write-kubeconfig-mode 644" sh -
    fi
fi

mkdir -p "$HOME/.kube"
sudo cp /etc/rancher/k3s/k3s.yaml "$HOME/.kube/config"
sudo chown -R "$USER:$USER" "$HOME/.kube"
export KUBECONFIG=/etc/rancher/k3s/k3s.yaml

echo "==> Waiting for node to become ready..."
for i in $(seq 1 30); do
    if sudo k3s kubectl get nodes 2>/dev/null | grep -q "Ready"; then
        break
    fi
    sleep 2
done

echo "==> K3s installation completed successfully!"
kubectl cluster-info || true
kubectl get nodes -o wide || true
