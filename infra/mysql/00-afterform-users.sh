#!/bin/sh
set -eu

read_secret() {
    secret=$(cat "$1")
    case "$secret" in
        *[!0-9a-f]*) echo "Database bootstrap requires lowercase hexadecimal secrets." >&2; return 1 ;;
    esac
    if [ "${#secret}" -ne 64 ]; then
        echo "Database bootstrap requires 32-byte generated secrets." >&2
        return 1
    fi
    printf '%s' "$secret"
}

migration_password=$(read_secret /run/secrets/migration_password)
app_password=$(read_secret /run/secrets/app_password)
root_password=$(read_secret /run/secrets/root_password)
if [ "$migration_password" = "$app_password" ] || [ "$root_password" = "$migration_password" ] || [ "$root_password" = "$app_password" ]; then
    echo "Database principals require separate credentials." >&2
    exit 1
fi

MYSQL_PWD="$root_password" mysql --protocol=socket --user=root --batch <<SQL
CREATE USER 'af_migrate'@'%' IDENTIFIED BY '$migration_password';
CREATE USER 'af_app'@'%' IDENTIFIED BY '$app_password';
GRANT SELECT, INSERT, UPDATE, DELETE, CREATE, ALTER, DROP, INDEX, REFERENCES ON afterform.* TO 'af_migrate'@'%';
GRANT SELECT, INSERT, UPDATE, DELETE ON afterform.* TO 'af_app'@'%';
SQL
