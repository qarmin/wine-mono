#!/usr/bin/env python3
"""Clusters differing generated cases (gen/genb) by normalised message: D=<result dir> T=<test> gencls.py"""
import os,sys,re,collections
D=os.environ.get("D","tmp/difftest/last-B");T=os.environ.get("T","genb")
r=[l.rstrip("\n").split("\t") for l in open(f"{D}/ref__{T}__stdout.txt",encoding="utf8",errors="replace")]
m=[l.rstrip("\n").split("\t") for l in open(f"{D}/mono__{T}__stdout.txt",encoding="utf8",errors="replace")]
c=collections.OrderedDict()
def norm(x):
    return re.sub(r'\d+','N',x)[:160]
for a,b in zip(r,m):
    if a[1:]!=b[1:]:
        k=(a[0].split('.')[0],norm(a[1] if len(a)>1 else ''),norm(b[1] if len(b)>1 else ''))
        c.setdefault(k,[]).append(a[0])
for k,v in sorted(c.items(),key=lambda x:-len(x[1])): print(len(v),v[0],"\n  R",k[1],"\n  M",k[2])
