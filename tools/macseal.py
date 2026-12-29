#!/usr/bin/env python3
"""macseal.py <Game.app>: checks the seal of a signed Mac app without a Mac, the way macOS does before it opens one.
Every file must be listed in CodeResources with the right hash (nothing missing, nothing extra), every program must be arm64 with a code directory whose page hashes are right,
and the main program's seal must match Info.plist and CodeResources. A mismatch is what macOS calls 'damaged'."""
import hashlib, os, plistlib, re, struct, sys
app = sys.argv[1].rstrip('/'); C = app + '/Contents'; bad = []; n = 0; machos = []
def sha(b, kind=2): return hashlib.sha256(b).digest() if kind == 2 else hashlib.sha1(b).digest()
def seal(path, info=None, res=None):
    """Checks one Mach-O file; returns the cdhash of its best code directory."""
    b = open(path, 'rb').read(); name = os.path.relpath(path, app)
    if b[:4] == b'\xca\xfe\xba\xbe': bad.append(name + ': a fat file, not looked into'); return None
    cpu, _, _, ncmds = struct.unpack_from('<iIII', b, 4); o = 32; sig = None
    if cpu != 0x0100000c: bad.append(f'{name}: not arm64 ({cpu:#x})')
    for _ in range(ncmds):
        cmd, size = struct.unpack_from('<II', b, o)
        if cmd == 0x1d: sig = struct.unpack_from('<II', b, o + 8)
        o += size
    if not sig: bad.append(name + ': not signed'); return None
    s = b[sig[0]:sig[0] + sig[1]]; magic, _, count = struct.unpack_from('>III', s, 0); best = None
    if magic != 0xfade0cc0: bad.append(name + ': no signature blob'); return None
    for k in range(count):
        kind, at = struct.unpack_from('>II', s, 12 + 8 * k)
        if struct.unpack_from('>I', s, at)[0] != 0xfade0c02: continue
        length, ver, flags, hoff, ioff, nspec, nslots, limit, hsize, htype, _, psize = struct.unpack_from('>IIIIIIIIBBBB', s, at + 4); page = 1 << psize
        if limit != sig[0]: bad.append(f'{name}: the seal covers {limit} bytes of {sig[0]}')
        for i in range(nslots):
            if sha(b[i * page:min((i + 1) * page, limit)], htype)[:hsize] != s[at + hoff + i * hsize:at + hoff + (i + 1) * hsize]: bad.append(f'{name}: page {i} does not match its seal'); break
        for slot, data, what in ((1, info, 'Info.plist'), (3, res, 'CodeResources')):
            if data is not None and slot <= nspec and sha(data, htype)[:hsize] != s[at + hoff - slot * hsize:at + hoff - (slot - 1) * hsize]: bad.append(f'{name}: {what} was changed after sealing')
            if data is not None and slot > nspec: bad.append(f'{name}: {what} is not sealed')
        if htype == 2 or best is None: best = (sha(s[at:at + length], htype)[:20], bool(flags & 2))
    if not best: bad.append(name + ': no code directory'); return None
    if not best[1]: bad.append(name + ': not an ad-hoc signature')
    return best[0]
info = open(C + '/Info.plist', 'rb').read(); I = plistlib.loads(info)
try: res = open(C + '/_CodeSignature/CodeResources', 'rb').read()
except OSError: print('BAD: no CodeResources, the app is not sealed'); sys.exit(1)
R = plistlib.loads(res); listed = dict(R['files2']); main = 'MacOS/' + I['CFBundleExecutable']
for root, dirs, files in os.walk(C):
    for d in [d for d in dirs if d.endswith(('.bundle', '.framework'))]: pass
    for f in files:
        p = os.path.join(root, f); rel = os.path.relpath(p, C)
        if rel.startswith('_CodeSignature/') or rel in ('Info.plist', 'PkgInfo', main): continue
        n += 1; e = listed.pop(rel, None); 
        with open(p, 'rb') as h: b = h.read()
        code = b[:4] in (b'\xcf\xfa\xed\xfe', b'\xca\xfe\xba\xbe') if not os.path.islink(p) else False
        if code: machos.append(rel); cd = seal(p)
        if e is None:
            if not re.search(r'\.DS_Store$', rel): bad.append(rel + ': not listed in the seal')
        elif 'symlink' in e:
            if os.readlink(p) != e['symlink']: bad.append(rel + ': link was changed')
        elif 'cdhash' in e:
            if code and cd != e['cdhash']: bad.append(rel + ': its own signature is another one')
        elif sha(b) != e.get('hash2'): bad.append(rel + ': was changed after sealing')
for rel, e in listed.items():
    if os.path.isdir(f'{C}/{rel}') and 'cdhash' in e: continue
    if not e.get('optional'): bad.append(rel + ': listed in the seal but missing')
seal(f'{C}/{main}', info, res); mode = os.stat(f'{C}/{main}').st_mode
if not mode & 0o111: bad.append(main + ': may not be run')
print(f"{I['CFBundleIdentifier']} {I.get('CFBundleShortVersionString')} needs macOS {I.get('LSMinimumSystemVersion')}: {n} files, {len(machos) + 1} programs and libraries checked")
for x in bad[:20]: print('BAD: ' + x)
print('SEAL OK' if not bad else f'{len(bad)} problems'); sys.exit(1 if bad else 0)
