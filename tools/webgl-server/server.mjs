#!/usr/bin/env node
/**
 * TEZOS ARENA — Zero-Dependency Local WebGL Preview Server & Budget Auditor
 *
 * Mirrors Cloudflare Pages behavior for Unity 6 WebGL builds:
 *   - Serves .br (Brotli) and .gz (Gzip) assets with exact Content-Encoding & MIME types
 *   - Audits Cloudflare Pages' 25 MiB per-file limit (warns > 20 MiB, flags > 25 MiB)
 *   - Falls back to a built-in WebGL 2.0 + W3C Gamepad API diagnostics page before first Unity export
 *   - Exposes /__selftest/hello.wasm.br to verify real browser Brotli + WebAssembly.instantiateStreaming
 *
 * Usage:
 *   node tools/webgl-server/server.mjs
 *   node tools/webgl-server/server.mjs --dir unity/Builds/WebGL --port 8080
 *   node tools/webgl-server/server.mjs --dir unity/Builds/WebGL --check-only
 */

import http from "node:http";
import fs from "node:fs";
import path from "node:path";
import zlib from "node:zlib";
import { fileURLToPath } from "node:url";

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const REPO_ROOT = path.resolve(__dirname, "..", "..");
const DEFAULT_UNITY_BUILD_DIR = path.join(REPO_ROOT, "unity", "Builds", "WebGL");
const SMOKE_TEST_DIR = path.join(__dirname, "smoke-test");

const CF_HARD_LIMIT_BYTES = 25 * 1024 * 1024; // 25 MiB Cloudflare Pages per-file limit
const CF_WARN_LIMIT_BYTES = 20 * 1024 * 1024; // 20 MiB early warning threshold

// Minimal valid WebAssembly module (magic + version 1) compressed with Brotli for streaming self-test
const MINIMAL_WASM = Buffer.from([0x00, 0x61, 0x73, 0x6d, 0x01, 0x00, 0x00, 0x00]);
const MINIMAL_WASM_BR = zlib.brotliCompressSync(MINIMAL_WASM);

const MIME_BY_EXT = {
  ".html": "text/html; charset=utf-8",
  ".htm": "text/html; charset=utf-8",
  ".js": "application/javascript; charset=utf-8",
  ".mjs": "application/javascript; charset=utf-8",
  ".css": "text/css; charset=utf-8",
  ".json": "application/json; charset=utf-8",
  ".wasm": "application/wasm",
  ".data": "application/octet-stream",
  ".unityweb": "application/octet-stream",
  ".png": "image/png",
  ".jpg": "image/jpeg",
  ".jpeg": "image/jpeg",
  ".webp": "image/webp",
  ".svg": "image/svg+xml",
  ".ico": "image/x-icon",
  ".txt": "text/plain; charset=utf-8",
  ".ogg": "audio/ogg",
  ".mp3": "audio/mpeg",
  ".wav": "audio/wav",
};

function parseArgs(argv) {
  const opts = {
    dir: null,
    port: 8080,
    host: "127.0.0.1",
    checkOnly: false,
  };
  for (let i = 0; i < argv.length; i++) {
    const arg = argv[i];
    if ((arg === "--dir" || arg === "-d") && i + 1 < argv.length) {
      opts.dir = path.resolve(argv[++i]);
    } else if ((arg === "--port" || arg === "-p") && i + 1 < argv.length) {
      opts.port = Number.parseInt(argv[++i], 10);
    } else if (arg === "--host" && i + 1 < argv.length) {
      opts.host = argv[++i];
    } else if (arg === "--check-only") {
      opts.checkOnly = true;
    } else if (arg === "--help" || arg === "-h") {
      console.log(
        "TEZOS ARENA Local WebGL Server\n" +
          "  --dir <path>    Directory to serve (default: unity/Builds/WebGL, fallback: smoke-test)\n" +
          "  --port <num>    Port to bind (default: 8080)\n" +
          "  --host <addr>   Host to bind (default: 127.0.0.1)\n" +
          "  --check-only    Run Cloudflare Pages 25 MiB file-size audit and exit\n"
      );
      process.exit(0);
    }
  }
  return opts;
}

function formatMiB(bytes) {
  return `${(bytes / (1024 * 1024)).toFixed(2)} MiB`;
}

export function resolveHeadersForFile(filePath) {
  const lower = filePath.toLowerCase();
  let encoding = null;
  let innerPath = lower;

  if (lower.endsWith(".br")) {
    encoding = "br";
    innerPath = lower.slice(0, -3);
  } else if (lower.endsWith(".gz")) {
    encoding = "gzip";
    innerPath = lower.slice(0, -3);
  }

  const ext = path.extname(innerPath);
  const contentType = MIME_BY_EXT[ext] || "application/octet-stream";

  const headers = {
    "Content-Type": contentType,
    "Cache-Control": "no-store",
    "X-Content-Type-Options": "nosniff",
  };
  if (encoding) {
    headers["Content-Encoding"] = encoding;
  }
  return headers;
}

export function auditDirectorySizes(rootDir) {
  const files = [];
  const warnings = [];
  const violations = [];
  let totalBytes = 0;

  function walk(dir) {
    if (!fs.existsSync(dir)) return;
    for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
      const full = path.join(dir, entry.name);
      if (entry.isDirectory()) {
        walk(full);
      } else if (entry.isFile()) {
        const st = fs.statSync(full);
        const rel = path.relative(rootDir, full).replaceAll("\\", "/");
        totalBytes += st.size;
        const info = { path: rel, bytes: st.size };
        files.push(info);
        if (st.size > CF_HARD_LIMIT_BYTES) {
          violations.push(info);
        } else if (st.size > CF_WARN_LIMIT_BYTES) {
          warnings.push(info);
        }
      }
    }
  }

  walk(rootDir);
  files.sort((a, b) => b.bytes - a.bytes);

  return {
    fileCount: files.length,
    totalBytes,
    largestFile: files[0] || null,
    warnings,
    violations,
  };
}

function hasIndexHtml(dir) {
  return fs.existsSync(path.join(dir, "index.html"));
}

export function createWebGLServer({ serveDir, mode }) {
  const resolvedRoot = path.resolve(serveDir);
  const audit = auditDirectorySizes(resolvedRoot);

  const server = http.createServer((req, res) => {
    const rawUrl = req.url || "/";
    const rawPath = rawUrl.split("?")[0];
    let decodedRawPath;
    try {
      decodedRawPath = decodeURIComponent(rawPath);
    } catch {
      res.writeHead(400, { "Content-Type": "text/plain; charset=utf-8" });
      res.end("400 Bad Request");
      return;
    }

    if (
      decodedRawPath.includes("\0") ||
      decodedRawPath.includes("\\") ||
      decodedRawPath.split("/").includes("..")
    ) {
      res.writeHead(403, { "Content-Type": "text/plain; charset=utf-8" });
      res.end("403 Forbidden");
      return;
    }

    const reqUrl = new URL(rawUrl, "http://localhost");
    const pathname = decodeURIComponent(reqUrl.pathname);

    if (pathname === "/__health") {
      const body = JSON.stringify({
        ok: true,
        mode,
        serveDir: resolvedRoot,
        audit,
      });
      res.writeHead(200, {
        "Content-Type": "application/json; charset=utf-8",
        "Cache-Control": "no-store",
      });
      res.end(body);
      return;
    }

    if (pathname === "/__selftest/hello.wasm.br") {
      res.writeHead(200, {
        "Content-Type": "application/wasm",
        "Content-Encoding": "br",
        "Cache-Control": "no-store",
        "Content-Length": String(MINIMAL_WASM_BR.length),
      });
      res.end(MINIMAL_WASM_BR);
      return;
    }

    const relPath = pathname === "/" ? "index.html" : pathname.replace(/^\/+/, "");
    const targetPath = path.resolve(resolvedRoot, relPath);

    // Prevent directory traversal outside serveDir
    const relCheck = path.relative(resolvedRoot, targetPath);
    if (relCheck.startsWith("..") || path.isAbsolute(relCheck)) {
      res.writeHead(403, { "Content-Type": "text/plain; charset=utf-8" });
      res.end("403 Forbidden");
      return;
    }

    let finalPath = targetPath;
    if (fs.existsSync(finalPath) && fs.statSync(finalPath).isDirectory()) {
      finalPath = path.join(finalPath, "index.html");
    }

    if (!fs.existsSync(finalPath) || !fs.statSync(finalPath).isFile()) {
      res.writeHead(404, { "Content-Type": "text/plain; charset=utf-8" });
      res.end(`404 Not Found: ${pathname}`);
      return;
    }

    const headers = resolveHeadersForFile(finalPath);
    const stat = fs.statSync(finalPath);
    headers["Content-Length"] = String(stat.size);

    res.writeHead(200, headers);
    if (req.method === "HEAD") {
      res.end();
      return;
    }
    fs.createReadStream(finalPath).pipe(res);
  });

  return { server, audit };
}

function main() {
  const opts = parseArgs(process.argv.slice(2));

  let serveDir;
  let mode;

  if (opts.dir) {
    serveDir = opts.dir;
    mode = "custom-build";
    if (!fs.existsSync(serveDir)) {
      console.error(`[ERROR] Directory does not exist: ${serveDir}`);
      process.exit(1);
    }
  } else if (hasIndexHtml(DEFAULT_UNITY_BUILD_DIR)) {
    serveDir = DEFAULT_UNITY_BUILD_DIR;
    mode = "unity-webgl";
  } else {
    serveDir = SMOKE_TEST_DIR;
    mode = "smoke-test";
  }

  const audit = auditDirectorySizes(serveDir);

  console.log("================================================================");
  console.log("  TEZOS ARENA — Local WebGL & Cloudflare Budget Preview Server");
  console.log("================================================================");
  console.log(`  Mode      : ${mode}`);
  console.log(`  Directory : ${serveDir}`);
  console.log(`  Files     : ${audit.fileCount} (${formatMiB(audit.totalBytes)} total)`);
  if (audit.largestFile) {
    console.log(
      `  Largest   : ${audit.largestFile.path} (${formatMiB(audit.largestFile.bytes)} / 25.00 MiB CF limit)`
    );
  }

  for (const w of audit.warnings) {
    console.warn(`  [WARN] Approaching 25 MiB limit (>20 MiB): ${w.path} (${formatMiB(w.bytes)})`);
  }
  for (const v of audit.violations) {
    console.error(`  [FAIL] EXCEEDS 25 MiB Cloudflare Pages limit: ${v.path} (${formatMiB(v.bytes)})`);
  }

  if (opts.checkOnly) {
    process.exit(audit.violations.length > 0 ? 1 : 0);
  }

  if (mode === "smoke-test") {
    console.log("  Note      : No Unity build in unity/Builds/WebGL yet — serving Milestone 1 browser/gamepad diagnostics.");
  }

  const { server } = createWebGLServer({ serveDir, mode });
  server.listen(opts.port, opts.host, () => {
    const addr = server.address();
    console.log(`  URL       : http://${opts.host}:${addr.port}/`);
    console.log("  Test in   : Google Chrome & Mozilla Firefox (press a controller button to unlock Gamepad API)");
    console.log("================================================================");
  });
}

if (process.argv[1] && path.resolve(process.argv[1]) === __filename) {
  main();
}
