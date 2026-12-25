#!/usr/bin/env python3
"""Builds the VPM package of the committed state and adds it to the listing.

    python3 release.py <output folder> [listing of earlier versions, vpm.json]

Writes <name>-<version>.zip and vpm.json. Upload the zip to the GitHub release <version>, then commit vpm.json to the branch "vpm".
"""
import hashlib, json, os, subprocess, sys, zipfile
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
REPO = 'https://github.com/Ghroth-follower/contrejour'
LISTING = 'https://raw.githubusercontent.com/Ghroth-follower/contrejour/vpm/vpm.json'
out = os.path.abspath(sys.argv[1])
os.makedirs(out, exist_ok=True)

package = json.loads(subprocess.check_output(['git', '-C', ROOT, 'show', 'HEAD:package.json']))
name, version = package['name'], package['version']
file = f'{name}-{version}.zip'
subprocess.run(['git', '-C', ROOT, 'archive', '--format=zip', '-o', f'{out}/{file}', 'HEAD'], check=True)
names = zipfile.ZipFile(f'{out}/{file}').namelist()
assert 'package.json' in names and 'package.json.meta' in names
assert not any(n.startswith(('Tools~', '.git')) for n in names)

listing = {'name': 'Ghroth', 'id': 'com.ghroth.vpm', 'author': 'Ghroth-follower', 'url': LISTING, 'packages': {}}
if len(sys.argv) > 2: listing['packages'] = json.load(open(sys.argv[2], encoding='utf-8'))['packages']
versions = listing['packages'].setdefault(name, {'versions': {}})['versions']
assert version not in versions, f'{version} is already published, raise the version in package.json'
entry = {**package, 'url': f'{REPO}/releases/download/{version}/{file}', 'repo': LISTING,
    'zipSHA256': hashlib.sha256(open(f'{out}/{file}', 'rb').read()).hexdigest()}
listing['packages'][name]['versions'] = {version: entry, **versions}
with open(f'{out}/vpm.json', 'w', encoding='utf-8') as f: json.dump(listing, f, ensure_ascii=False, indent=2)

print(file, os.path.getsize(f'{out}/{file}'), entry['zipSHA256'])
