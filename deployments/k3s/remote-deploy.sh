#!/usr/bin/env bash
set -euo pipefail

DEPLOY_DIR="$HOME/CatCafeAPI"
K8S_DIR="$DEPLOY_DIR/deployments/k8s"
IMAGES_ARCHIVE="$DEPLOY_DIR/images.tar.gz"
K3S_KUBECTL=(sudo k3s kubectl)

wait_for_apiserver() {
    local max_attempts="${1:-30}"
    for attempt in $(seq 1 "$max_attempts"); do
        if [ "$("${K3S_KUBECTL[@]}" get --raw='/readyz' 2>/dev/null || true)" = "ok" ]; then
            return 0
        fi
        sleep 2
    done

    sudo systemctl restart k3s || true
    for attempt in $(seq 1 30); do
        if [ "$("${K3S_KUBECTL[@]}" get --raw='/readyz' 2>/dev/null || true)" = "ok" ]; then
            return 0
        fi
        sleep 3
    done

    echo "Kubernetes API server is unavailable on 127.0.0.1:6443" >&2
    return 1
}

apply_manifest() {
    local file="$1"
    wait_for_apiserver 30
    for attempt in 1 2 3; do
        if "${K3S_KUBECTL[@]}" apply -f "$file"; then
            return 0
        fi
        if [ "$attempt" -eq 3 ]; then
            return 1
        fi
        wait_for_apiserver 20
        sleep 3
    done
}

apply_and_wait_deployment() {
    local manifest="$1"
    local deployment="$2"
    local timeout_sec="${3:-240}"
    local prev_rev=""
    local curr_rev=""

    if [ "$existing_deploy" -eq 1 ]; then
        prev_rev=$("${K3S_KUBECTL[@]}" -n catcafe get "deployment/$deployment" -o jsonpath='{.metadata.annotations.deployment\.kubernetes\.io/revision}' 2>/dev/null || true)
    fi

    apply_manifest "$manifest"

    if [ "$existing_deploy" -eq 1 ]; then
        curr_rev=$("${K3S_KUBECTL[@]}" -n catcafe get "deployment/$deployment" -o jsonpath='{.metadata.annotations.deployment\.kubernetes\.io/revision}' 2>/dev/null || true)
        if [ -n "$prev_rev" ] && [ "$curr_rev" = "$prev_rev" ]; then
            "${K3S_KUBECTL[@]}" -n catcafe rollout restart "deployment/$deployment" || true
        fi
    fi

    wait_for_apiserver 20
    "${K3S_KUBECTL[@]}" -n catcafe rollout status "deployment/$deployment" --timeout="${timeout_sec}s"
}

on_error() {
    echo "==> Deployment failed, collecting diagnostics..."
    "${K3S_KUBECTL[@]}" -n catcafe get pods -o wide || true
    "${K3S_KUBECTL[@]}" -n catcafe describe pods || true
    "${K3S_KUBECTL[@]}" -n catcafe logs deployment/catcafe-server --tail=100 || true
    "${K3S_KUBECTL[@]}" -n catcafe logs deployment/catcafe-cats-brain --tail=50 || true
    "${K3S_KUBECTL[@]}" -n catcafe logs deployment/catcafe-cats-worker --tail=50 || true
    "${K3S_KUBECTL[@]}" -n catcafe logs deployment/postgres --tail=100 || true
    "${K3S_KUBECTL[@]}" -n catcafe logs deployment/rabbitmq --tail=100 || true
    "${K3S_KUBECTL[@]}" -n catcafe logs deployment/kibana --tail=50 || true
    "${K3S_KUBECTL[@]}" -n catcafe logs deployment/elasticsearch --tail=50 || true
}
trap on_error ERR

if ! command -v k3s >/dev/null 2>&1; then
    bash "$DEPLOY_DIR/deployments/k3s/install-k3s.sh"
fi

echo "==> [1/3] Provisioning container images into K3s containerd..."
for attempt in $(seq 1 30); do
    if sudo k3s crictl info >/dev/null 2>&1; then
        break
    fi
    sleep 2
done
wait_for_apiserver 30

disk_use=$(df -P / | awk 'NR==2 {gsub(/%/,"",$5); print $5}')
if [ "${disk_use:-0}" -ge 80 ]; then
    sudo k3s crictl rmi --prune >/dev/null 2>&1 || true
fi

if [ -n "${IMAGE_REGISTRY:-}" ] && [ -n "${IMAGE_TAG:-}" ]; then
    pull_auth=()
    if [ -n "${GHCR_USERNAME:-}" ] && [ -n "${GHCR_TOKEN:-}" ]; then
        pull_auth=(--user "${GHCR_USERNAME}:${GHCR_TOKEN}")
    fi

    for image in catcafe-server catcafe-cats-brain catcafe-cats-worker catcafe-frontend; do
        image_ref="${IMAGE_REGISTRY}/${image}:${IMAGE_TAG}"
        for attempt in 1 2 3; do
            if sudo k3s ctr -n k8s.io images pull "${pull_auth[@]}" "$image_ref"; then
                break
            fi
            if [ "$attempt" -eq 3 ]; then
                exit 1
            fi
            sleep 5
        done
    done
elif [ -f "$IMAGES_ARCHIVE" ]; then
    for attempt in 1 2 3; do
        if gzip -dc "$IMAGES_ARCHIVE" | sudo k3s ctr -n k8s.io images import -; then
            break
        fi
        if [ "$attempt" -eq 3 ]; then
            exit 1
        fi
        sleep 5
    done
    rm -f "$IMAGES_ARCHIVE"
else
    echo "Neither IMAGE_REGISTRY/IMAGE_TAG nor $IMAGES_ARCHIVE is provided" >&2
    exit 1
fi

echo "==> [2/3] Applying Kubernetes manifests sequentially..."
existing_deploy=1
if ! "${K3S_KUBECTL[@]}" -n catcafe get deployment catcafe-server >/dev/null 2>&1; then
    existing_deploy=0
fi

old_pg_user=""
old_pg_pass=""
old_pg_db=""
old_rmq_user=""
old_grafana_user=""
if [ "$existing_deploy" -eq 1 ]; then
    old_pg_user=$("${K3S_KUBECTL[@]}" -n catcafe get secret catcafe-secrets -o jsonpath='{.data.POSTGRES_USER}' 2>/dev/null | base64 -d || true)
    old_pg_pass=$("${K3S_KUBECTL[@]}" -n catcafe get secret catcafe-secrets -o jsonpath='{.data.POSTGRES_PASSWORD}' 2>/dev/null | base64 -d || true)
    old_pg_db=$("${K3S_KUBECTL[@]}" -n catcafe get secret catcafe-secrets -o jsonpath='{.data.POSTGRES_DB}' 2>/dev/null | base64 -d || true)
    old_rmq_user=$("${K3S_KUBECTL[@]}" -n catcafe get secret catcafe-secrets -o jsonpath='{.data.RABBITMQ_DEFAULT_USER}' 2>/dev/null | base64 -d || true)
    old_grafana_user=$("${K3S_KUBECTL[@]}" -n catcafe get secret catcafe-secrets -o jsonpath='{.data.GRAFANA_ADMIN_USER}' 2>/dev/null | base64 -d || true)
fi

for base_manifest in 00-namespace.yaml 01-secrets.yaml 02-configmaps.yaml 10-ingress.yaml 11-observability-config.yaml; do
    apply_manifest "$K8S_DIR/$base_manifest"
done

apply_and_wait_deployment "$K8S_DIR/03-postgres.yaml" "postgres" 180
apply_and_wait_deployment "$K8S_DIR/04-rabbitmq.yaml" "rabbitmq" 180

pg_user=$("${K3S_KUBECTL[@]}" -n catcafe get secret catcafe-secrets -o jsonpath='{.data.POSTGRES_USER}' | base64 -d)
pg_pass=$("${K3S_KUBECTL[@]}" -n catcafe get secret catcafe-secrets -o jsonpath='{.data.POSTGRES_PASSWORD}' | base64 -d)
pg_db=$("${K3S_KUBECTL[@]}" -n catcafe get secret catcafe-secrets -o jsonpath='{.data.POSTGRES_DB}' | base64 -d)
rmq_user=$("${K3S_KUBECTL[@]}" -n catcafe get secret catcafe-secrets -o jsonpath='{.data.RABBITMQ_DEFAULT_USER}' | base64 -d)
rmq_pass=$("${K3S_KUBECTL[@]}" -n catcafe get secret catcafe-secrets -o jsonpath='{.data.RABBITMQ_DEFAULT_PASS}' | base64 -d)
grafana_user=$("${K3S_KUBECTL[@]}" -n catcafe get secret catcafe-secrets -o jsonpath='{.data.GRAFANA_ADMIN_USER}' | base64 -d)
grafana_pass=$("${K3S_KUBECTL[@]}" -n catcafe get secret catcafe-secrets -o jsonpath='{.data.GRAFANA_ADMIN_PASSWORD}' | base64 -d)

if [ "$existing_deploy" -eq 1 ]; then
    pg_auth_user=""
    pg_auth_pass=""
    for candidate_pair in \
        "${old_pg_user}:${old_pg_pass}" \
        "${pg_user}:${pg_pass}" \
        "postgres:${old_pg_pass}" \
        "postgres:${pg_pass}"; do
        c_user="${candidate_pair%%:*}"
        c_pass="${candidate_pair#*:}"
        if [ -n "$c_user" ] && "${K3S_KUBECTL[@]}" -n catcafe exec deployment/postgres -- env PGPASSWORD="$c_pass" psql -U "$c_user" -d postgres -c "SELECT 1;" >/dev/null 2>&1; then
            pg_auth_user="$c_user"
            pg_auth_pass="$c_pass"
            break
        fi
    done

    if [ -n "$pg_auth_user" ]; then
        if [ "$pg_user" = "$pg_auth_user" ]; then
            "${K3S_KUBECTL[@]}" -n catcafe exec deployment/postgres -- env PGPASSWORD="$pg_auth_pass" psql -v ON_ERROR_STOP=1 -U "$pg_auth_user" -d postgres -c "ALTER ROLE \"$pg_user\" WITH PASSWORD '$pg_pass';" >/dev/null
        else
            role_exists=$("${K3S_KUBECTL[@]}" -n catcafe exec deployment/postgres -- env PGPASSWORD="$pg_auth_pass" psql -U "$pg_auth_user" -d postgres -tAc "SELECT 1 FROM pg_roles WHERE rolname='$pg_user';" || true)
            if [ "$role_exists" = "1" ]; then
                "${K3S_KUBECTL[@]}" -n catcafe exec deployment/postgres -- env PGPASSWORD="$pg_auth_pass" psql -v ON_ERROR_STOP=1 -U "$pg_auth_user" -d postgres -c "ALTER ROLE \"$pg_user\" WITH SUPERUSER LOGIN PASSWORD '$pg_pass';" >/dev/null
            else
                "${K3S_KUBECTL[@]}" -n catcafe exec deployment/postgres -- env PGPASSWORD="$pg_auth_pass" psql -v ON_ERROR_STOP=1 -U "$pg_auth_user" -d postgres -c "CREATE ROLE \"$pg_user\" WITH SUPERUSER LOGIN PASSWORD '$pg_pass';" >/dev/null
            fi
        fi

        if [ -n "$old_pg_db" ] && [ "$old_pg_db" != "$pg_db" ]; then
            target_db_exists=$("${K3S_KUBECTL[@]}" -n catcafe exec deployment/postgres -- env PGPASSWORD="$pg_pass" psql -U "$pg_user" -d postgres -tAc "SELECT 1 FROM pg_database WHERE datname='$pg_db';" || true)
            if [ "$target_db_exists" != "1" ]; then
                "${K3S_KUBECTL[@]}" -n catcafe exec deployment/postgres -- env PGPASSWORD="$pg_pass" psql -v ON_ERROR_STOP=1 -U "$pg_user" -d postgres -c "CREATE DATABASE \"$pg_db\" OWNER \"$pg_user\";" >/dev/null || true
            fi
        else
            target_db_exists=$("${K3S_KUBECTL[@]}" -n catcafe exec deployment/postgres -- env PGPASSWORD="$pg_pass" psql -U "$pg_user" -d postgres -tAc "SELECT 1 FROM pg_database WHERE datname='$pg_db';" || true)
            if [ "$target_db_exists" != "1" ]; then
                "${K3S_KUBECTL[@]}" -n catcafe exec deployment/postgres -- env PGPASSWORD="$pg_pass" psql -v ON_ERROR_STOP=1 -U "$pg_user" -d postgres -c "CREATE DATABASE \"$pg_db\" OWNER \"$pg_user\";" >/dev/null
            fi
        fi

        "${K3S_KUBECTL[@]}" -n catcafe exec deployment/postgres -- env PGPASSWORD="$pg_pass" psql -v ON_ERROR_STOP=1 -U "$pg_user" -d postgres -c "ALTER DATABASE \"$pg_db\" OWNER TO \"$pg_user\";" >/dev/null || true
        if [ "$pg_user" != "postgres" ]; then
            "${K3S_KUBECTL[@]}" -n catcafe exec deployment/postgres -- env PGPASSWORD="$pg_auth_pass" psql -v ON_ERROR_STOP=1 -U "$pg_auth_user" -d postgres -c "ALTER ROLE postgres WITH PASSWORD '$pg_pass';" >/dev/null 2>&1 || true
        fi

        "${K3S_KUBECTL[@]}" -n catcafe exec deployment/postgres -- env PGPASSWORD="$pg_pass" psql -v ON_ERROR_STOP=1 -U "$pg_user" -d "$pg_db" -c "SELECT 1;" >/dev/null
    fi

    for i in $(seq 1 20); do
        if "${K3S_KUBECTL[@]}" -n catcafe exec deployment/rabbitmq -- rabbitmqctl await_startup >/dev/null 2>&1; then
            break
        fi
        if [ "$i" -eq 20 ]; then
            "${K3S_KUBECTL[@]}" -n catcafe exec deployment/rabbitmq -- rabbitmqctl await_startup
        fi
        sleep 3
    done
    "${K3S_KUBECTL[@]}" -n catcafe exec deployment/rabbitmq -- rabbitmqctl change_password "$rmq_user" "$rmq_pass" >/dev/null 2>&1 || true
    "${K3S_KUBECTL[@]}" -n catcafe exec deployment/rabbitmq -- rabbitmqctl authenticate_user "$rmq_user" "$rmq_pass" >/dev/null
    if [ -n "$old_rmq_user" ] && [ "$old_rmq_user" != "$rmq_user" ]; then
        "${K3S_KUBECTL[@]}" -n catcafe exec deployment/rabbitmq -- rabbitmqctl delete_user "$old_rmq_user" >/dev/null 2>&1 || true
    fi
fi

echo "==> [3/3] Rolling out applications and observability sequentially..."
apply_and_wait_deployment "$K8S_DIR/07-cats-brain.yaml" "catcafe-cats-brain" 180
apply_and_wait_deployment "$K8S_DIR/08-cats-worker.yaml" "catcafe-cats-worker" 180
apply_and_wait_deployment "$K8S_DIR/06-server.yaml" "catcafe-server" 240
apply_and_wait_deployment "$K8S_DIR/09-frontend.yaml" "catcafe-frontend" 240

apply_and_wait_deployment "$K8S_DIR/15-postgres-exporter.yaml" "postgres-exporter" 180
apply_and_wait_deployment "$K8S_DIR/12-otel-collector.yaml" "otel-collector" 180
apply_and_wait_deployment "$K8S_DIR/13-jaeger.yaml" "jaeger" 240
apply_and_wait_deployment "$K8S_DIR/14-prometheus.yaml" "prometheus" 240
apply_and_wait_deployment "$K8S_DIR/16-grafana.yaml" "grafana" 240
apply_and_wait_deployment "$K8S_DIR/17-elasticsearch.yaml" "elasticsearch" 420
apply_and_wait_deployment "$K8S_DIR/18-kibana.yaml" "kibana" 420

apply_manifest "$K8S_DIR/19-fluent-bit.yaml"
wait_for_apiserver 20
"${K3S_KUBECTL[@]}" -n catcafe rollout status daemonset/fluent-bit --timeout=180s

if [ "$existing_deploy" -eq 1 ]; then
    printf '%s\n' "$grafana_pass" | "${K3S_KUBECTL[@]}" -n catcafe exec -i deployment/grafana -- grafana cli --homepath /usr/share/grafana --config /etc/grafana/grafana.ini admin reset-admin-password --user-id 1 --password-from-stdin >/dev/null
    for try_user in "$old_grafana_user" "admin" "$grafana_user"; do
        if [ -n "$try_user" ] && [ "$try_user" != "$grafana_user" ]; then
            if "${K3S_KUBECTL[@]}" -n catcafe exec deployment/grafana -- curl -fsS -u "${try_user}:${grafana_pass}" -X PUT -H "Content-Type: application/json" -d "{\"login\":\"${grafana_user}\"}" "http://127.0.0.1:3000/grafana/api/users/1" >/dev/null 2>&1; then
                break
            fi
        fi
    done
    "${K3S_KUBECTL[@]}" -n catcafe exec deployment/grafana -- curl -fsS -u "${grafana_user}:${grafana_pass}" "http://127.0.0.1:3000/grafana/api/org" >/dev/null

    if [ -n "$old_pg_user" ] && [ "$old_pg_user" != "$pg_user" ]; then
        "${K3S_KUBECTL[@]}" -n catcafe exec deployment/postgres -- env PGPASSWORD="$pg_pass" psql -v ON_ERROR_STOP=1 -U "$pg_user" -d postgres -c "ALTER ROLE \"$old_pg_user\" WITH NOLOGIN;" >/dev/null 2>&1 || true
    fi
fi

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

sudo k3s crictl rmi --prune >/dev/null 2>&1 || true

echo "==> Deployment completed successfully!"
"${K3S_KUBECTL[@]}" -n catcafe get all
"${K3S_KUBECTL[@]}" -n catcafe get ingress
echo "==> Server logs:"
"${K3S_KUBECTL[@]}" -n catcafe logs deployment/catcafe-server --tail=100 || true
echo "==> Postgres logs:"
"${K3S_KUBECTL[@]}" -n catcafe logs deployment/postgres --tail=50 || true
