"""Fetch, verify and stage the basic offline translation engine (Bergamot, MPL-2.0).

The engine is the @browsermt/bergamot-translator WebAssembly build; the models are Firefox's
English/Chinese translation models. Every file is pinned by SHA-256.

  python tools/fetch_translation_assets.py --stage <app data folder>
      copies the engine and the bundled English-to-Chinese model into <data>/translation
  python tools/fetch_translation_assets.py --release-assets <folder>
      writes the gzip files that the app downloads on demand (GitHub release translation-models-v1)
"""
import argparse
import gzip
import hashlib
import os
import shutil
import sys
import urllib.request
from pathlib import Path

ENGINE_BASE = 'https://cdn.jsdelivr.net/npm/@browsermt/bergamot-translator@0.4.9/worker/'
MODEL_BASE = 'https://firefox-settings-attachments.cdn.mozilla.net/main-workspace/translations-models/'

ENGINE = {
    'translator-worker.js': '90257af9ee0758983501bdce77ca7ec168cd7360d4689298c20a81b0251d6b62',
    'bergamot-translator-worker.js': '748b2418418a2ffc6e70721aeb10098d8e6fb589ea156b91f4ae8bc3490d8f7a',
    'bergamot-translator-worker.wasm': '95a2b58dd6773bf1b3f345d71f9149928b9f75f4ec9c9064c0b3e42c298671b2',
}

# Kept in step with src/Services/OfflineTranslation.cs (OfflineModels).
MODELS = {
    'enzh': {  # Firefox en -> zh-Hans 2.2
        'model.bin': ('a7ff7d5e-e67e-406c-a34b-a7edea35b10e.bin', 43849787, '4e5accc141373565ddc8fa1565bceaa8d0c3482a82cab8131c719ebcc6c2157c'),
        'lex.bin': ('da8fccc0-31df-4665-9703-96d36606e019.bin', 6506248, '4a5e5827788060f1d718a8132b69440929387514a045796e9b77f935db68c055'),
        'srcvocab.spm': ('ea98c52c-58dc-45d5-af23-38f2b029d020.spm', 806952, 'bd9b65504acc6d9726dd281f7defc2adb7c2c22d0688fe2f84697de25197c8c5'),
        'trgvocab.spm': ('bddbda68-d4d2-4317-a0a1-119caa47525e.spm', 772004, 'aded6993c36e440284d11cec3f6b8aef9c0e43188a772d80be342a713adf223d'),
    },
    'zhen': {  # Firefox zh-Hans -> en 2.0
        'model.bin': ('052699bf-6f88-4c74-bb14-e49a943b4f59.bin', 59504955, '3535442962ec8f4a553cc19b206befcac689ee9cddaea44fa91e21527fc30ac2'),
        'lex.bin': ('645c720c-6920-470d-9bb7-3f9a6b0a9cae.bin', 9220016, 'cdcad3592dc2bc4676c34c4d37203f7649ee989195cf083cbb60f1ea011f976b'),
        'vocab.spm': ('88a4925d-ff4a-4c76-8813-95e2ac600b14.spm', 1359697, 'dff594318ab7d8b7b60b844ab98ebe6b932ae8045fab15235404c787715965b3'),
    },
}
BUNDLED_MODELS = ['enzh']
REPO = Path(__file__).resolve().parent.parent


def sha256(path):
    digest = hashlib.sha256()
    with open(path, 'rb') as handle:
        for block in iter(lambda: handle.read(1 << 20), b''):
            digest.update(block)
    return digest.hexdigest()


def fetch(url, target, expected):
    if target.exists() and sha256(target) == expected:
        return target
    target.parent.mkdir(parents=True, exist_ok=True)
    partial = target.with_suffix(target.suffix + '.partial')
    # Mozilla's attachment CDN refuses browser user agents, so identify as a build tool.
    request = urllib.request.Request(url, headers={'User-Agent': 'MemoLex-Build'})
    for attempt in range(3):
        try:
            with urllib.request.urlopen(request, timeout=60) as response, open(partial, 'wb') as output:
                shutil.copyfileobj(response, output, 1 << 20)
            break
        except OSError:
            if attempt == 2:
                raise
    actual = sha256(partial)
    if actual != expected:
        partial.unlink()
        raise SystemExit(f'Checksum mismatch for {url}: {actual}')
    os.replace(partial, target)
    return target


def cached_engine(cache):
    return {name: fetch(ENGINE_BASE + name, cache / 'engine' / name, digest) for name, digest in ENGINE.items()}


def cached_model(cache, model):
    return {name: fetch(MODEL_BASE + remote, cache / 'models' / model / name, digest)
            for name, (remote, _, digest) in MODELS[model].items()}


def stage(cache, data):
    target = data / 'translation'
    if target.exists():
        shutil.rmtree(target)
    engine = target / 'engine'
    engine.mkdir(parents=True)
    for name, path in cached_engine(cache).items():
        shutil.copyfile(path, engine / name)
    for name in ('host.html', 'host.js'):
        shutil.copyfile(REPO / 'src' / 'Assets' / 'Translation' / name, engine / name)
    for model in BUNDLED_MODELS:
        folder = target / 'models' / model
        folder.mkdir(parents=True)
        for name, path in cached_model(cache, model).items():
            shutil.copyfile(path, folder / name)
    shutil.copyfile(REPO / 'src' / 'Assets' / 'Translation' / 'NOTICE.txt', target / 'NOTICE.txt')
    shutil.copyfile(REPO / 'src' / 'Assets' / 'Translation' / 'MPL-2.0.txt', target / 'MPL-2.0.txt')
    print(f'Staged the offline translation engine in {target}')


def release_assets(cache, output):
    output.mkdir(parents=True, exist_ok=True)
    for model in MODELS:
        for name, path in cached_model(cache, model).items():
            asset = output / f'bergamot-{model}-{name}.gz'
            with open(path, 'rb') as source, gzip.GzipFile(asset, 'wb', 9, mtime=0) as packed:
                shutil.copyfileobj(source, packed, 1 << 20)
            print(f'{asset.name}  {asset.stat().st_size}')


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--cache', default=str(REPO / '.tools' / 'translation-assets'))
    parser.add_argument('--stage', help='app data folder that receives translation/')
    parser.add_argument('--release-assets', help='folder for the on-demand model downloads')
    args = parser.parse_args()
    cache = Path(args.cache)
    if not args.stage and not args.release_assets:
        parser.error('nothing to do')
    if args.stage:
        stage(cache, Path(args.stage))
    if args.release_assets:
        release_assets(cache, Path(args.release_assets))


if __name__ == '__main__':
    sys.exit(main())
