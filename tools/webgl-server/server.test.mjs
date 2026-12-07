import test from "node:test";
import assert from "node:assert/strict";
import http from "node:http";
import path from "node:path";
import zlib from "node:zlib";
import { fileURLToPath } from "node:url";
import {
  createWebGLServer,
  resolveHeadersForFile,
  auditDirectorySizes,
} from "./server.mjs";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const SMOKE_DIR = path.join(__dirname, "smoke-test");

function httpGetRaw(port, reqPath) {
  return new Promise((resolve, reject) => {
    const req = http.request(
      { host: "127.0.0.1", port, path: reqPath, method: "GET" },
      (res) => {
        const chunks = [];
        res.on("data", (c) => chunks.push(c));
        res.on("end", () =>
          resolve({
            status: res.statusCode,
            headers: res.headers,
            body: Buffer.concat(chunks),
          })
        );
      }
    );
    req.on("error", reject);
    req.end();
  });
}

test("resolveHeadersForFile maps Brotli & Gzip Unity WebGL MIME types accurately", () => {
  const wasmBr = resolveHeadersForFile("Build/TezosArena.wasm.br");
  assert.equal(wasmBr["Content-Type"], "application/wasm");
  assert.equal(wasmBr["Content-Encoding"], "br");

  const jsBr = resolveHeadersForFile("Build/TezosArena.framework.js.br");
  assert.equal(jsBr["Content-Type"], "application/javascript; charset=utf-8");
  assert.equal(jsBr["Content-Encoding"], "br");

  const dataBr = resolveHeadersForFile("Build/TezosArena.data.br");
  assert.equal(dataBr["Content-Type"], "application/octet-stream");
  assert.equal(dataBr["Content-Encoding"], "br");

  const wasmGz = resolveHeadersForFile("Build/TezosArena.wasm.gz");
  assert.equal(wasmGz["Content-Type"], "application/wasm");
  assert.equal(wasmGz["Content-Encoding"], "gzip");
});

test("auditDirectorySizes reports smoke-test directory with zero Cloudflare 25 MiB violations", () => {
  const audit = auditDirectorySizes(SMOKE_DIR);
  assert.ok(audit.fileCount >= 1);
  assert.equal(audit.violations.length, 0);
  assert.equal(audit.warnings.length, 0);
});

test("createWebGLServer serves index, health, Brotli WASM selftest, and blocks path traversal", async () => {
  const { server } = createWebGLServer({ serveDir: SMOKE_DIR, mode: "smoke-test" });
  await new Promise((resolve) => server.listen(0, "127.0.0.1", resolve));
  const { port } = server.address();

  try {
    const home = await httpGetRaw(port, "/");
    assert.equal(home.status, 200);
    assert.match(home.headers["content-type"], /text\/html/);
    assert.match(home.body.toString("utf8"), /TEZOS ARENA/);

    const health = await httpGetRaw(port, "/__health");
    assert.equal(health.status, 200);
    const healthJson = JSON.parse(health.body.toString("utf8"));
    assert.equal(healthJson.ok, true);
    assert.equal(healthJson.mode, "smoke-test");

    const wasm = await httpGetRaw(port, "/__selftest/hello.wasm.br");
    assert.equal(wasm.status, 200);
    assert.equal(wasm.headers["content-type"], "application/wasm");
    assert.equal(wasm.headers["content-encoding"], "br");
    const decoded = zlib.brotliDecompressSync(wasm.body);
    assert.deepEqual(
      Array.from(decoded),
      [0x00, 0x61, 0x73, 0x6d, 0x01, 0x00, 0x00, 0x00]
    );

    const traversal = await httpGetRaw(port, "/%2e%2e/server.mjs");
    assert.equal(traversal.status, 403);
  } finally {
    await new Promise((resolve) => server.close(resolve));
  }
});
