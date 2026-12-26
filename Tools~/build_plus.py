#!/usr/bin/env python3
"""Generates Shaders/Plus from a lilToon checkout.

    python3 build_plus.py <path to lilToon>/Assets/lilToon

Every lilToon shader gets one counterpart with the same passes, render states and property names.
Only three things are added: compile switches, Contrejour lighting (cj_light.hlsl) and module slots (cj_modules.hlsl).
"""
import os, re, shutil, sys, uuid
SRC = sys.argv[1]
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = ROOT + '/Shaders/Plus'
PKG = 'Packages/com.ghroth.contrejour/Shaders/Plus/lil/'

NAMES = {
    'lts': 'Opaque', 'lts_o': 'Opaque Outline', 'lts_oo': 'Opaque Outline Only',
    'lts_cutout': 'Cutout', 'lts_cutout_o': 'Cutout Outline', 'lts_cutout_oo': 'Cutout Outline Only',
    'lts_trans': 'Transparent', 'lts_trans_o': 'Transparent Outline', 'lts_trans_oo': 'Transparent Outline Only',
    'lts_onetrans': 'Transparent One Pass', 'lts_onetrans_o': 'Transparent One Pass Outline',
    'lts_twotrans': 'Transparent Two Pass', 'lts_twotrans_o': 'Transparent Two Pass Outline',
    'lts_overlay': 'Overlay', 'lts_overlay_one': 'Overlay One Pass',
    'lts_fur': 'Fur Transparent', 'lts_fur_cutout': 'Fur Cutout', 'lts_fur_two': 'Fur Two Pass',
    'lts_furonly': 'Fur Only Transparent', 'lts_furonly_cutout': 'Fur Only Cutout', 'lts_furonly_two': 'Fur Only Two Pass',
    'lts_gem': 'Gem', 'lts_ref': 'Refraction', 'lts_ref_blur': 'Refraction Blur', 'lts_fakeshadow': 'Fake Shadow',
}
for s, n in (('', 'Opaque'), ('_cutout', 'Cutout'), ('_trans', 'Transparent'), ('_onetrans', 'Transparent One Pass'), ('_twotrans', 'Transparent Two Pass')):
    NAMES['lts_tess' + s] = 'Tessellation ' + n
    NAMES['lts_tess' + s + '_o'] = 'Tessellation ' + n + ' Outline'

# keyword -> lilToon features. Same split as lilToonMulti. _CJ_<X> is set by Editor/ContrejourPlus.cs
KEYWORDS = {
    'TONE': 'MAIN_TONE_CORRECTION MAIN_GRADATION_MAP', 'MAIN2ND': 'MAIN2ND', 'MAIN3RD': 'MAIN3RD', 'DECALANIM': 'ANIMATE_DECAL',
    'LAYERDISSOLVE': 'LAYER_DISSOLVE', 'ALPHAMASK': 'ALPHAMASK', 'SHADOW': 'SHADOW', 'RIMSHADE': 'RIMSHADE', 'BACKLIGHT': 'BACKLIGHT',
    'EMISSION': 'EMISSION_1ST', 'EMISSION2ND': 'EMISSION_2ND', 'NORMAL': 'NORMAL_1ST', 'NORMAL2ND': 'NORMAL_2ND',
    'ANISOTROPY': 'ANISOTROPY', 'REFLECTION': 'REFLECTION', 'MATCAP': 'MATCAP', 'MATCAP2ND': 'MATCAP_2ND',
    'MATCAPNORMAL': 'MatCapBumpMap MatCap2ndBumpMap', 'RIM': 'RIMLIGHT RIMLIGHT_DIRECTION', 'GLITTER': 'GLITTER',
    'PARALLAX': 'PARALLAX POM', 'DISTANCEFADE': 'DISTANCE_FADE', 'AUDIOLINK': 'AUDIOLINK AUDIOLINK_VERTEX AUDIOLINK_LOCAL',
    'DISSOLVE': 'DISSOLVE', 'DITHER': 'DITHER', 'IDMASK': 'IDMASK', 'UDIM': 'UDIMDISCARD', 'OUTLINETONE': 'OUTLINE_TONE_CORRECTION',
    'CLIPCANCEL': 'CLIPPING_CANCELLER',
}
SWITCHED = {f for v in KEYWORDS.values() for f in v.split()}

def read(p): return open(p, encoding='utf-8-sig').read().replace('\r\n', '\n')
def write(p, t):
    os.makedirs(os.path.dirname(p), exist_ok=True)
    open(p, 'w', encoding='utf-8', newline='\n').write(t)
shader = lambda n: read(f'{SRC}/Shader/{n}.shader')

# ---------------------------------------------------------------- lilToon includes
def includes():
    dst = OUT + '/lil'
    keep = {}
    for d, _, fs in os.walk(dst):
        for f in fs:
            if f.endswith('.meta'): keep[os.path.relpath(d + '/' + f, dst)] = read(d + '/' + f)
    shutil.rmtree(dst, ignore_errors=True)
    skip = re.compile(r'hdrp|urp|lwrp|depthonly|depthnormals|motionvectors|universal2d|_lite|replace_keywords|\.meta$|BuildConfig')
    for d, _, fs in os.walk(SRC + '/Shader/Includes'):
        for f in fs:
            rel = os.path.relpath(d + '/' + f, SRC + '/Shader/Includes')
            if skip.search(rel) and 'LightVolumes' not in rel or rel.endswith('.meta'): continue
            t = read(d + '/' + f)
            if f == 'openlit_core.hlsl':
                # lilToon samples VRC Light Volumes per pixel only in its optimized build. That is what players see, so always do it.
                a = '(defined(LIL_INPUT_OPTIMIZED) || defined(LIL_MULTI))'
                assert t.count(a) == 2
                t = t.replace(a, 'defined(LIL_CONTREJOUR)')
            if f in ('lil_pass_forward_normal.hlsl', 'lil_pass_forward_fur.hlsl'):
                a = '(defined(LIL_INPUT_OPTIMIZED) || defined(LIL_MULTI))'
                assert t.count(a) == 1
                t = t.replace(a, 'defined(LIL_CONTREJOUR)')
            write(f'{dst}/{rel}', t)
    shutil.copy(SRC + '/LICENSE', dst + '/LICENSE.txt')
    shutil.copy(SRC + '/Third Party Notices.md', dst + '/Third Party Notices.md')
    for k, v in keep.items():
        if os.path.exists(f'{dst}/{k[:-5]}'): write(f'{dst}/{k}', v)

# ---------------------------------------------------------------- inspector
PO = {}
for l, f in (('en', 'en-US'), ('zh', 'zh-Hans')):
    PO[l] = dict(re.findall(r'msgid "(.*?)"\nmsgstr "(.*?)"', read(f'{SRC}/Editor/Localization/{f}.po')))
exec(read(os.path.dirname(os.path.abspath(__file__)) + '/labels.py'))
USED = {}  # English label -> Chinese label

def label(en, zh=None):
    zh = zh or ZH.get(en)
    if zh and zh != en: USED.setdefault(en, zh)
    return en
def word(k):
    """lilToon key or literal -> English label, registers the translation"""
    if k in PO['en']:
        en = EN.get(k, PO['en'][k])
        return label(en, ZH.get(en) or PO['zh'].get(k))
    return label(k)
clean = lambda s: re.sub(r'[^\w /.\-]', '', s).strip()

PROP = re.compile(r'^\s*((?:\[[^\n]*?\]\s*)*)(_\w+)\s*\("(.*?)",\s*(.+?)\)\s*=\s*(.*?)\s*$')
def properties(name):
    t = shader(name)
    t = t[t.index('Properties'):re.search(r'^    (HLSLINCLUDE|SubShader)', t, re.M).start()]
    groups, cur = [], None
    for line in t.split('\n'):
        m = re.match(r'^\s*//\s*(\w.*?)\s*$', line)
        if m and cur and m[1] == cur[0]: continue  # lts has a sub heading "Reflection" inside "Reflection"
        if m and m[1] in GROUPS: cur = [m[1], []]; groups.append(cur); continue
        m = PROP.match(line)
        if not m or m[2] == '_DummyProperty': continue
        if cur is None: cur = ['Base', []]; groups.append(cur)
        cur[1].append(m.groups())
    return groups

def convert(attrs, name, disp, typ, default):
    """One ShaderLab property line with Shader Core drawers"""
    a = re.findall(r'\[([^\]]*)\]', attrs)
    out = [x for x in a if x in ('NoScaleOffset', 'Normal', 'MainTexture', 'MainColor', 'HDR', 'Gamma')]
    drawer = next((x for x in a if x.startswith(('lil', 'Enum', 'IntRange', 'ToggleUI'))), '')
    hidden = 'HideInInspector' in a or name in HIDDEN
    if name in VECTORS: disp, typ2 = VECTORS[name]
    elif drawer in VECTOR_DRAWERS: disp, typ2 = VECTOR_DRAWERS[drawer]
    else: typ2 = None
    if hidden: return ''.join(f'[{x}]' for x in ['HideInInspector'] + out) + f'{name} ("", {typ}) = {default}'
    if drawer in ('lilEnum', 'lilEnumLabel'):
        parts = ENUMS.get(disp) or disp.split('|')
        title, opts = word(parts[0]), []
        for i, o in enumerate(parts[1:]):
            m = re.match(r'(\d+): (.*)', o); v, o = (int(m[1]), m[2]) if m else (i, o)
            opts.append(f'{label(clean(o))}, {v}')
        out.append(f'SCEnum({", ".join(opts)})')
    elif drawer.startswith('Enum('): out.append('SC' + drawer); title = word(disp)
    elif drawer in ('lilToggle', 'lilToggleLeft', 'ToggleUI'): out.append('SCToggle'); title = word(NAMED.get(name, disp))
    elif drawer == 'lilHDR': out.append('SCHDR'); title = word(disp)
    elif drawer == 'IntRange':
        r = re.match(r'Range\(([\d.]+),\s*([\d.]+)\)', typ); out.append(f'SCRangeInt({r[1]},{r[2]})'); title = word(disp)
    elif typ2: out.append(typ2); title = label(disp)
    else: title = word(NAMED.get(name, disp))
    if name in NAMED: title = label(NAMED[name])
    title = title.replace('"', '')
    if name in SYNC: out.append('CJFeature')
    if 'HDR' in out and 'SCHDR' in out: pass
    return ''.join(f'[{x}]' for x in out) + f'{name} ("{title}", {typ}) = {default}'

PLUS = '''        // Contrejour
        [SCModule()][SCFoldout(Contrejour)]
        [SCEnum(Contrejour, 0, lilToon, 1)][CJFeature]_CJStyle ("Lighting Style", Int) = 0
        [SCToggle][CJFeature]_CJShade ("Use lilToon Shade", Int) = 0
        [SCToggle][CJFeature]_CJLilBacklight ("Use lilToon Backlight", Int) = 0
        [SCBox]
        _CJBacklightColor ("Backlight Color", Color) = (1,1,1,1)
        _CJBacklightStrength ("Backlight Strength", Range(0, 5)) = 1
        _CJBacklightWidth ("Backlight Width", Range(0, 4)) = 1
        _CJBacklightRange ("Backlight Range", Float) = 0.75
        [SCBoxEnd]_CJShadowLightMin ("Min Brightness in Shadow", Range(0, 1)) = 0.1
        [SCFoldout(Advanced)][SCBox]
        _CJBacklightSharpness ("Backlight Sharpness", Float) = 1.5
        [SCMaskChannel]_CJBacklightMaskChannel ("Backlight Mask Channel", Integer) = 3
        [SCToggle]_CJBacklightShadowless ("Backlight on Shadowless Lights", Int) = 1
        [SCToggle]_CJBacklightThin ("Always Thin Backlight", Int) = 0
        [SCToggle]_CJBacklightAlways ("Backlight from Every Angle (Experimental)", Int) = 0
        _CJBacklightFront ("Every Angle Front Brightness", Range(0, 1)) = 0.5
        _CJBacklightRelief ("Fade Shade at Backlit Edges", Range(0, 1)) = 1
        _CJBacklitSoften ("Fade Shade against the Light", Range(0, 1)) = 0.5
        [SCBoxEnd][SCBox]
        [SCEnum(Follow World Light, 0, Fixed in World, 1, Follow Player, 2)]_CJLightSpace ("Light Angle", Int) = 0
        _CJLightYaw ("Light Direction", Range(-180, 180)) = 0
        _CJLightPitch ("Light Height", Range(-180, 180)) = 0
        [HideInInspector]_CJPlayerForward ("", Vector) = (0,0,1,0)
        [HideInInspector]_CJPlayerUp ("", Vector) = (0,1,0,0)
        _CJShadowReceive ("Received Shadows", Range(0, 1)) = 1
        [SCBoxEnd][SCBox]
        _CJSaturation ("Saturation", Range(0, 2)) = 1
        _CJTemperature ("Color Temperature", Range(-1, 1)) = 0
        _CJEmissionScale ("Emission Strength", Range(0, 2)) = 1
        [SCBoxEnd][NoScaleOffset][SCMask]_SharedMask ("Shared Mask", 2D) = "white" {}
        [NoScaleOffset][SCGradients]_SharedGradients ("Shared Gradients", 2DArray) = "white" {}
        [SCFoldoutEnd][SCFoldoutEnd]'''
PLUS_LABELS = '''Contrejour|Contrejour;Lighting Style|光照风格;Use lilToon Shade|使用 lilToon 三层阴影;Use lilToon Backlight|使用 lilToon 背光
Backlight Color|背光颜色;Backlight Strength|背光强度;Backlight Width|背光宽度;Backlight Range|背光范围;Min Brightness in Shadow|阴影中的最低亮度;Advanced|高级
Backlight Sharpness|背光锐度;Backlight Mask Channel|背光遮罩通道;Backlight on Shadowless Lights|无阴影的光也产生背光;Always Thin Backlight|始终使用细背光
Backlight from Every Angle (Experimental)|全角度背光（实验性）;Every Angle Front Brightness|全角度背光的正面亮度
Fade Shade at Backlit Edges|背光边缘减弱阴影;Fade Shade against the Light|逆光时减弱阴影
Light Angle|光照角度;Follow World Light|跟随世界光;Fixed in World|固定在世界里;Follow Player|跟随玩家;Light Direction|光照方向;Light Height|光照高度;Received Shadows|接收阴影强度
Saturation|饱和度;Color Temperature|色温;Emission Strength|自发光强度;Shared Mask|共享遮罩;Shared Gradients|共享渐变'''
for x in re.split('[;\n]', PLUS_LABELS): label(*x.split('|'))
for x in DRAWER_LABELS: label(x)  # row names inside Editor/ContrejourDrawers.cs

def property_block(name):
    """Groups of SECTIONS are collected in one foldout each at the end. In every group, only the properties in KEY are shown directly."""
    fake = name == 'lts_fakeshadow'
    out, end = [] if fake else [PLUS], ''
    sections = {None: []}
    for s in SECTIONS: sections[s] = []
    for g, ps in properties(name):
        sections[next((s for s, gs in SECTIONS.items() if g in gs and not fake), None)].append((g, ps))
    for section, groups in sections.items():
        opened = False
        for g, ps in groups:
            lines = [(p[1], convert(('[HideInInspector]' if HIDE(name, g, p[1]) else '') + p[0], *p[1:])) for p in ps]
            shown = [l for l in lines if not l[1].startswith('[HideInInspector]')]
            if not shown:
                out += ['        ' + l for _, l in lines]; continue
            rest = [l for l in shown if g in KEY and l[0] not in KEY[g] and not fake]
            if len(rest) < 3: rest = []
            start = end
            if section and not opened:
                start += f'[SCFoldout({label(section, SECTION_ZH[section])})]'; opened = True
            start += f'[SCFoldout({label(GROUPS[g][0], GROUPS[g][1])})]'
            body = [l for l in lines if l not in rest]
            first = next(n for n, l in body if not l.startswith('[HideInInspector]'))
            text = ['        ' + (('' if out else '[SCModule()]') + start + ('[SCInHeader]' if n in HEADER else '') if n == first else '') + l for n, l in body]
            end = '[SCFoldoutEnd]'
            if rest:
                text += ['        ' + ('[SCFoldout(Advanced)]' if i == 0 else '') + l for i, (_, l) in enumerate(rest)]
                end += '[SCFoldoutEnd]'
            out += ['', f'        // {g}'] + text
        if opened: end += '[SCFoldoutEnd]'
    out.append(f'        {end}[HideInInspector]_CJEnd ("", Int) = 0')
    return '\n'.join(out)

# ---------------------------------------------------------------- shaders
def hlslinclude(t):
    """Everything of both HLSLINCLUDE blocks except feature switches"""
    r = []
    for b in re.findall(r'HLSLINCLUDE(.*?)ENDHLSL', t, re.S):
        for l in b.split('\n'):
            l = l.strip()
            if not l or l.startswith('//') or 'LIL_FEATURE_' in l and l.split('LIL_FEATURE_')[1] in SWITCHED: continue
            r.append(l)
    return r
def passes(t):
    """[(name, text)] of real passes and GrabPasses in order; UsePass is resolved"""
    r = []
    sub = t[re.search(r'^    SubShader', t, re.M).start():]
    for m in re.finditer(r'^        (GrabPass \{.*?\}|UsePass "(.*?)/(\w+)"|Pass\n        \{\n.*?^        \})$', sub, re.M | re.S):
        if m[1].startswith('UsePass'):
            src = {'Hidden/lilToonFur': 'lts_fur', 'Hidden/lilToonFurCutout': 'lts_fur_cutout', 'Hidden/lilToonFurTwoPass': 'lts_fur_two'}.get(m[2]) or m[2].split('/')[1]
            r.append((m[3], dict(passes(shader(src)))[m[3]], src))
        elif m[1].startswith('Pass'):
            if '"Never"' in m[1]: continue
            r.append((re.search(r'Name "(\w+)"', m[1])[1], m[1], None))
        else: r.append(('GRAB', m[1], None))
    return [(a, b) if not c else (a, b, c) for a, b, c in r] if any(x[2] for x in r) else [(a, b) for a, b, _ in r]

def build(name):
    t = shader(name); ps = passes(t)
    srcs = {p[2] for p in ps if len(p) > 2}
    assert len(srcs) <= 1
    inc = hlslinclude(shader(srcs.pop()) if srcs else t)
    fake = name == 'lts_fakeshadow'
    fur = '#define LIL_FUR' in inc
    if fur: inc = [l.replace('SHADOWS_SCREEN ', '', 1) if l.startswith('#pragma skip_variants SHADOWS_SCREEN') else l for l in inc]
    if '#pragma target 3.5' in inc: inc[inc.index('#pragma target 3.5')] = '#pragma target 5.0'
    if fur: inc.append('#pragma target 5.0')
    body = []
    for p in ps:
        n, x = p[0], p[1]
        if n == 'GRAB': body.append('        ' + x); continue
        hook = ''
        lit = re.search(r'#define LIL_PASS_FORWARD(ADD)?\n', x) and not fake
        if lit:
            hook = '            #include "cj_light.hlsl"\n'
            if 'lil_pass_forward_fur' not in x and '#define LIL_OUTLINE' not in x: hook += '            #include "cj_modules.hlsl"\n'
        x = re.sub(r'\n\s*// Insert functions[^\n]*\n', '\n' + hook, x)
        assert not hook or hook in x, (name, n)
        if lit and 'cj_modules' in hook: x = x.replace('#pragma vertex vert\n', '#pragma vertex vert\n            #define LIL_V2F_FORCE_TANGENT\n            #define LIL_REQUIRE_APP_TANGENT\n', 1)
        if fur and lit:
            x = x.replace('            #include "Includes/lil_pipeline_brp.hlsl"', '            #if defined(SHADOWS_SCREEN)\n            #undef SHADOWS_SCREEN\n            #define CJ_SCREEN_SHADOW\n            #endif\n            #include "Includes/lil_pipeline_brp.hlsl"', 1)
        # the trailing comment stops Shader Core from inlining lilToon's files (its minifier breaks multi-line macros)
        x = re.sub(r'#include "Includes/([^"]+)"', lambda m: f'#include "{PKG}{m[1]}" /* native */', x)
        x = '\n'.join(l for l in x.split('\n') if not re.match(r'^\s*//', l))
        x = re.sub(r'\n(\s*\n)+', '\n', x)
        body.append('        ' + x)
    sub = t[re.search(r'^    SubShader', t, re.M).start():]
    tags = re.search(r'Tags \{(.*?)\}', sub)[1]
    title = 'Contrejour Plus/' + NAMES[name]
    write(f'{OUT}/{NAMES[name]}.scshader', f'''Shader "{title}"
{{
    // Generated by Tools~/build_plus.py from lilToon's {name}.shader (MIT, Copyright (c) 2020-2024 lilxyzw)
    Properties
    {{
{property_block(name)}

        __SC_SHADERLAB_properties__

        // The modules end with an attribute, which needs a property to belong to
        [HideInInspector]_CJModulesEnd ("", Int) = 0
    }}

    HLSLINCLUDE
    __SC_SHADERKEYWORDS__
    #define LIL_CONTREJOUR
    #define LIL_IGNORE_SHADERSETTING
{chr(10).join('    ' + l for l in inc)}
{'' if fake else '    #include "cj_features.hlsl"'}
    ENDHLSL

    SubShader
    {{
        Tags {{{tags}}}
{chr(10).join(body)}
    }}
    Fallback "Unlit/Texture"
    CustomEditor "SCMaterialEditor"
}}
''')

def features():
    t = '// Generated by Tools~/build_plus.py. Keywords are set by Editor/ContrejourPlus.cs\n'
    for k, v in KEYWORDS.items():
        t += f'#pragma shader_feature_local _CJ_{k}\n'
    for k, v in KEYWORDS.items():
        t += f'#if defined(_CJ_{k})\n' + ''.join(f'#define LIL_FEATURE_{f}\n' for f in v.split()) + '#endif\n'
    write(OUT + '/cj_features.hlsl', t)

def translations():
    esc = lambda s: s.replace('"', '\\"')
    t = 'msgid ""\nmsgstr ""\n"MIME-Version: 1.0\\n"\n"Content-Type: text/plain; charset=UTF-8\\n"\n"Content-Transfer-Encoding: 8bit\\n"\n"Language: zh-CN\\n"\n'
    for k, v in USED.items(): t += f'\nmsgid "{esc(k)}"\nmsgstr "{esc(v)}"\n'
    write(OUT + '/lang/zh-CN.po', t)
    # foldout titles cannot have brackets
    t = t[:t.index('\nmsgid', 5)].replace('zh-CN', 'en-US')
    for k in USED:
        if k.endswith(' High Load'): t += f'\nmsgid "{k}"\nmsgstr "{k[:-10]} (High Load)"\n'
    write(OUT + '/lang/en-US.po', t)

IMPORTERS = {'.scshader': 'ScriptedImporter', '.hlsl': 'ShaderIncludeImporter', '.cginc': 'ShaderIncludeImporter', '.po': 'LocalizationImporter',
    '.cs': 'MonoImporter', '.asmdef': 'AssemblyDefinitionImporter', '.txt': 'TextScriptImporter', '.md': 'TextScriptImporter'}
def meta(path, guid):
    """Complete meta file as Unity writes it, so a git checkout stays clean after the import"""
    kind = 'DefaultImporter' if os.path.isdir(path) else IMPORTERS.get(os.path.splitext(path)[1], 'DefaultImporter')
    a = {'ScriptedImporter': '  internalIDToNameTable: []\n', }.get(kind, '')
    b = {'ScriptedImporter': '  serializedVersion: 2\n',
         'MonoImporter': '  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n'}.get(kind, '')
    c = '  script: {fileID: 11500000, guid: 11c23ed6ad66fef4699c7e3c88c88784, type: 3}\n' if kind == 'ScriptedImporter' else ''  # SCShaderImporter.cs
    return (f'fileFormatVersion: 2\nguid: {guid}\n' + ('folderAsset: yes\n' if os.path.isdir(path) else '')
        + f'{kind}:\n{a}  externalObjects: {{}}\n{b}  userData: \n  assetBundleName: \n  assetBundleVariant: \n{c}')

def metas():
    """Adds missing metas and completes short ones in the whole package, GUIDs are kept"""
    for top in ('Shaders/Plus', 'Editor', 'Runtime'):
        paths = [f'{ROOT}/{top}'] + [f'{d}/{f}' for d, ds, fs in os.walk(f'{ROOT}/{top}') for f in ds + fs]
        for p in paths:
            if p.endswith('.meta'):
                if not os.path.exists(p[:-5]): os.remove(p)
                continue
            old = read(p + '.meta') if os.path.exists(p + '.meta') else ''
            if 'Importer:' in old: continue
            m = re.search(r'guid: (\w+)', old)
            write(p + '.meta', meta(p, m[1] if m else uuid.uuid4().hex))

if __name__ == '__main__':
    includes(); features()
    for n in NAMES: build(n)
    translations(); metas()
    print(len(NAMES), 'shaders,', len(USED), 'translations')
    for k in sorted(MISSING_ZH(USED)): print('no zh:', k)
