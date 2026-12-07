#!/usr/bin/env python3
"""Draws the ERD from the live PostgreSQL schema, as Graphviz.

Usage (with `docker compose up -d` running, and Graphviz installed):
    python3 scripts/gen-erd.py full > /tmp/erd.dot && dot -Tpng -Gdpi=110 /tmp/erd.dot -o database/ERD-full.png
    python3 scripts/gen-erd.py overview > /tmp/erd.dot && dot -Tpng -Gdpi=150 /tmp/erd.dot -o database/ERD-overview.png
"""
import subprocess
import sys
from collections import defaultdict

mode = sys.argv[1] if len(sys.argv) > 1 else "full"  # full | overview


def query(sql):
    out = subprocess.run(["docker", "exec", "el-shefaa-db-1", "psql", "-U", "wasla", "-d", "wasla", "-At", "-F|", "-c", sql],
                         check=True, capture_output=True, text=True).stdout
    return [line for line in out.splitlines() if line]


COLS = "select table_name, column_name, data_type, is_nullable from information_schema.columns where table_schema='public' and table_name not like '\\_\\_%' order by table_name, ordinal_position"
FKS = "select tc.table_name, kcu.column_name, ccu.table_name from information_schema.table_constraints tc join information_schema.key_column_usage kcu on tc.constraint_name=kcu.constraint_name join information_schema.constraint_column_usage ccu on tc.constraint_name=ccu.constraint_name where tc.constraint_type='FOREIGN KEY' and tc.table_schema='public'"
PKS = "select tc.table_name, kcu.column_name from information_schema.table_constraints tc join information_schema.key_column_usage kcu on tc.constraint_name=kcu.constraint_name where tc.constraint_type='PRIMARY KEY' and tc.table_schema='public'"
cols=defaultdict(list)
for l in query(COLS):
    t,c,d,n=l.split('|'); cols[t].append((c,d,n))
pks=defaultdict(set)
for l in query(PKS):
    t,c=l.split('|'); pks[t].add(c)
fks=defaultdict(dict); rels=[]
for l in query(FKS):
    t,c,r=l.split('|'); fks[t][c]=r; rels.append((t,c,r))
skip={'AspNetRoleClaims','AspNetUserClaims','AspNetUserTokens','AspNetUserLogins','AspNetRoles','AspNetUserRoles'}
userhide={'NormalizedUserName','NormalizedEmail','PasswordHash','SecurityStamp','ConcurrencyStamp','PhoneNumberConfirmed','TwoFactorEnabled','LockoutEnd','LockoutEnabled','AccessFailedCount','UserName'}
typ={'integer':'int','text':'text','boolean':'bool','timestamp with time zone':'timestamptz','timestamp without time zone':'timestamp','numeric':'decimal','double precision':'double','character varying':'varchar','bigint':'bigint'}
# domain groups -> header colours
groups={
 'Accounts':(['AspNetUsers','DoctorProfiles','PartnerProfiles','HealthProfiles','Dependents','VerificationDocuments','Reviews','Reports','AuditLogs','Notifications'],'#333832','#F2F0EA'),
 'Catalog':(['Categories','Medicines','ActiveIngredients','MedicineIngredients','EquipmentTypes','BannedSubstances'],'#5F6457','#F2F0EA'),
 'Donations':(['DonationListings','ListingImages','DonationRequests','ChatThreads','ChatMessages','MedicineNeeds'],'#B3D943','#1F221E'),
 'Care':(['Consultations','ConsultationAnswers','ConsultationAttachments','AvailabilitySlots','BloodDonors','BloodRequests','BloodResponses'],'#B7B6A9','#1F221E'),
}
color={}
for g,(ts,bg,fg) in groups.items():
    for t in ts: color[t]=(bg,fg,g)
F='IBM Plex Sans Arabic'
o=[f'digraph ERD {{ graph [rankdir=LR, splines=true, nodesep=0.35, ranksep=1.1, bgcolor="#FBFAF7", fontname="{F}", pad=0.4, overlap=false];',
   f'node [shape=plain, fontname="{F}", fontsize=11]; edge [color="#5F6457", penwidth=1.1, arrowsize=0.7, fontname="{F}", fontsize=9, fontcolor="#5F6457"];']
for g,(ts,bg,fg) in groups.items():
    o.append(f'subgraph cluster_{g} {{ label=<<b>{g}</b>>; fontsize=20; fontcolor="#333832"; style="rounded,filled"; fillcolor="#F2F0EA"; color="#DCDAD0"; penwidth=1.5; margin=16;')
    for t in ts:
        if t not in cols: continue
        rows=f'<tr><td bgcolor="{bg}" colspan="3" align="left"><font color="{fg}" point-size="13"><b> {t} </b></font></td></tr>'
        if mode=='full':
            for c,d,n in cols[t]:
                if t=='AspNetUsers' and c in userhide: continue
                key='PK' if c in pks[t] else ('FK' if c in fks[t] else '')
                name=f'<b>{c}</b>' if key=='PK' else (f'<i>{c}</i>' if key=='FK' else c)
                rows+=f'<tr><td align="left" port="{c}">{name}</td><td align="left"><font color="#5F6457">{typ.get(d,d)}{"" if n=="NO" else "?"}</font></td><td align="left">{('<font color="#5F6457">'+key+'</font>') if key else ' '}</td></tr>'
        else:
            n=len(cols[t])
            rows+=f'<tr><td colspan="3" align="left"><font color="#5F6457">{n} columns</font></td></tr>'
        o.append(f'"{t}" [label=<<table border="0" cellborder="1" cellspacing="0" cellpadding="4" color="#DCDAD0" bgcolor="#FBFAF7">{rows}</table>>];')
    o.append('}')
for t,c,r in sorted(rels):
    if t in skip or r in skip: continue
    nullable=[n for cc,d,n in cols[t] if cc==c][0]=='YES'
    tail='teeodot' if nullable else 'teetee'
    src=f'"{t}":"{c}"' if mode=='full' else f'"{t}"'
    o.append(f'{src} -> "{r}" [arrowhead={tail}, arrowtail=crowodot, dir=both{", style=dashed" if nullable else ""}];')
o.append('}')
print('\n'.join(o))
