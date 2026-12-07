"""Copy and SHA-256 verify local Touchline data before an upgrade. Never delete originals."""
import argparse
from datetime import datetime, timezone
import hashlib
import json
from pathlib import Path
import shutil


def backup_data(destination, sources):
    destination = Path(destination).resolve()
    destination.mkdir(parents=True, exist_ok=False)
    manifest = {'created_at': datetime.now(timezone.utc).isoformat(), 'sources': {}, 'files': []}
    for name, source in sources.items():
        source = Path(source).resolve()
        if not source.is_dir():
            continue
        if destination.is_relative_to(source):
            raise ValueError('El respaldo debe estar fuera de la carpeta de datos.')
        manifest['sources'][name] = str(source)
        target = destination / name
        shutil.copytree(source, target, symlinks=True)
        for original in source.rglob('*'):
            if not original.is_file():
                continue
            relative = original.relative_to(source)
            with original.open('rb') as stream:
                digest = hashlib.file_digest(stream, 'sha256').hexdigest()
            with (target/relative).open('rb') as stream:
                copied = hashlib.file_digest(stream, 'sha256').hexdigest()
            if digest != copied:
                raise ValueError('El archivo cambió durante el respaldo: '+str(relative))
            manifest['files'].append({'source': name, 'relative': relative.as_posix(),
                                      'size': original.stat().st_size, 'sha256': digest})
        print(name+': respaldo verificado.', flush=True)
    (destination/'manifest.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding='utf-8')
    return manifest


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--include-project', action='store_true')
    args = parser.parse_args()
    sources = {'appdata': Path.home()/'AppData/Local/Touchline/data'}
    if args.include_project:
        sources['proyecto'] = Path(__file__).resolve().parents[1]/'data'
    result = backup_data(args.output, sources)
    print(json.dumps({'backup': str(args.output.resolve()), 'verified_files': len(result['files'])}))
