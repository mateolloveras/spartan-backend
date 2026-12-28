#!/usr/bin/env bash
# Crea un usuario de prueba por rol. Se ejecuta dentro del contenedor y se puede repetir.
# docker compose exec keycloak bash /opt/keycloak/seed/seed-users.sh
set -euo pipefail

: "${KEYCLOAK_SEED_CLIENT_PASSWORD:?Definí KEYCLOAK_SEED_CLIENT_PASSWORD en .env}"
: "${KEYCLOAK_SEED_EMPLOYEE_PASSWORD:?Definí KEYCLOAK_SEED_EMPLOYEE_PASSWORD en .env}"
: "${KEYCLOAK_SEED_ADMIN_PASSWORD:?Definí KEYCLOAK_SEED_ADMIN_PASSWORD en .env}"

REALM=spartan-gym
CONFIG=/tmp/kcadm.config
trap 'rm -f "$CONFIG"' EXIT

kcadm() {
  /opt/keycloak/bin/kcadm.sh "$@" --config "$CONFIG"
}

kcadm config credentials --server http://localhost:8080 --realm master \
  --user "$KC_BOOTSTRAP_ADMIN_USERNAME" --password "$KC_BOOTSTRAP_ADMIN_PASSWORD"

seed_user() {
  local role=$1 password=$2 first_name=$3
  local email="$role@spartan-gym.test"

  if [ -z "$(kcadm get users -r "$REALM" -q "username=$email" -q exact=true --fields id --format csv --noquotes)" ]; then
    kcadm create users -r "$REALM" -s "username=$email" -s "email=$email" -s emailVerified=true \
      -s enabled=true -s "firstName=$first_name" -s lastName=Prueba
  fi

  kcadm set-password -r "$REALM" --username "$email" --new-password "$password"
  kcadm add-roles -r "$REALM" --uusername "$email" --rolename "$role"
  echo "Usuario $email listo con el rol $role."
}

seed_user client "$KEYCLOAK_SEED_CLIENT_PASSWORD" Cliente
seed_user employee "$KEYCLOAK_SEED_EMPLOYEE_PASSWORD" Empleado
seed_user admin "$KEYCLOAK_SEED_ADMIN_PASSWORD" Administrador
