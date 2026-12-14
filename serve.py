#!/usr/bin/env python3
"""Static file server for the Unity WebGL build.

Unity gzip-compresses build files (.wasm.gz, .data.gz, .framework.js.gz).
Browsers only decompress them when the server sends
`Content-Encoding: gzip` — this server adds that header automatically.

Usage:
    python serve.py [port]      # default port 8000, serves ./Build/WebGL
"""

import http.server
import os
import sys

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "Build", "WebGL")
PORT = int(sys.argv[1]) if len(sys.argv) > 1 else 8000


class GzipAwareHandler(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=ROOT, **kwargs)

    def end_headers(self):
        # Tell the browser to transparently decompress .gz payloads.
        if self.path.endswith(".gz"):
            self.send_header("Content-Encoding", "gzip")
            self.send_header("Content-Type", "application/octet-stream")
        super().end_headers()

    def log_message(self, fmt, *args):
        pass  # Quiet logs.


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    print(f"Serving {ROOT} at http://localhost:{PORT}")
    http.server.ThreadingHTTPServer(("", PORT), GzipAwareHandler).serve_forever()
