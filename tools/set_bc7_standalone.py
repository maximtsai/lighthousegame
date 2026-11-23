"""Switch the Windows (Standalone) build to BC7 for textures that are stored uncompressed.

Only touches what actually shrinks:
  - sprites/textures whose default compression is None, that aren't packed into a sprite atlas
    (an atlas's own settings decide how packed sprites are stored) and whose imported size is a
    multiple of 4 (BC7 works in 4x4 blocks; Unity leaves anything else uncompressed anyway);
  - the sprite atlases that are stored uncompressed (FlowerField is left alone: it's tiny).
Textures already on Normal compression are DXT5 on Windows, the same 1 byte/pixel as BC7, so
they're skipped. WebGL is not changed (BC7 isn't widely supported there).

Usage: python tools/set_bc7_standalone.py [--apply]   (dry run without --apply)
"""
import glob, os, re, struct, sys

APPLY = '--apply' in sys.argv
BC7 = 25  # TextureImporterFormat.BC7
BS = chr(92)
ATLASES_SKIP = {'Assets/Art/Objects/Flowers/FlowerField.spriteatlasv2'}

STANDALONE_ATLAS_BLOCK = """  - serializedVersion: 4
    buildTarget: Standalone
    maxTextureSize: {max}
    resizeAlgorithm: 0
    textureFormat: 25
    textureCompression: 1
    compressionQuality: 100
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 1
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 1
"""


def norm(p):
    return p.replace(BS, '/')


def read(path):
    with open(path, encoding='utf-8', newline='') as f:
        return f.read()


def write(path, text):
    with open(path, 'w', encoding='utf-8', newline='') as f:
        f.write(text)


def platform_block(text, target):
    """(start, end) of a platformSettings entry for target, or None."""
    m = re.search(r'  - serializedVersion: \d+\r?\n    buildTarget: ' + target + r'\r?\n(?:    .*\r?\n)+', text)
    return (m.start(), m.end()) if m else None


def set_bc7(block, max_size):
    block = re.sub(r'(    textureFormat: )-?\d+', r'\g<1>%d' % BC7, block)
    block = re.sub(r'(    overridden: )\d', r'\g<1>1', block)
    block = re.sub(r'(    compressionQuality: )\d+', r'\g<1>100', block)
    block = re.sub(r'(    forceMaximumCompressionQuality_BC6H_BC7: )\d', r'\g<1>1', block)
    block = re.sub(r'(    maxTextureSize: )\d+', r'\g<1>%d' % max_size, block)
    return block


# Which textures are packed into an atlas (by guid, or by folder)
guid2path = {}
for m in glob.glob('Assets/**/*.meta', recursive=True):
    g = re.search(r'^guid: (\w+)', open(m, encoding='utf-8', errors='ignore').read(), re.M)
    if g:
        guid2path[g.group(1)] = norm(m[:-5])
atlas_guids, atlas_folders = set(), []
for a in glob.glob('Assets/**/*.spriteatlasv2', recursive=True):
    for g in re.findall(r'\{fileID: \d+, guid: (\w+)', read(a)):
        p = guid2path.get(g, '')
        if os.path.isdir(p):
            atlas_folders.append(p + '/')
        else:
            atlas_guids.add(g)

changed, saved = [], 0
for meta in sorted(glob.glob('Assets/**/*.png.meta', recursive=True)):
    meta = norm(meta)
    text = read(meta)
    d = platform_block(text, 'DefaultTexturePlatform')
    if not d:
        continue
    default = text[d[0]:d[1]]
    if re.search(r'textureCompression: (\d)', default).group(1) != '0':
        continue
    png = meta[:-5]
    guid = re.search(r'^guid: (\w+)', text, re.M).group(1)
    if guid in atlas_guids or any(png.startswith(f) for f in atlas_folders):
        continue
    max_size = int(re.search(r'maxTextureSize: (\d+)', default).group(1))
    w, h = struct.unpack('>II', open(png, 'rb').read(24)[16:24])
    s = min(1, max_size / max(w, h))
    ew, eh = int(w * s), int(h * s)
    if ew % 4 or eh % 4:
        continue
    if ew * eh < 256 * 256:
        continue  # tiny UI art: nothing to gain, and block artifacts show most on small icons
    s_block = platform_block(text, 'Standalone')
    if not s_block:
        print('  no Standalone block, skipped:', png)
        continue
    new_block = set_bc7(text[s_block[0]:s_block[1]], max_size)
    if new_block == text[s_block[0]:s_block[1]]:
        continue
    saved += ew * eh * 3
    changed.append('%6.1f MB -> %5.1f MB  %s' % (ew * eh * 4 / 2 ** 20, ew * eh / 2 ** 20, png))
    if APPLY:
        write(meta, text[:s_block[0]] + new_block + text[s_block[1]:])

for atlas in sorted(glob.glob('Assets/**/*.spriteatlasv2', recursive=True)):
    atlas = norm(atlas)
    if atlas in ATLASES_SKIP:
        continue
    meta = atlas + '.meta'
    text = read(meta)
    s_block = platform_block(text, 'Standalone')
    max_size = int(re.search(r'textureSettings:(?:\r?\n    .*)*?\r?\n    maxTextureSize: (\d+)', text).group(1))
    d = platform_block(text, 'DefaultTexturePlatform')
    if d:
        max_size = int(re.search(r'maxTextureSize: (\d+)', text[d[0]:d[1]]).group(1))
    if s_block:
        block = text[s_block[0]:s_block[1]]
        overridden = re.search(r'overridden: (\d)', block).group(1) == '1'
        fmt = int(re.search(r'textureFormat: (-?\d+)', block).group(1))
        compressed_default = re.search(r'\n    textureCompression: (\d)', text).group(1) != '0'
        if (overridden and fmt not in (4, 5)) or (not overridden and compressed_default):
            continue  # already compressed on Windows
        new_text = text[:s_block[0]] + set_bc7(block, max_size) + text[s_block[1]:]
    elif re.search(r'^  platformSettings: \[\]\r?$', text, re.M):
        if re.search(r'\n    textureCompression: (\d)', text).group(1) != '0':
            continue
        nl = '\r\n' if '\r\n' in text else '\n'
        block = STANDALONE_ATLAS_BLOCK.format(max=max_size).replace('\n', nl)
        start = re.search(r'^  platformSettings: \[\]', text, re.M)
        line_end = text.index('\n', start.start()) + 1
        new_text = text[:start.start()] + '  platformSettings:' + nl + block + text[line_end:]
    else:
        print('  unexpected platformSettings, skipped:', atlas)
        continue
    changed.append('   atlas (packed size set at build)  %s' % atlas)
    if APPLY:
        write(meta, new_text)

print(('Changed' if APPLY else 'Would change') + ' %d files:' % len(changed))
print('\n'.join(changed))
print('Standalone textures: about %.0f MB smaller in the Windows build (atlases come on top).' % (saved / 2 ** 20))
