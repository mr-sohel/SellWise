#!/usr/bin/env python3
"""Check that SellWise (and optionally its SQL Server port) is reachable.

Stdlib only — no dependencies, so it runs anywhere Python 3.9+ does:

    python scripts/health_check.py                        # app on http://localhost:5000
    python scripts/health_check.py --base-url https://shop.example.com
    python scripts/health_check.py --sql-host localhost --sql-port 1433

Exit code 0 = healthy, 1 = something is unreachable. Useful after
./scripts/start.sh / start.ps1, and as a smoke check in deployment pipelines.
Unauthenticated requests to the app redirect to the login page; a 200 after
redirects (or any 2xx/3xx) counts as healthy.
"""

import argparse
import socket
import sys
import urllib.error
import urllib.request


def check_http(url: str, timeout: float) -> bool:
    request = urllib.request.Request(url, headers={"User-Agent": "sellwise-health-check/1.0"})
    try:
        with urllib.request.urlopen(request, timeout=timeout) as response:
            status = response.status
    except urllib.error.HTTPError as exc:  # server responded, just not with 2xx/3xx
        print(f"[FAIL] {url} -> HTTP {exc.code}")
        return False
    except (urllib.error.URLError, TimeoutError, OSError) as exc:
        print(f"[FAIL] {url} -> {exc}")
        return False

    healthy = 200 <= status < 400
    print(f"[{'OK' if healthy else 'FAIL'}] {url} -> HTTP {status}")
    return healthy


def check_tcp(host: str, port: int, timeout: float) -> bool:
    try:
        with socket.create_connection((host, port), timeout=timeout):
            print(f"[OK] {host}:{port} accepts connections")
            return True
    except OSError as exc:
        print(f"[FAIL] {host}:{port} -> {exc}")
        return False


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--base-url", default="http://localhost:5000", help="app base URL (default: %(default)s)")
    parser.add_argument("--path", default="/", help="path to request under the base URL (default: %(default)s)")
    parser.add_argument("--timeout", type=float, default=5.0, help="seconds per check (default: %(default)s)")
    parser.add_argument("--sql-host", help="also TCP-check this SQL Server host (e.g. localhost)")
    parser.add_argument("--sql-port", type=int, default=1433, help="SQL Server port (default: %(default)s)")
    args = parser.parse_args()

    healthy = check_http(args.base_url.rstrip("/") + args.path, args.timeout)
    if args.sql_host:
        healthy = check_tcp(args.sql_host, args.sql_port, args.timeout) and healthy
    return 0 if healthy else 1


if __name__ == "__main__":
    sys.exit(main())
