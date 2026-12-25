#!/usr/bin/env bash
# BrightPAS hosted service (0.87.0, ADR 0104): makes a Kubernetes overlay for ONE customer – own namespace, own database, own pods,
# own keys and own web address. Customers never share a database or a running copy of the app (strong separation).
#   deploy/hosting/new-customer.sh <customer-code> <web-address> <sql-server> [image-tag]
#   e.g. deploy/hosting/new-customer.sh nelson-eye brightpas.nelsoneye.co.nz sqlmi-nz-01.example.net,14330 0.87.0
# Then: fill in deploy/hosting/customers/<code>/secret.yaml (never commit it), and  kubectl apply -k deploy/hosting/customers/<code>
set -euo pipefail
code="${1:?customer code (letters, digits, -)}"; host="${2:?web address}"; sql="${3:?SQL Server address}"; tag="${4:-0.87.0}"
[[ "$code" =~ ^[a-z0-9][a-z0-9-]{1,30}$ ]] || { echo "Customer code: lower-case letters, digits and - (2-31 characters)." >&2; exit 2; }
here="$(cd "$(dirname "$0")" && pwd)"
dir="$here/customers/$code"
[ -e "$dir" ] && { echo "$dir already exists." >&2; exit 2; }
mkdir -p "$dir"
db="BrightPAS_$(echo "$code" | tr '-' '_')"
cat > "$dir/kustomization.yaml" <<EOF
apiVersion: kustomize.config.k8s.io/v1beta1
kind: Kustomization
namespace: bp-$code
resources:
  - namespace.yaml
  - ../../../kubernetes
images:
  - name: brightpas
    newName: registry.example.org/brightpas
    newTag: "$tag"
patches:
  - target: { kind: ConfigMap, name: brightpas-config }
    patch: |-
      - op: replace
        path: /data/Hosting__Customer
        value: "$code"
  - target: { kind: Ingress, name: brightpas }
    patch: |-
      - op: replace
        path: /spec/tls/0/hosts/0
        value: "$host"
      - op: replace
        path: /spec/rules/0/host
        value: "$host"
EOF
cat > "$dir/namespace.yaml" <<EOF
apiVersion: v1
kind: Namespace
metadata:
  name: bp-$code
  labels: { brightpas/customer: "$code", pod-security.kubernetes.io/enforce: restricted }
EOF
sed -e "s#sql.example.org,14330#$sql#g" -e "s#Database=BrightPAS;#Database=$db;#" -e "s#SQL_DATABASE: \"BrightPAS\"#SQL_DATABASE: \"$db\"#" \
    -e "s#customer-k8s-01#$code#" "$here/../kubernetes/secret.example.yaml" > "$dir/secret.yaml"
echo "Made $dir (namespace bp-$code, database $db, address https://$host)."
echo "Next: fill in $dir/secret.yaml, create the brightpas-dp-cert and brightpas-tls secrets in bp-$code, then kubectl apply -k $dir"
