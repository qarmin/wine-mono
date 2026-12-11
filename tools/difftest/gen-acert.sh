#!/usr/bin/env bash
# Regenerates tests/acert.cs from tests/acert.cs.in: creates a CA chain, RSA and EC leaf certificates and PFX/PEM/P7B variants with openssl in tmp/certgen and embeds them as base64.
set -euo pipefail
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"; ROOT="$HERE/../.."
W="$ROOT/tmp/certgen"; mkdir -p "$W"; cd "$W"
if [ ! -f leaf_modern.pfx ]; then
openssl req -x509 -newkey rsa:2048 -nodes -keyout ca.key -out ca.pem -subj "/CN=Test Root CA/O=difftest" -days 3650 -addext "basicConstraints=critical,CA:TRUE" -addext "keyUsage=critical,keyCertSign,cRLSign" 2>/dev/null
openssl req -newkey rsa:2048 -nodes -keyout int.key -out int.csr -subj "/CN=Test Intermediate/O=difftest" 2>/dev/null
printf "basicConstraints=critical,CA:TRUE,pathlen:0\nkeyUsage=critical,keyCertSign,cRLSign\n" > int.ext
openssl x509 -req -in int.csr -CA ca.pem -CAkey ca.key -CAcreateserial -out int.pem -days 3000 -extfile int.ext 2>/dev/null
openssl req -newkey rsa:2048 -nodes -keyout leaf.key -out leaf.csr -subj "/CN=leaf.example.test/O=difftest/C=PL" 2>/dev/null
printf "basicConstraints=CA:FALSE\nkeyUsage=digitalSignature,keyEncipherment\nextendedKeyUsage=serverAuth,clientAuth,codeSigning\nsubjectAltName=DNS:leaf.example.test,DNS:*.example.test,IP:127.0.0.1,email:a@b.test\n" > leaf.ext
openssl x509 -req -in leaf.csr -CA int.pem -CAkey int.key -CAcreateserial -out leaf.pem -days 2000 -extfile leaf.ext 2>/dev/null
openssl ecparam -name prime256v1 -genkey -noout -out ec.key
openssl req -new -key ec.key -out ec.csr -subj "/CN=ec.example.test" 2>/dev/null
openssl x509 -req -in ec.csr -CA int.pem -CAkey int.key -CAcreateserial -out ec.pem -days 2000 2>/dev/null
cat int.pem ca.pem > chain.pem
openssl pkcs12 -export -inkey leaf.key -in leaf.pem -certfile chain.pem -out leaf_modern.pfx -passout pass:secret
openssl pkcs12 -export -legacy -inkey leaf.key -in leaf.pem -certfile chain.pem -out leaf_legacy.pfx -passout pass:secret
openssl pkcs12 -export -legacy -inkey leaf.key -in leaf.pem -out leaf_nopass.pfx -passout pass:
openssl pkcs12 -export -inkey ec.key -in ec.pem -out ec_modern.pfx -passout pass:secret
openssl pkcs12 -export -legacy -inkey ec.key -in ec.pem -out ec_legacy.pfx -passout pass:secret
openssl pkcs12 -export -nokeys -in leaf.pem -out leaf_nokey.pfx -passout pass:secret
openssl pkcs12 -export -keypbe AES-256-CBC -certpbe AES-256-CBC -macalg SHA1 -inkey leaf.key -in leaf.pem -out leaf_aes_sha1.pfx -passout pass:secret
openssl crl2pkcs7 -nocrl -certfile chain.pem -certfile leaf.pem -outform der -out chain.p7b
for n in leaf int ca ec; do openssl x509 -in $n.pem -outform der -out ${n}_der.bin; done
fi
{
  echo "    static P() {"
  for f in leaf_modern.pfx leaf_legacy.pfx leaf_nopass.pfx ec_modern.pfx ec_legacy.pfx leaf_nokey.pfx leaf_aes_sha1.pfx chain.p7b leaf_der.bin int_der.bin ca_der.bin ec_der.bin leaf.pem chain.pem; do
    case $f in chain.p7b) k=chain_p7b;; leaf.pem) k=leaf_pem;; chain.pem) k=chain_pem;; *) k="${f%.*}";; esac
    echo "        D[\"$k\"] = \"$(base64 -w0 "$f")\";"
  done
  echo "    }"
} > data.txt
python3 - "$HERE" "$W" <<'P'
import sys
h, w = sys.argv[1], sys.argv[2]
s = open(h + "/tests/acert.cs.in").read().replace("//DATA//", open(w + "/data.txt").read())
open(h + "/tests/acert.cs", "w").write(s)
P
