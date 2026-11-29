"""Rural Rumble cost report: what the AI pipeline actually spent, from its own logs.

    python Tools/CostReport/cost_report.py                 # writes Tools/CostReport/COST_REPORT.md
    python Tools/CostReport/cost_report.py --stdout        # print instead

Three sources, all actual runs (nothing estimated from prompts):
  1. Pipeline scripts (Tools/DynamicContent, GoalAgent, StyleAgent): every model call's cost_usd as
     reported by the Claude Code CLI, read from the committed run reports.
  2. Claude Code agent sessions that built the game (main thread + subagents such as art-wrangler):
     token usage per assistant message from the local session transcripts
     (~/.claude/projects/<project>/), priced at Anthropic API list rates below. Each message id is
     counted once (streamed messages repeat their usage).
  3. Unity AI image generations (Unity_AssetGeneration_GenerateAsset calls in those transcripts,
     mostly from the Art Wrangler): calls, failures ("interrupted asset generation"), and the
     before/after of the forceGeneration rule adopted 2026-11-17.

The Claude calls ran on a Claude subscription, so dollar figures are API-equivalent list prices,
not an invoice. Unity AI generations are counted, not priced (the price is per Unity AI plan).
"""
from __future__ import annotations

import argparse
import collections
import glob
import json
import os
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent

# Anthropic API list prices, USD per million tokens (claude-api skill, cached 2026-11-03).
# Cache writes: 1.25x input (5-minute TTL), 2x input (1-hour TTL). Cache reads: listed per model.
PRICES = {
    "claude-opus-5-5":   {"input": 4.0, "output": 20.0, "write_5m": 5.0, "write_1h": 8.0, "read": 0.20},
    "claude-sonnet-5-5": {"input": 2.0, "output": 10.0, "write_5m": 2.5, "write_1h": 4.0, "read": 0.10},
}
# The art-wrangler brief rule "always pass forceGeneration: true" (memory unity-ai-force-generation, 2026-11-17 14:37 UTC).
FORCE_RULE_AT = "2026-11-17T14:37"


def default_transcripts() -> Path:
    slug = re.sub(r"[^A-Za-z0-9]", "-", str(ROOT))
    return Path.home() / ".claude" / "projects" / slug


# ---------------------------------------------------------------- 1. pipeline scripts
def pipeline_calls():
    sets = {
        "DynamicContent (Assignment 4: character + victory text)": "Tools/DynamicContent/reports/runs/*.json",
        "GoalAgent (Assignment 5: Start Screen code)": "Tools/GoalAgent/runs/*-run.json",
        "StyleAgent (Assignment 6: art briefs + trash talk)": "Tools/StyleAgent/reports/runs/*.json",
    }

    def walk(o):
        if isinstance(o, dict):
            if "cost_usd" in o and "role" in o:
                yield o
            for v in o.values():
                yield from walk(v)
        elif isinstance(o, list):
            for v in o:
                yield from walk(v)

    rows = []
    for pipeline, pattern in sets.items():
        for f in sorted(glob.glob(str(ROOT / pattern))):
            data = json.loads(Path(f).read_text(encoding="utf-8"))
            for c in walk(data):
                rows.append({"pipeline": pipeline, "run": Path(f).name, "role": c["role"], "model": c.get("model"),
                             "cost": c.get("cost_usd") or 0.0, "ms": c.get("duration_ms") or 0})
    return rows


# ---------------------------------------------------------------- 2 + 3. Claude Code transcripts
def message_cost(model, u):
    p = PRICES.get(model)
    if not p:
        return 0.0, {}
    cc = u.get("cache_creation") or {}
    w1 = cc.get("ephemeral_1h_input_tokens") or 0
    w5 = cc.get("ephemeral_5m_input_tokens") or 0
    w5 += max(0, (u.get("cache_creation_input_tokens") or 0) - w5 - w1)  # untyped writes priced as 5-minute
    parts = {
        "input": (u.get("input_tokens") or 0) * p["input"],
        "output": (u.get("output_tokens") or 0) * p["output"],
        "cache_write": w5 * p["write_5m"] + w1 * p["write_1h"],
        "cache_read": (u.get("cache_read_input_tokens") or 0) * p["read"],
    }
    tokens = {"input": u.get("input_tokens") or 0, "output": u.get("output_tokens") or 0,
              "cache_write": w5 + w1, "cache_read": u.get("cache_read_input_tokens") or 0}
    return sum(parts.values()) / 1e6, {"usd": {k: v / 1e6 for k, v in parts.items()}, "tokens": tokens}


def transcript_usage(tdir: Path):
    seen = set()
    sessions = collections.defaultdict(lambda: {"main": 0.0, "sub": 0.0, "first": None, "last": None})
    agents = collections.defaultdict(lambda: {"runs": 0, "usd": 0.0, "output_tokens": 0})
    by_type = collections.Counter()
    tokens = collections.Counter()
    models = collections.Counter()
    gens = []  # (run start, description, forceGeneration, interrupted)

    for f in glob.glob(str(tdir / "**" / "*.jsonl"), recursive=True):
        rel = Path(f).relative_to(tdir).parts
        session = rel[0].replace(".jsonl", "")
        is_sub = len(rel) > 1
        agent_type = None
        if is_sub:
            meta = Path(f[:-6] + ".meta.json")
            agent_type = json.loads(meta.read_text(encoding="utf-8")).get("agentType", "?") if meta.exists() else "?"
            agents[agent_type]["runs"] += 1
        pending = {}
        run_start = None
        desc = ""
        if is_sub:
            meta = Path(f[:-6] + ".meta.json")
            desc = json.loads(meta.read_text(encoding="utf-8")).get("description", "") if meta.exists() else ""
        for line in open(f, encoding="utf-8", errors="ignore"):
            try:
                d = json.loads(line)
            except json.JSONDecodeError:
                continue
            ts = d.get("timestamp")
            run_start = run_start or ts
            m = d.get("message")
            if not isinstance(m, dict):
                continue
            content = m.get("content") if isinstance(m.get("content"), list) else []
            for b in content:
                if not isinstance(b, dict):
                    continue
                if b.get("type") == "tool_use" and "GenerateAsset" in b.get("name", ""):
                    pending[b["id"]] = bool((b.get("input") or {}).get("forceGeneration"))
                elif b.get("type") == "tool_result" and b.get("tool_use_id") in pending:
                    text = json.dumps(b.get("content", ""))
                    gens.append((run_start or "", desc, pending.pop(b["tool_use_id"]),
                                 bool(re.search(r"interrupted asset generation", text, re.I))))
            if m.get("role") != "assistant" or not m.get("usage") or not m.get("id") or m["id"] in seen:
                continue
            seen.add(m["id"])
            model = m.get("model", "?")
            usd, detail = message_cost(model, m["usage"])
            if not detail:
                continue
            models[model] += 1
            s = sessions[session]
            s["sub" if is_sub else "main"] += usd
            if ts:
                s["first"] = min(s["first"] or ts, ts)
                s["last"] = max(s["last"] or ts, ts)
            by_type.update(detail["usd"])
            tokens.update(detail["tokens"])
            if is_sub:
                agents[agent_type]["usd"] += usd
                agents[agent_type]["output_tokens"] += detail["tokens"]["output"]
    return sessions, agents, by_type, tokens, models, gens


# ---------------------------------------------------------------- report
def money(x):
    return f"${x:,.2f}"


def build(tdir: Path) -> str:
    out = []
    w = out.append
    w("# Rural Rumble: AI pipeline cost report")
    w("")
    w("Generated by `Tools/CostReport/cost_report.py` from the project's own logs. Re-run it to reproduce every number.")
    w("Dollar figures are **Anthropic API list prices** for the tokens actually used. The work ran on a Claude subscription, so this is the API-equivalent cost, not an invoice.")
    w("")

    # 1. pipelines
    rows = pipeline_calls()
    w("## 1. Content pipeline scripts (committed run reports)")
    w("")
    w("Each call's `cost_usd` is the Claude Code CLI's own figure for that call (model: " +
      ", ".join(sorted({r['model'] for r in rows if r['model']})) + ").")
    w("")
    w("| Pipeline | Runs | Calls | Cost |")
    w("|---|---:|---:|---:|")
    by_p = collections.defaultdict(lambda: {"runs": set(), "calls": 0, "cost": 0.0})
    for r in rows:
        p = by_p[r["pipeline"]]
        p["runs"].add(r["run"]); p["calls"] += 1; p["cost"] += r["cost"]
    for name, p in by_p.items():
        w(f"| {name} | {len(p['runs'])} | {p['calls']} | {money(p['cost'])} |")
    total_pipe = sum(r["cost"] for r in rows)
    w(f"| **Total** | | **{len(rows)}** | **{money(total_pipe)}** |")
    w("")
    w("By step:")
    w("")
    w("| Pipeline | Step | Calls | Total | Average per call |")
    w("|---|---|---:|---:|---:|")
    by_step = collections.defaultdict(lambda: [0, 0.0])
    for r in rows:
        k = (r["pipeline"].split(" ")[0], r["role"]); by_step[k][0] += 1; by_step[k][1] += r["cost"]
    for (p, role), (n, c) in sorted(by_step.items(), key=lambda x: -x[1][1]):
        w(f"| {p} | {role} | {n} | {money(c)} | {money(c / n)} |")
    w("")

    # 2. agent sessions
    if not tdir.exists():
        w(f"## 2. Agent sessions\n\nTranscripts not found at the default location; pass `--transcripts`.\n")
        return "\n".join(out)
    sessions, agents, by_type, tokens, models, gens = transcript_usage(tdir)
    total_main = sum(s["main"] for s in sessions.values())
    total_sub = sum(s["sub"] for s in sessions.values())
    total_agents = total_main + total_sub
    w("## 2. Claude Code agent sessions that built the game")
    w("")
    w(f"{len(sessions)} sessions, {sum(models.values()):,} model responses (" +
      ", ".join(f"{m}: {n:,}" for m, n in models.items()) + "). Every message id counted once.")
    w("")
    w("| Token type | Tokens | Cost |")
    w("|---|---:|---:|")
    for k in ("input", "output", "cache_write", "cache_read"):
        w(f"| {k.replace('_', ' ')} | {tokens[k]:,} | {money(by_type[k])} |")
    w(f"| **Total** | {sum(tokens.values()):,} | **{money(total_agents)}** |")
    w("")
    w(f"Orchestrator (main thread): {money(total_main)}. Specialist subagents: {money(total_sub)}.")
    w("")
    w("### By specialist agent")
    w("")
    w("| Agent | Runs | Cost | Average per run | Output tokens |")
    w("|---|---:|---:|---:|---:|")
    for a, v in sorted(agents.items(), key=lambda x: -x[1]["usd"]):
        w(f"| {a} | {v['runs']} | {money(v['usd'])} | {money(v['usd'] / max(v['runs'], 1))} | {v['output_tokens']:,} |")
    w(f"| main thread (orchestrator) | {len(sessions)} sessions | {money(total_main)} | | |")
    w("")
    w("### By session (chronological)")
    w("")
    w("| Dates (UTC) | Session | Orchestrator | Subagents | Total |")
    w("|---|---|---:|---:|---:|")
    for sid, s in sorted(sessions.items(), key=lambda x: x[1]["first"] or ""):
        w(f"| {(s['first'] or '')[:10]} → {(s['last'] or '')[:10]} | `{sid[:8]}` | {money(s['main'])} | {money(s['sub'])} | {money(s['main'] + s['sub'])} |")
    w("")

    # 3. Unity AI
    w("## 3. Unity AI image generations (Art Wrangler and orchestrator)")
    w("")
    before = [g for g in gens if g[0] < FORCE_RULE_AT]
    after = [g for g in gens if g[0] >= FORCE_RULE_AT]
    bad = lambda gs: sum(1 for g in gs if g[3])
    noforce = lambda gs: sum(1 for g in gs if not g[2])
    w(f"{len(gens)} `GenerateAsset` calls. {bad(gens)} came back \"interrupted asset generation\" with no image. "
      f"Every one of those was sent without `forceGeneration: true` "
      f"({sum(1 for g in gens if g[3] and not g[2])} of {bad(gens)}).")
    w("")
    w(f"| Period | Calls | Without forceGeneration | Interrupted (no image) | Wasted share |")
    w("|---|---:|---:|---:|---:|")
    for label, gs in ((f"Before the rule (< {FORCE_RULE_AT} UTC)", before), ("After the rule", after)):
        w(f"| {label} | {len(gs)} | {noforce(gs)} | {bad(gs)} | {bad(gs) / max(len(gs), 1):.1%} |")
    w("")

    # summary
    grand = total_pipe + total_agents
    w("## Summary")
    w("")
    w(f"- Pipeline scripts: {money(total_pipe)}")
    w(f"- Agent sessions: {money(total_agents)}")
    w(f"- **Total Claude spend at API list prices: {money(grand)}**, plus {len(gens)} Unity AI generation calls, {bad(gens)} of them interrupted with no image.")
    top = max(agents.items(), key=lambda x: x[1]["usd"])
    w(f"- Most expensive step: the **{top[0]}** agent, {money(top[1]['usd'])} over {top[1]['runs']} runs "
      f"({top[1]['usd'] / grand:.0%} of the Claude total), before counting its Unity AI generations.")
    w(f"- Largest token cost: cache reads ({money(by_type['cache_read'])}, {by_type['cache_read'] / total_agents:.0%} of the agent cost). Long agent sessions re-read their context on every turn.")
    w("")
    return "\n".join(out)


def main():
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--transcripts", type=Path, default=default_transcripts(), help="Claude Code project transcript folder")
    ap.add_argument("--stdout", action="store_true")
    args = ap.parse_args()
    report = build(args.transcripts)
    if args.stdout:
        print(report)
    else:
        (HERE / "COST_REPORT.md").write_text(report + "\n", encoding="utf-8")
        print(f"wrote {HERE / 'COST_REPORT.md'}")


if __name__ == "__main__":
    main()
