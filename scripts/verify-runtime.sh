#!/usr/bin/env bash
# Runtime smoke verification for SellWise. Launches the real app against the
# local SQL Server from appsettings.Development.json and drives HTTP routes.
set -u

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT" || exit 1

PORT="${PORT:-5099}"
BASE="http://localhost:${PORT}"
ARTIFACTS="$ROOT/.verify"
OUT="$ARTIFACTS/output.txt"
LOG="$ARTIFACTS/app.log"
COOKIES="$ARTIFACTS/cookies.txt"
PAGE="/tmp/sellwise-verify-page.html"
mkdir -p "$ARTIFACTS"
rm -f "$OUT" "$LOG" "$COOKIES" "$PAGE"

pass=0
fail=0
check() {
  local name="$1" ok="$2" detail="${3:-}"
  if [ "$ok" = "1" ]; then
    echo "PASS  $name${detail:+ — $detail}" | tee -a "$OUT"
    pass=$((pass + 1))
  else
    echo "FAIL  $name${detail:+ — $detail}" | tee -a "$OUT"
    fail=$((fail + 1))
  fi
}

echo "SellWise runtime verification" | tee -a "$OUT"
echo "Base URL: $BASE" | tee -a "$OUT"
echo "Started: $(date -u +%Y-%m-%dT%H:%M:%SZ)" | tee -a "$OUT"
echo | tee -a "$OUT"

ASPNETCORE_ENVIRONMENT=Development dotnet run --project SellWise.Web --no-launch-profile --urls "$BASE" >"$LOG" 2>&1 &
APP_PID=$!
cleanup() {
  kill "$APP_PID" 2>/dev/null || true
  wait "$APP_PID" 2>/dev/null || true
}
trap cleanup EXIT

# Wait for the login page. The app may need a few seconds after --seed created the DB.
code="000"
for _ in $(seq 1 90); do
  code=$(curl -s -o /dev/null -w "%{http_code}" --max-time 2 "$BASE/Auth/Login" 2>/dev/null || true)
  [ "$code" = "200" ] && break
  sleep 1
done
check "app starts and serves GET /Auth/Login" "$([ "$code" = "200" ] && echo 1 || echo 0)" "HTTP $code"

if [ "$code" != "200" ]; then
  echo | tee -a "$OUT"
  echo "App log tail:" | tee -a "$OUT"
  tail -60 "$LOG" | tee -a "$OUT"
  exit 1
fi

# Unauthenticated access must redirect to login.
unauth_code=$(curl -s -o /dev/null -w "%{http_code}" "$BASE/Dashboard")
unauth_location=$(curl -s -o /dev/null -D - "$BASE/Dashboard" | tr -d '\r' | awk 'tolower($1)=="location:"{print $2}')
check "unauthenticated GET /Dashboard redirects" "$([ "$unauth_code" = "302" ] && echo 1 || echo 0)" "HTTP $unauth_code -> ${unauth_location:-no Location}"

# Log in through the real form and anti-forgery token.
login_html=$(curl -s -c "$COOKIES" "$BASE/Auth/Login")
token=$(printf '%s' "$login_html" | grep '__RequestVerificationToken' | head -1 | sed -E 's/.*value="([^"]+)".*/\1/')
check "login page contains anti-forgery token" "$([ -n "$token" ] && echo 1 || echo 0)" "${token:+token length ${#token}}"

login_code=$(curl -s -o /dev/null -w "%{http_code}" \
  -b "$COOKIES" -c "$COOKIES" \
  --data-urlencode "Email=admin@sellwise.com" \
  --data-urlencode "Password=Admin123!" \
  --data-urlencode "__RequestVerificationToken=$token" \
  "$BASE/Auth/Login")
check "POST /Auth/Login with demo account" "$([ "$login_code" = "302" ] && echo 1 || echo 0)" "HTTP $login_code"

# Authenticated pages: status + a content marker unique enough for a smoke check.
get_page() {
  local path="$1" expect_code="$2" marker="$3" name="$4"
  local http body
  body=$(curl -s -w "\n__HTTP__%{http_code}" -b "$COOKIES" "$BASE$path")
  http=$(printf '%s' "$body" | sed -n 's/.*__HTTP__//p')
  printf '%s' "$body" | sed 's/__HTTP__[0-9]*$//' > "$PAGE"
  local ok=1
  [ "$http" = "$expect_code" ] || ok=0
  if [ -n "$marker" ] && ! grep -qi "$marker" "$PAGE"; then ok=0; fi
  check "GET $path" "$ok" "HTTP $http${marker:+, marker '$marker'}"
}

get_page "/Dashboard" "200" "revenue" "owner dashboard"
get_page "/Product" "200" "stock" "product list"
get_page "/Product/Create" "200" "cost price" "product create form"
get_page "/Order" "200" "orders" "order list"
get_page "/Order/Create" "200" "ALL_PRODUCTS" "POS order form with product JSON"
get_page "/Customer" "200" "customers" "customer list"
get_page "/Alert" "200" "alerts" "alerts page"
get_page "/Report" "200" "report" "reports page"
get_page "/Report/Profit" "200" "gross margin" "profit report"

csv_code=$(curl -s -o "$PAGE" -w "%{http_code}" -b "$COOKIES" \
  -D "$ARTIFACTS/csv-headers.txt" "$BASE/Report/ExportProfitCsv?days=30")
csv_type=$(grep -i '^content-type:' "$ARTIFACTS/csv-headers.txt" | tr -d '\r' | cut -d' ' -f2)
csv_ok=1
[ "$csv_code" = "200" ] || csv_ok=0
printf '%s' "$csv_type" | grep -qi 'text/csv' || csv_ok=0
grep -q 'Product,Units Sold,Revenue' "$PAGE" || csv_ok=0
check "GET /Report/ExportProfitCsv" "$csv_ok" "HTTP $csv_code, type ${csv_type:-none}"
get_page "/Settings" "200" "profile" "settings page"
get_page "/Settings/Staff" "200" "staff" "staff page"

# Product edit form exercises GetProductForEditQuery via a real product id.
product_id=$(curl -s -b "$COOKIES" "$BASE/Order/Create" \
  | grep -o '"id":"[0-9a-fA-F-]\{36\}"' | head -1 | sed -E 's/.*"id":"([^"]+)"/\1/')
if [ -n "$product_id" ]; then
  get_page "/Product/Edit/$product_id" "200" "selling price" "product edit form"
  get_page "/Product/StockHistory/$product_id" "200" "ledger balance" "product stock history"
else
  check "extract a product id from the POS form" "0" "no product id found"
fi

# A missing order id should not expose data and should redirect.
missing_order=$(curl -s -o /dev/null -w "%{http_code}" -b "$COOKIES" "$BASE/Order/Details/00000000-0000-0000-0000-000000000000")
check "GET /Order/Details with unknown id redirects" "$([ "$missing_order" = "302" ] && echo 1 || echo 0)" "HTTP $missing_order"

echo | tee -a "$OUT"
echo "Summary: $pass passed, $fail failed" | tee -a "$OUT"
echo "Finished: $(date -u +%Y-%m-%dT%H:%M:%SZ)" | tee -a "$OUT"

[ "$fail" -eq 0 ]
