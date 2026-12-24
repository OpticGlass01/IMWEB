# Reverse-engineering report over ps_catalog*.json (run ps_catalog.py first).
#  1. variant pairs   : how the original made colour variants (ally/enemy, boss) - field-by-field diff
#  2. donors          : every texture an original ParticleSystem renders + the PS that use it
#  3. orphans         : same-shape / other-colour textures (shape_family index) that no PS renders,
#                       each mapped to the donor recipe it can be rebuilt from
#  4. versions        : effect roots per APK version and whether shared recipes changed
# usage: python ps_report.py [thr=0.05]   -> ps_report.json + printed summary
import os, sys, json, glob, collections

HERE = os.path.dirname(os.path.abspath(__file__))
THR = float(sys.argv[1]) if len(sys.argv) > 1 else 0.05
PAIRS = [("dash_ally_sonic_boom", "dash_enemy_sonic_boom"), ("dash_ally_booster", "dash_enemy_booster"),
         ("booster_ally", "booster_enemy"), ("death_suit", "death_suit_boss")]


def load(tag=""):
    return json.load(open(os.path.join(HERE, "ps_catalog%s.json" % tag), encoding="utf-8"))


def tex(r):
    m = ((r.get("renderer") or {}).get("mats") or [None])[0] or {}
    return m.get("tex")


def rel(r):
    return r["path"].split("/", 1)[1] if "/" in r["path"] else ""


def flat(r):
    """Comparable view of one PS: Inspector summary + renderer + texture + local TRS."""
    d = dict(r["ps"])
    rd = r.get("renderer") or {}
    d.update({"r." + k: v for k, v in rd.items() if k != "mats"})
    d["tex"] = tex(r)
    m = (rd.get("mats") or [None])[0] or {}
    d["shader"], d["tint"] = m.get("shader"), m.get("tint")
    d["trs"] = r.get("trs")
    return d


def pair_diff(R, a, b):
    A = collections.defaultdict(list); B = collections.defaultdict(list)
    for r in R:
        if r["root"] == a: A[rel(r).replace("ally", "X").replace("enemy", "X")].append(r)
        if r["root"] == b: B[rel(r).replace("ally", "X").replace("enemy", "X")].append(r)
    out = []
    for k in sorted(set(A) | set(B)):
        if k not in A or k not in B:
            out.append({"node": k, "only": a if k in A else b}); continue
        # same-named siblings: pair each A node with the B node it differs least from
        rest = list(B[k])
        for ra in A[k]:
            fa = flat(ra)
            diff = lambda rb: {f: [fa.get(f), flat(rb).get(f)] for f in sorted(set(fa) | set(flat(rb))) if fa.get(f) != flat(rb).get(f)}
            rb = min(rest, key=lambda x: len(diff(x)))
            rest.remove(rb)
            out.append({"node": k or "(root)", "changed": diff(rb)})
    return out


def shape_index():
    sys.path.insert(0, HERE)
    import shape_family as sf
    return sf, json.load(open(sf.IDX, encoding="utf-8"))


def orphans(R, sf, idx):
    users = collections.defaultdict(set)
    for r in R:
        if tex(r): users[tex(r)].add(r["root"])
    by_name = collections.defaultdict(list)
    for e in idx:
        by_name[os.path.basename(e["p"]).rsplit(".", 1)[0].split(" #")[0]].append(e)
    active_md5 = {e["md5"] for t in users for e in by_name.get(t, [])}
    out = {}
    for t in sorted(users):
        mine = by_name.get(t)
        if not mine:
            out[t] = {"users": sorted(users[t]), "note": "no PNG in index"}; continue
        q = mine[0]
        sib = {}
        for e in idx:
            if e["md5"] in active_md5 or e["md5"] in sib:
                continue
            d = sf.dist(q["sig"], e["sig"])
            if d < THR:
                sib[e["md5"]] = {"d": round(d, 3), "name": os.path.basename(e["p"]), "hue": e["hue"], "sat": e["sat"],
                                 "col": e["col"], "size": e["size"], "p": e["p"]}
        out[t] = {"users": sorted(users[t]), "hue": q["hue"], "sat": q["sat"], "col": q["col"],
                  "variants": sorted(sib.values(), key=lambda s: s["d"])}
    return out


COLOR = {"tex", "color", "colorOverLife", "tint", "shader"}  # what the original ally/enemy pairs change
# + boss-style rescale (scalingMode/gravity change when a copy is shrunk through its root scale)
SCALE = COLOR | {"size", "speed", "trs", "r.maxSize", "life", "duration", "bursts", "max", "shape", "scaling", "gravity"}


def classify(R, custom="custom"):
    """Each PS of our bundle -> nearest original PS and which Inspector fields differ:
    identical | color-variant | rescaled | authored (differs in emission/renderer structure)."""
    orig = [(r, flat(r)) for r in R]
    out = []
    for r in load("_" + custom):
        f = flat(r)
        diff = lambda o: {k for k in set(o) | set(f) if o.get(k) != f.get(k)} - {"r.sortingOrder"}
        best, bf = min(orig, key=lambda x: (len(diff(x[1])), x[0]["root"] != r["root"]))
        d = diff(bf)
        kind = "identical" if not d else "color-variant" if d <= COLOR else "rescaled" if d <= SCALE else "authored"
        out.append({"root": r["root"].strip(), "node": rel(r), "kind": kind, "donor": best["path"],
                    "fields": sorted(d)})
    return out


def versions():
    out = {}
    base_rec = collections.defaultdict(list)
    for r in load():
        base_rec[r["root"]].append(json.dumps(flat(r), sort_keys=True))
    for f in sorted(glob.glob(os.path.join(HERE, "ps_catalog_*.json"))):
        tag = os.path.basename(f)[11:-5]
        if tag == "custom":
            continue
        V = json.load(open(f, encoding="utf-8"))
        rec = collections.defaultdict(list)
        for r in V:
            rec[r["root"]].append(json.dumps(flat(r), sort_keys=True))
        out[tag] = {"ps": len(V), "roots": len(rec),
                    "new_vs_117": sorted(set(rec) - set(base_rec)),
                    "gone_vs_117": sorted(set(base_rec) - set(rec)),
                    "changed_vs_117": sorted(k for k in set(rec) & set(base_rec) if sorted(rec[k]) != sorted(base_rec[k]))}
    return out


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    R = load()
    rep = {"pairs": {"%s|%s" % p: pair_diff(R, *p) for p in PAIRS}}
    sf, idx = shape_index()
    rep["donors"] = orphans(R, sf, idx)
    rep["versions"] = versions()
    if os.path.exists(os.path.join(HERE, "ps_catalog_custom.json")):
        rep["custom"] = classify(R)
    json.dump(rep, open(os.path.join(HERE, "ps_report.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1, default=str)
    for p, rows in rep["pairs"].items():
        print("\n== PAIR", p)
        for x in rows:
            print("  ", x["node"], x.get("only") or {k: v for k, v in x["changed"].items()})
    print("\n== DONOR TEXTURES -> uncovered same-shape variants (thr %.2f)" % THR)
    for t, v in rep["donors"].items():
        vs = v.get("variants", [])
        print("  %-22s hue=%s users=%s  variants=%d %s" % (t, v.get("hue"), ",".join(v["users"])[:60], len(vs),
              " | ".join("%s(h%s d%.3f)" % (s["name"][:28], s["hue"], s["d"]) for s in vs[:6])))
    print("\n== VERSIONS")
    for k, v in rep["versions"].items():
        print("  ", k, v)
    print("\n== OUR BUNDLE vs ORIGINAL RECIPES (ps_catalog_custom.json)")
    for x in rep.get("custom", []):
        print("  %-14s %-28s %-34s <- %s %s" % (x["kind"], x["root"], x["node"][:34], x["donor"][:50],
                                              "" if x["kind"] == "identical" else x["fields"]))
