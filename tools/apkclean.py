#!/usr/bin/env python3
"""Blanks this computer's home folder in every file of an APK (same length, so nothing moves) and writes an unsigned, unaligned copy.
Usage: python3 -I tools/apkclean.py in.apk out.apk     exit 0: written, 3: nothing to clean"""
import os, sys, zipfile
home = os.path.expanduser('~').encode(); to = (b'/' + b'x' * 200)[:len(home)]; n = 0
with zipfile.ZipFile(sys.argv[1]) as a, zipfile.ZipFile(sys.argv[2], 'w') as b:
    for i in a.infolist():
        name = i.filename
        if name.startswith('META-INF/') and name.rsplit('.', 1)[-1].upper() in ('MF', 'SF', 'RSA', 'DSA', 'EC'): continue
        d = a.read(i); k = d.count(home); n += k
        if k: d = d.replace(home, to); print(f'{name}: {k}')
        o = zipfile.ZipInfo(name, i.date_time); o.compress_type = i.compress_type; o.external_attr = i.external_attr; b.writestr(o, d, compresslevel=9 if i.compress_type else None)
if not n: os.remove(sys.argv[2]); sys.exit(3)
