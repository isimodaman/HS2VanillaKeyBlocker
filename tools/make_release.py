# -*- coding: utf-8 -*-
"""
Build the distribution zip. / 配布物（zip）を作る。

    dotnet build VanillaKeyBlocker.sln -c Release
    python tools/make_release.py

The zip is laid out so that its contents can be copied straight into the game folder:
zip の中は、解凍した中身をゲームのフォルダへそのままコピーすれば正しい場所に入る並び:

  BepInEx/plugins/VanillaKeyBlocker/HS2_VanillaKeyBlocker.dll
  README_VanillaKeyBlocker.md / LICENSE   (no need to copy these / これはコピー不要)

The version comes from PLUGIN_VERSION in the source and must match AssemblyInfo.cs.
Output goes to release/ (not tracked by Git).
版数はソースの PLUGIN_VERSION から取り、AssemblyInfo.cs と一致することを確かめる。
出力は release/（Git には入れない）。
"""
import hashlib
import os
import re
import zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'VanillaKeyBlocker')
NAME = 'VanillaKeyBlocker'


def find(path, pattern):
    m = re.search(pattern, open(path, encoding='utf-8-sig').read())
    assert m, 'version not found in %s' % path
    return m.group(1)


version = find(os.path.join(SRC, 'VanillaKeyBlocker.cs'), r'PLUGIN_VERSION\s*=\s*"([\d.]+)"')
asm_version = find(os.path.join(SRC, 'Properties', 'AssemblyInfo.cs'), r'AssemblyFileVersion\("([\d.]+)"\)')
assert version == asm_version, 'PLUGIN_VERSION %s != AssemblyFileVersion %s' % (version, asm_version)

dll = os.path.join(SRC, 'bin', 'Release', 'HS2_VanillaKeyBlocker.dll')
assert os.path.isfile(dll), 'build first: dotnet build VanillaKeyBlocker.sln -c Release'

# The DLL must not carry the build machine's folder layout (see DebugType=none in the csproj).
# 配布 DLL にビルド環境のパスが埋まっていないこと（csproj の DebugType=none）。
data = open(dll, 'rb').read()
assert b'.pdb' not in data, 'the DLL references a .pdb; keep DebugType=none'

files = [  # (path inside the zip, source file)
    ('BepInEx/plugins/%s/HS2_VanillaKeyBlocker.dll' % NAME, dll),
    ('LICENSE', os.path.join(ROOT, 'LICENSE')),
]
readme_arc = 'README_%s.md' % NAME
readme_src = os.path.join(ROOT, 'README.md')

out_dir = os.path.join(ROOT, 'release')
os.makedirs(out_dir, exist_ok=True)
out = os.path.join(out_dir, '%s_v%s.zip' % (NAME, version))

with zipfile.ZipFile(out, 'w', zipfile.ZIP_DEFLATED) as z:
    for arc, src in files:
        assert os.path.isfile(src), 'missing: %s' % src
        z.write(src, arc)
        print('%-56s %8d  %s' % (arc, os.path.getsize(src), hashlib.md5(open(src, 'rb').read()).hexdigest()[:8]))
    # Links inside the README point at repository paths; the zip does not carry them.
    # README 内のリンクはリポジトリのパスなので、zip の中では意味を持たない。そのまま入れる。
    text = open(readme_src, 'rb').read()
    z.writestr(readme_arc, text)
    print('%-56s %8d' % (readme_arc, len(text)))

print()
print('Vanilla Key Blocker v%s' % version)
print('-> %s  (%.1f KB)' % (out, os.path.getsize(out) / 1024.0))
