#!/bin/sh
set -eu
(
  until [ -s /var/lib/rabbitmq/.erlang.cookie ] && su-exec rabbitmq rabbitmqctl await_startup >/dev/null 2>&1; do
    sleep 1
  done
  user="${RABBITMQ_DEFAULT_USER:-catcafe}"
  pass="${RABBITMQ_DEFAULT_PASS:-catcafe_pass}"
  if su-exec rabbitmq rabbitmqctl list_users -q | awk '{print $1}' | grep -Fxq "$user"; then
    su-exec rabbitmq rabbitmqctl change_password "$user" "$pass" >/dev/null
  else
    su-exec rabbitmq rabbitmqctl add_user "$user" "$pass" >/dev/null
  fi
  su-exec rabbitmq rabbitmqctl set_user_tags "$user" administrator >/dev/null
  su-exec rabbitmq rabbitmqctl set_permissions -p / "$user" ".*" ".*" ".*" >/dev/null
) &
exec docker-entrypoint.sh rabbitmq-server "$@"
