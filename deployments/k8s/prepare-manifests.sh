#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"
OUT_DIR="$SCRIPT_DIR/.rendered"

ENV_FILE="$REPO_ROOT/.env"
if [ ! -f "$ENV_FILE" ] && [ -f "$REPO_ROOT/.env.example" ]; then
    ENV_FILE="$REPO_ROOT/.env.example"
fi

if [ -f "$ENV_FILE" ]; then
    set -a
    while IFS='=' read -r raw_key raw_val || [ -n "$raw_key" ]; do
        key="$(printf '%s' "$raw_key" | tr -d '\r' | sed 's/^[[:space:]]*//;s/[[:space:]]*$//')"
        case "$key" in
            ""|\#*) continue ;;
        esac
        val="$(printf '%s' "${raw_val:-}" | tr -d '\r')"
        val="${val%\"}"
        val="${val#\"}"
        val="${val%\'}"
        val="${val#\'}"
        if [ -z "${!key:-}" ]; then
            export "$key=$val"
        fi
    done < "$ENV_FILE"
    set +a
fi

POSTGRES_USER="${POSTGRES_USER:-postgres}"
POSTGRES_PASSWORD="${POSTGRES_PASSWORD:-postgres}"
POSTGRES_DB="${POSTGRES_DB:-catcafe}"
RABBITMQ_DEFAULT_USER="${RABBITMQ_DEFAULT_USER:-catcafe}"
RABBITMQ_DEFAULT_PASS="${RABBITMQ_DEFAULT_PASS:-catcafe_pass}"
GRAFANA_ADMIN_USER="${GRAFANA_ADMIN_USER:-admin}"
GRAFANA_ADMIN_PASSWORD="${GRAFANA_ADMIN_PASSWORD:-admin}"

if [ -z "${JWT_SECRET_KEY:-}" ]; then
    if command -v openssl >/dev/null 2>&1; then
        JWT_SECRET_KEY="$(openssl rand -hex 32)"
    elif command -v python3 >/dev/null 2>&1; then
        JWT_SECRET_KEY="$(python3 -c 'import secrets; print(secrets.token_hex(32))')"
    else
        echo "JWT_SECRET_KEY is not set and neither openssl nor python3 is available to generate a local secret." >&2
        exit 1
    fi
fi

if [ -z "${INTERNAL_API_KEY:-}" ]; then
    if command -v openssl >/dev/null 2>&1; then
        INTERNAL_API_KEY="$(openssl rand -hex 24)"
    elif command -v python3 >/dev/null 2>&1; then
        INTERNAL_API_KEY="$(python3 -c 'import secrets; print(secrets.token_hex(24))')"
    else
        echo "INTERNAL_API_KEY is not set and neither openssl nor python3 is available to generate a local secret." >&2
        exit 1
    fi
fi

compute_rabbitmq_hash() {
    local pass="$1"
    if command -v python3 >/dev/null 2>&1; then
        python3 -c 'import base64, hashlib, os, sys; salt = os.urandom(4); print(base64.b64encode(salt + hashlib.sha256(salt + sys.argv[1].encode("utf-8")).digest()).decode("utf-8"))' "$pass"
    elif command -v python >/dev/null 2>&1; then
        python -c 'import base64, hashlib, os, sys; salt = os.urandom(4); print(base64.b64encode(salt + hashlib.sha256(salt + sys.argv[1].encode("utf-8")).digest()).decode("utf-8"))' "$pass"
    elif command -v openssl >/dev/null 2>&1; then
        local salt_hex pass_hex combined_hash
        salt_hex="$(openssl rand -hex 4)"
        pass_hex="$(printf '%s' "$pass" | od -An -tx1 | tr -d ' \n')"
        combined_hash="$(printf '%s%s' "$salt_hex" "$pass_hex" | xxd -r -p | openssl dgst -sha256 -binary | od -An -tx1 | tr -d ' \n')"
        printf '%s%s' "$salt_hex" "$combined_hash" | xxd -r -p | base64 | tr -d '\n'
        printf '\n'
    else
        echo "python3, python, or openssl+xxd is required to compute the RabbitMQ SHA-256 password hash." >&2
        exit 1
    fi
}

RMQ_HASH="$(compute_rabbitmq_hash "$RABBITMQ_DEFAULT_PASS")"

KUBECTL_BIN="${KUBECTL_BIN:-$(command -v kubectl || command -v kubectl.exe || true)}"
if [ -z "$KUBECTL_BIN" ]; then
    echo "kubectl is required to generate 01-secrets.yaml." >&2
    exit 1
fi

rm -rf "$OUT_DIR"
mkdir -p "$OUT_DIR"
cp "$SCRIPT_DIR"/*.yaml "$OUT_DIR"/

"$KUBECTL_BIN" create secret generic catcafe-secrets \
    --namespace=catcafe \
    --from-literal=POSTGRES_USER="$POSTGRES_USER" \
    --from-literal=POSTGRES_PASSWORD="$POSTGRES_PASSWORD" \
    --from-literal=POSTGRES_DB="$POSTGRES_DB" \
    --from-literal=RABBITMQ_DEFAULT_USER="$RABBITMQ_DEFAULT_USER" \
    --from-literal=RABBITMQ_DEFAULT_PASS="$RABBITMQ_DEFAULT_PASS" \
    --from-literal=GRAFANA_ADMIN_USER="$GRAFANA_ADMIN_USER" \
    --from-literal=GRAFANA_ADMIN_PASSWORD="$GRAFANA_ADMIN_PASSWORD" \
    --from-literal="ConnectionStrings__DefaultConnection=Host=postgres;Port=5432;Database=${POSTGRES_DB};Username=${POSTGRES_USER};Password=${POSTGRES_PASSWORD}" \
    --from-literal="Jwt__SecretKey=${JWT_SECRET_KEY}" \
    --from-literal="InternalAuth__ApiKey=${INTERNAL_API_KEY}" \
    --dry-run=client -o yaml > "$OUT_DIR/01-secrets.yaml"

if command -v python3 >/dev/null 2>&1; then
    python3 -c '
from pathlib import Path
import sys
p = Path(sys.argv[1])
text = p.read_text(encoding="utf-8")
text = text.replace("__RABBITMQ_USER__", sys.argv[2]).replace("__RABBITMQ_HASH__", sys.argv[3])
p.write_text(text, encoding="utf-8")
' "$OUT_DIR/04-rabbitmq.yaml" "$RABBITMQ_DEFAULT_USER" "$RMQ_HASH"
else
    escaped_user="${RABBITMQ_DEFAULT_USER//\\/\\\\}"
    escaped_user="${escaped_user//&/\\&}"
    escaped_user="${escaped_user//|/\\|}"
    escaped_hash="${RMQ_HASH//\\/\\\\}"
    escaped_hash="${escaped_hash//&/\\&}"
    escaped_hash="${escaped_hash//|/\\|}"
    sed -i.bak "s|__RABBITMQ_USER__|${escaped_user}|g; s|__RABBITMQ_HASH__|${escaped_hash}|g" "$OUT_DIR/04-rabbitmq.yaml"
    rm -f "$OUT_DIR/04-rabbitmq.yaml.bak"
fi

echo "Prepared Kubernetes manifests in $OUT_DIR"
