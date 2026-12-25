#!/usr/bin/env python3
"""Builds the VPM package of the committed state and adds it to the listing.

    python3 release.py <output folder> [listing of earlier versions, vpm.json]

Writes <name>-<version>.zip and vpm.json. Upload the zip to the GitHub release <version>, then commit vpm.json to the branch "vpm".
The listing also repeats lilxyzw's entries of the two required packages, so users only have to add one repository.
If the version is already in the listing, only those entries are refreshed.
"""
import hashlib, json, os, re, subprocess, sys, urllib.request, zipfile
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
REPO = 'https://github.com/Ghroth-follower/contrejour'
LISTING = 'https://raw.githubusercontent.com/Ghroth-follower/contrejour/vpm/vpm.json'
UPSTREAM = 'https://lilxyzw.github.io/vpm-repos/vpm.json'
out = os.path.abspath(sys.argv[1])
os.makedirs(out, exist_ok=True)

package = json.loads(subprocess.check_output(['git', '-C', ROOT, 'show', 'HEAD:package.json']))
name, version = package['name'], package['version']
file = f'{name}-{version}.zip'
listing = {'name': 'Ghroth', 'id': 'com.ghroth.vpm', 'author': 'Ghroth-follower', 'url': LISTING, 'packages': {}}
if len(sys.argv) > 2: listing['packages'] = json.load(open(sys.argv[2], encoding='utf-8'))['packages']
versions = listing['packages'].setdefault(name, {'versions': {}})['versions']

if version in versions: print(version, 'is already published and stays as it is')
else:
    subprocess.run(['git', '-C', ROOT, 'archive', '--format=zip', '-o', f'{out}/{file}', 'HEAD'], check=True)
    names = zipfile.ZipFile(f'{out}/{file}').namelist()
    assert 'package.json' in names and 'package.json.meta' in names
    assert not any(n.startswith(('Tools~', '.git')) for n in names)
    entry = {**package, 'url': f'{REPO}/releases/download/{version}/{file}', 'repo': LISTING,
        'zipSHA256': hashlib.sha256(open(f'{out}/{file}', 'rb').read()).hexdigest()}
    listing['packages'][name]['versions'] = {version: entry, **versions}
    print(file, os.path.getsize(f'{out}/{file}'), entry['zipSHA256'])

upstream = json.loads(urllib.request.urlopen(UPSTREAM, timeout=30).read().decode('utf-8-sig'))['packages']
for dependency, wanted in package['vpmDependencies'].items():
    prefix = re.fullmatch(r'\^(0\.\d+\.)\d+', wanted)[1]
    found = {v: e for v, e in upstream[dependency]['versions'].items() if re.fullmatch(re.escape(prefix) + r'\d+', v)}
    assert found, dependency
    listing['packages'].setdefault(dependency, {'versions': {}})['versions'].update(found)
    print(dependency, *found)
with open(f'{out}/vpm.json', 'w', encoding='utf-8') as f: json.dump(listing, f, ensure_ascii=False, indent=2)
