// MemoLex basic offline engine host (Windows WebView2 and macOS WKWebView).
// Runs Bergamot (MPL-2.0, https://github.com/browsermt/bergamot-translator) in a worker and answers
// translation requests from the app. Every file is read from the app's own local folders.
'use strict';
(() => {
  const bridge = window.chrome && chrome.webview
    ? { post: message => chrome.webview.postMessage(message), listen: handler => chrome.webview.addEventListener('message', event => handler(event.data)) }
    : window.webkit && webkit.messageHandlers && webkit.messageHandlers.engine
      ? { post: message => webkit.messageHandlers.engine.postMessage(message), listen: handler => { window.__memolexReceive = handler; } }
      : null;
  if (!bridge) return;

  // The worker is built from a blob so it works the same on every web view: the glue script and the
  // WebAssembly binary are handed to it instead of being loaded relative to the worker's own address.
  const PRELUDE = `
var __glue = null, __wasm = null;
self.addEventListener('message', function (event) {
  if (event.data && event.data.__bootstrap) { __glue = event.data.glue; __wasm = event.data.wasm; event.stopImmediatePropagation(); }
});
(function () {
  var NativeURL = self.URL;
  var PatchedURL = function (url, base) {
    if (base !== undefined && String(base).indexOf('blob:') === 0) base = 'https://engine.invalid/';
    return base === undefined ? new NativeURL(url) : new NativeURL(url, base);
  };
  PatchedURL.prototype = NativeURL.prototype;
  PatchedURL.createObjectURL = NativeURL.createObjectURL.bind(NativeURL);
  PatchedURL.revokeObjectURL = NativeURL.revokeObjectURL.bind(NativeURL);
  self.URL = PatchedURL;
  self.importScripts = function () { (0, eval)(__glue); };
  var nativeFetch = self.fetch.bind(self);
  self.fetch = function (input, init) {
    if (String(input).indexOf('bergamot-translator-worker.wasm') >= 0)
      return Promise.resolve(new Response(__wasm, { headers: { 'Content-Type': 'application/wasm' } }));
    return nativeFetch(input, init);
  };
})();
`;
  let worker = null, serial = 0, ready = null;
  const pending = new Map();
  const models = new Map();

  function reset(reason) {
    if (worker) worker.terminate();
    worker = null; ready = null; models.clear();
    for (const { reject } of pending.values()) reject(new Error(reason));
    pending.clear();
  }

  function call(name, ...args) {
    return new Promise((accept, reject) => {
      const id = ++serial;
      pending.set(id, { accept, reject });
      worker.postMessage({ id, name, args });
    });
  }

  async function fetchFile(url, kind) {
    const response = await fetch(url, { credentials: 'omit' });
    if (!response.ok) throw new Error(url + ' ' + response.status);
    return kind === 'text' ? response.text() : response.arrayBuffer();
  }

  function start() {
    if (ready) return ready;
    ready = (async () => {
      const [script, glue, wasm] = await Promise.all([
        fetchFile('translator-worker.js', 'text'), fetchFile('bergamot-translator-worker.js', 'text'),
        fetchFile('bergamot-translator-worker.wasm', 'buffer')]);
      const source = URL.createObjectURL(new Blob([PRELUDE, script], { type: 'text/javascript' }));
      worker = new Worker(source);
      URL.revokeObjectURL(source);
      worker.addEventListener('message', ({ data: { id, result, error } }) => {
        const entry = pending.get(id);
        if (!entry) return;
        pending.delete(id);
        error !== undefined ? entry.reject(new Error(error.message || 'worker error')) : entry.accept(result);
      });
      worker.addEventListener('error', () => reset('engine stopped'));
      worker.postMessage({ __bootstrap: true, glue, wasm }, [wasm]);
      await call('initialize', { cacheSize: 0, useNativeIntGemm: false });
    })();
    ready.catch(error => reset(String(error)));
    return ready;
  }

  function loadModel(model) {
    if (models.has(model.id)) return models.get(model.id);
    const loading = (async () => {
      await start();
      const files = model.files, read = name => fetchFile(model.base + name, 'buffer');
      const vocabs = files.vocab ? [await read(files.vocab)] : [await read(files.srcvocab), await read(files.trgvocab)];
      const buffers = { model: await read(files.model), shortlist: await read(files.lex), vocabs };
      await call('loadTranslationModel', { from: model.id.slice(0, 2), to: model.id.slice(2) }, buffers);
    })();
    models.set(model.id, loading);
    loading.catch(() => models.delete(model.id));
    return loading;
  }

  async function translate(request) {
    await loadModel(request.model);
    const from = request.model.id.slice(0, 2), to = request.model.id.slice(2);
    const responses = await call('translate', { models: [{ from, to }], texts: request.texts.map(text => ({ text, html: false })) });
    return responses.map(item => item.target.text);
  }

  bridge.listen(async request => {
    if (typeof request === 'string') { try { request = JSON.parse(request); } catch { return; } }
    if (!request || typeof request.id !== 'number') return;
    try { bridge.post({ id: request.id, texts: await translate(request) }); }
    catch (error) { bridge.post({ id: request.id, error: String(error && error.message || error), fatal: !worker }); }
  });

  start().then(() => bridge.post({ ready: true }), error => bridge.post({ ready: false, error: String(error) }));
})();
