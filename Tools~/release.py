#!/usr/bin/env python3
"""Builds the VPM package of the committed state and adds it to the listing.

    python3 release.py <output folder> [listing of earlier versions, vpm.json]

Writes <name>-<version>.zip, vpm.json and index.html. Upload the zip to the GitHub release <version>,
put the other two on the gh-pages branch.
"""
import hashlib, html, json, os, subprocess, sys, zipfile
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
REPO = 'https://github.com/Ghroth-follower/contrejour'
PAGE = 'https://ghroth-follower.github.io/contrejour/'
LISTING = PAGE + 'vpm.json'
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

with open(f'{out}/index.html', 'w', encoding='utf-8') as f: f.write(f'''<!doctype html>
<html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Contrejour VPM</title>
<style>body{{font:16px/1.7 system-ui,sans-serif;max-width:40rem;margin:3rem auto;padding:0 1rem;color-scheme:light dark}}
a.add{{display:inline-block;padding:.5rem 1rem;border-radius:.4rem;background:#0b62c4;color:#fff;text-decoration:none}}code{{word-break:break-all}}</style>
<h1>Contrejour（逆光）</h1>
<p>VRChat PC 卡通着色器，改自 NonToon，非官方版本。最新版本：{html.escape(version)}</p>
<ol><li><a href="https://lilxyzw.github.io/vpm-repos/redirect.html">先添加 lilxyzw 的仓库</a>（NonToon 和 Shader Core 在那里）</li>
<li><a class="add" href="vcc://vpm/addRepo?url={LISTING}">添加到 VCC / ALCOM</a></li>
<li>在工程的包管理里安装 Contrejour</li></ol>
<p>按钮没有反应时，手动添加这个地址：<br><code>{LISTING}</code></p>
<p><a href="{REPO}">说明和源码</a></p></html>
''')
print(file, os.path.getsize(f'{out}/{file}'), entry['zipSHA256'])
