"""Lint della scheda di capability (formalismo: Processi/Scheda-Capability.md).

Legge i blocchi ```yaml scheda:<nome>``` di un file .scheda.md e gli strumenti finti del pacchetto (mock/), li valida
con lo schema JSON (scheda-capability.schema.json) e applica le regole di completezza R1-R24. Stampa una riga per
violazione e il livello di maturità raggiunto (L2-L6). Codice di uscita: 0 se il livello dichiarato nel blocco meta
è raggiunto, 1 altrimenti, 2 per un file che non si legge. Con un catalogo del dominio (catalogo.md) o una scheda API
(<id>.api.md) applica le regole K e A.

Uso:
    python scheda_lint.py <file.scheda.md | catalogo.md | id.api.md> [--json]
"""

from __future__ import annotations

import argparse
import datetime
import hashlib
import json
import re
import sys
from dataclasses import dataclass, field
from pathlib import Path

import yaml

try:
    import jsonschema
except ImportError:  # the schema check is skipped, the rules still run
    jsonschema = None

BLOCK = re.compile(r"```yaml (scheda|catalogo|api):(\S+)\r?\n(.*?)```", re.S)
NODE_TYPES = {"D", "I", "R", "H", "E"}
SCHEMA_PATH = Path(__file__).with_name("scheda-capability.schema.json")

# Rules required by each level: a level is reached when its rules and those of the lower levels pass.
LEVEL_RULES = {
    "L2": ["SCHEMA", "R1", "R2", "R3", "R4", "R10", "R14", "R16", "R17"],
    "L3": ["R5", "R6", "R7", "R8", "R9", "R11", "R21", "R22", "R25", "R27", "R28", "R30", "R31", "R33"],
    "L4": ["R12", "R15", "R19", "R20", "R26", "R29", "R32"],
    "L5": ["R13", "R18"],
    "L6": ["R23", "R24"],
}
RULE_TITLES = {
    "SCHEMA": "Forma dei blocchi (schema JSON)",
    "R1": "Ogni nodo ha tipo, scopo, ingresso e uscita",
    "R2": "Ogni esito di ogni nodo ha un arco",
    "R3": "Ogni ciclo ha un limite (giri massimi) o passa da un H",
    "R4": "Ogni E è preceduto da un H approval con lo stesso tool",
    "R5": "Il tool di ogni E è di scrittura e distruttivo; R usa solo tool di lettura",
    "R6": "Ogni E dichiara idempotenza e rivalidazione",
    "R7": "Ogni I ha verificatore del codice, tentativi e contratto del modello",
    "R8": "Ogni R ha limiti (passi, token, tempo) e contratto di uscita",
    "R9": "Ogni campo del fascicolo ha una fonte e un lettore",
    "R10": "Ogni stato finale ha un testo e dichiara se ha scritto",
    "R11": "Ogni strumento ha firma, stato dell'API vera e riferimento (catalogo, scheda API o domanda)",
    "R12": "Ogni esito ha uno scenario; ogni scenario ha un test",
    "R13": "Nessuna domanda aperta che blocca la generazione",
    "R14": "Ogni H dichiara il tipo di conferma e la scadenza",
    "R15": "Ogni regola di business ha tipo, posizione, fonte e scenario",
    "R16": "Gli esiti sono nomi (nessun valore che YAML legge come booleano)",
    "R17": "I riferimenti tra blocchi esistono",
    "R18": "La scheda è firmata e in stato pronta",
    "R19": "Gli scenari sono eseguibili: vocabolario, fixture e riferimenti esistono",
    "R20": "Ogni vincolo ha uno scenario che lo viola (violated_in)",
    "R21": "La capability ha il descrittore per l'aggancio alla piattaforma",
    "R22": "Ogni strumento di dominio ha il suo finto, coerente con la firma",
    "R23": "Ogni strumento è un'API esistente del catalogo, verificata, con la stessa firma",
    "R24": "Nessuna domanda aperta che blocca l'uso reale",
    "R25": "Ogni finale che chiede dati dichiara il nodo I che li legge, i prefissi del suo testo e i campi (slots)",
    "R26": "Ogni finale che chiede dati ha uno scenario di continuazione eseguibile",
    "R28": "Ogni risposta conclusa dichiara se si può seguire (nodo I, prefissi del testo salvato nella cronologia e campi)",
    "R29": "Ogni risposta che si può seguire ha uno scenario di seguito eseguibile",
    "R27": "Ogni nodo ha il suo passo per la chat (o none), con codice, tipo e nomi it/en; ogni H ha il suo passo di attesa",
    "R30": "La capability dà i testi suoi delle conversazioni (esempio di richiesta, cosa non è stato fatto) e usa solo avvisi noti della piattaforma",
    "R31": "Ogni I legge dal messaggio, dall'ultimo scambio e dalla tabella dell'analisi, e il codice verifica la provenienza di ciò che il modello dice di aver copiato",
    "R32": "Gli scenari provano i comportamenti colloquiali: risposta non capita, testo che non conferma, risposta superata, attesa scaduta, riga di una tabella",
    "R33": "meta.agent è il codice di un agente del portale (<Nome>_Agent)",
}

PORTAL_AGENT_CODE = re.compile(r"[A-Z][A-Za-z0-9]*_Agent")
# Placeholder of the card template: it has the shape of a code but names no agent.
TEMPLATE_AGENT_CODE = "Vertical_Agent"

# Rules of the domain catalog (catalogo.md) and of the API cards (<id>.api.md).
CATALOG_RULES = {
    "K1": "Forma delle voci (schema JSON)",
    "K2": "Id unici; una voce in modifica o da fare ha la sua scheda API",
}
API_CARD_RULES = {
    "A1": "Forma della scheda API (schema JSON)",
    "A2": "Id uguale al nome del file e voce del catalogo che la cita",
    "A3": "Le schede di capability che la chiedono esistono e la citano; gli esempi esistono",
}


@dataclass
class Finding:
    rule: str
    where: str
    message: str
    warning: bool = False


@dataclass
class Report:
    findings: list[Finding] = field(default_factory=list)

    def add(self, rule: str, where: str, message: str, warning: bool = False) -> None:
        self.findings.append(Finding(rule, where, message, warning))

    def failed(self, rule: str) -> bool:
        return any(f.rule == rule and not f.warning for f in self.findings)


def plain(value):
    """YAML turns an unquoted date into a date object: the schema wants text, as written."""
    if isinstance(value, dict):
        return {k: plain(v) for k, v in value.items()}
    if isinstance(value, list):
        return [plain(v) for v in value]
    if isinstance(value, (datetime.date, datetime.datetime)):
        return value.isoformat()
    return value


def load_blocks(path: Path, prefix: str = "scheda") -> dict:
    text = path.read_text(encoding="utf-8")
    doc: dict = {}
    for kind, name, body in BLOCK.findall(text):
        if kind != prefix:
            continue
        if name in doc:
            raise ValueError(f"blocco {prefix}:{name} ripetuto")
        try:
            doc[name] = plain(yaml.safe_load(body))
        except yaml.YAMLError as error:
            raise ValueError(f"blocco {prefix}:{name} non è YAML valido: {str(error).splitlines()[0]}") from error
    return doc


def as_list(value) -> list:
    if value is None:
        return []
    return value if isinstance(value, list) else [value]


def all_tools(doc: dict) -> dict:
    """The tools and the operations of the tools block, by name."""
    block = doc.get("tools") or {}
    return {t.get("name"): t for t in as_list(block.get("tools")) + as_list(block.get("operations")) if isinstance(t, dict)}


def domain_tools(doc: dict) -> dict:
    """The tools that stand for an API of the product: everything that is not provided by the capability itself."""
    return {name: t for name, t in all_tools(doc).items() if t.get("provided_by") != "capability"}


def field_names(value, schemas: dict) -> set[str] | None:
    """Field names of a signature: a mapping of fields, or the name of a schema of the schemas block («CollectionState | null»). None when unknown."""
    if isinstance(value, dict):
        return {str(k) for k in value}
    if isinstance(value, str):
        name = value.split("|")[0].strip()
        schema = schemas.get(name)
        if isinstance(schema, dict):
            return {str(k) for k in schema}
    return None


def item_fields(value, name: str) -> set[str] | None:
    """Field names of the elements of the output field `name` of a signature, written as «[ { a: .., b: .. } ] | null»; None when the signature does not say."""
    if not isinstance(value, dict) or not isinstance(value.get(name), str):
        return None
    inner = re.search(r"\{(.*)\}", value[name], re.S)
    return set(re.findall(r"([A-Za-z_][A-Za-z0-9_]*)\s*:", inner.group(1))) if inner else None


def mock_path(card: Path, tool: str) -> Path:
    return card.parent / "mock" / f"{tool}.mock.yaml"


def load_mocks(card: Path) -> dict:
    """The mock files of the package, by tool name; a file that is not valid YAML is kept as the error text."""
    folder = card.parent / "mock"
    mocks: dict = {}
    if folder.exists():
        for file in sorted(folder.glob("*.mock.yaml")):
            name = file.name.removesuffix(".mock.yaml")
            try:
                mocks[name] = plain(yaml.safe_load(file.read_text(encoding="utf-8")))
            except yaml.YAMLError as error:
                mocks[name] = f"non è YAML valido: {str(error).splitlines()[0]}"
    return mocks


def schema_validator(definition: str):
    schema = json.loads(SCHEMA_PATH.read_text(encoding="utf-8"))
    return jsonschema.Draft202012Validator({"$ref": f"#/$defs/{definition}", "$defs": schema["$defs"]})


def lint(path: Path) -> tuple[Report, dict]:
    report = Report()
    doc = load_blocks(path)
    nodes = {n.get("id"): n for n in as_list(doc.get("nodes")) if isinstance(n, dict)}
    edges = [e for e in as_list(doc.get("edges")) if isinstance(e, dict)]
    details = doc.get("node-details") or {}
    tools_block = doc.get("tools") or {}
    tools = {t.get("name"): t for t in as_list(tools_block.get("tools")) if isinstance(t, dict)}
    rules = {r.get("id"): r for r in as_list(doc.get("rules")) if isinstance(r, dict)}
    scenarios = [s for s in as_list(doc.get("scenarios")) if isinstance(s, dict)]
    finals = {f.get("id"): f for f in as_list(doc.get("finals")) if isinstance(f, dict)}
    meta = doc.get("meta") or {}
    package = path.parent / "instructions"

    # SCHEMA
    if jsonschema is not None:
        schema = json.loads(SCHEMA_PATH.read_text(encoding="utf-8"))
        for error in sorted(jsonschema.Draft202012Validator(schema).iter_errors(doc), key=lambda e: list(e.absolute_path)):
            location = "/".join(str(p) for p in error.absolute_path) or "(radice)"
            report.add("SCHEMA", location, error.message)
    else:
        report.add("SCHEMA", "-", "jsonschema non installato: forma dei blocchi non controllata", warning=True)

    # R16 – outcome names
    for nid, node in nodes.items():
        for outcome in as_list(node.get("outcomes")):
            if not isinstance(outcome, str):
                report.add("R16", f"nodes/{nid}", f"esito {outcome!r} non è un nome: YAML lo legge come {type(outcome).__name__} (usare un nome come Possible/NotPossible)")

    def bool_keys(value, where: str) -> None:
        if isinstance(value, dict):
            for key, item in value.items():
                if isinstance(key, bool):
                    report.add("R16", where, f"una chiave è letta da YAML come booleano ({key}): non usare on, off, yes, no come nomi di campo")
                bool_keys(item, where)
        elif isinstance(value, list):
            for item in value:
                bool_keys(item, where)

    for block, value in doc.items():
        bool_keys(value, block)

    # R1 – node fields
    for nid, node in nodes.items():
        if node.get("type") not in NODE_TYPES:
            report.add("R1", f"nodes/{nid}", "tipo assente o non tra D, I, R, H, E")
        for key in ("title", "purpose"):
            if not node.get(key):
                report.add("R1", f"nodes/{nid}", f"manca {key}")
        detail = details.get(nid)
        if not isinstance(detail, dict):
            report.add("R1", f"node-details/{nid}", "il nodo non ha dettagli")
            continue
        for key in ("input", "output"):
            if not detail.get(key):
                report.add("R1", f"node-details/{nid}", f"manca {key}")

    # R2 – every outcome has an edge
    for nid, node in nodes.items():
        for outcome in as_list(node.get("outcomes")):
            if not any(e.get("from") == nid and e.get("outcome") == outcome for e in edges):
                report.add("R2", f"nodes/{nid}", f"esito {outcome} senza arco")
    for e in edges:
        if e.get("from") in nodes and e.get("outcome") not in as_list(nodes[e["from"]].get("outcomes")):
            report.add("R2", f"edges/{e.get('from')}", f"arco per l'esito {e.get('outcome')} che il nodo non dichiara")

    # R3 – cycles: a cycle is bounded when it passes through an H (every pass needs an answer of the operator, limited by the run) or through an edge
    # with max_rounds. Without the H nodes and the bounded edges, any cycle left is unbounded.
    graph: dict[str, set[str]] = {n: set() for n, node in nodes.items() if node.get("type") != "H"}
    for e in edges:
        if e.get("from") in graph and e.get("to") in graph and e.get("max_rounds") is None:
            graph[e["from"]].add(e["to"])
    for component in strongly_connected(graph):
        if len(component) > 1 or any(n in graph[n] for n in component):
            report.add("R3", "edges", f"ciclo tra {sorted(component)} senza giri massimi e senza un H")
    for e in edges:
        if e.get("max_rounds") is not None and not (e.get("on_limit") or e.get("condition")):
            report.add("R3", f"edges/{e.get('from')}->{e.get('to')}", "giri massimi senza destinazione al limite né condizione", warning=True)

    # R4 – E after an approval H with the same tool
    for nid, node in nodes.items():
        if node.get("type") != "E":
            continue
        sources = [e.get("from") for e in edges if e.get("to") == nid]
        approvals = [s for s in sources if nodes.get(s, {}).get("type") == "H" and nodes[s].get("kind") == "approval"]
        if not sources or len(approvals) != len(sources):
            report.add("R4", f"nodes/{nid}", "si arriva all'effetto senza passare da un H di tipo approval")
        for s in approvals:
            if nodes[s].get("approval_tool") != node.get("tool"):
                report.add("R4", f"nodes/{nid}", f"approval_tool di {s} ({nodes[s].get('approval_tool')}) diverso dal tool dell'effetto ({node.get('tool')})")

    # R5 – write tools for E, read tools for R
    for nid, node in nodes.items():
        if node.get("type") == "E":
            tool = tools.get(node.get("tool"))
            if not tool or tool.get("kind") != "write" or tool.get("destructive") is not True:
                report.add("R5", f"nodes/{nid}", f"il tool {node.get('tool')} non è dichiarato di scrittura e distruttivo")
        if node.get("type") == "R":
            for name in as_list((details.get(nid) or {}).get("tools")):
                if tools.get(name, {}).get("kind") != "read":
                    report.add("R5", f"node-details/{nid}", f"il nodo R usa {name}, che non è uno strumento di lettura")

    # R6, R7, R8 – details by type
    for nid, node in nodes.items():
        detail = details.get(nid) or {}
        kind = node.get("type")
        if kind == "E":
            for key in ("idempotency", "revalidate"):
                if not detail.get(key):
                    report.add("R6", f"node-details/{nid}", f"manca {key}")
        if kind == "I":
            if not (detail.get("verifier") or detail.get("decision") or detail.get("context_given")):
                report.add("R7", f"node-details/{nid}", "manca il verificatore o la decisione del codice")
            for key in ("attempts", "model_output", "instructions"):
                if not detail.get(key):
                    report.add("R7", f"node-details/{nid}", f"manca {key}")
        if kind == "R":
            limits = detail.get("limits") or {}
            for key in ("steps", "tokens", "seconds"):
                if key not in limits:
                    report.add("R8", f"node-details/{nid}", f"manca il limite {key}")
            if not detail.get("output_contract"):
                report.add("R8", f"node-details/{nid}", "manca il contratto di uscita")

    # R9 – casefile
    for item in as_list(doc.get("casefile")):
        name = item.get("field", "?")
        if not item.get("source"):
            report.add("R9", f"casefile/{name}", "manca la fonte")
        if not as_list(item.get("read_by")):
            report.add("R9", f"casefile/{name}", "nessun nodo lo legge")

    # R10 – finals
    used_finals = {e.get("final") for e in edges if e.get("to") == "END"}
    for final in sorted(f for f in used_finals if f):
        if final not in finals:
            report.add("R10", "finals", f"stato finale {final} senza testo")
    for fid in finals:
        if fid not in used_finals:
            report.add("R10", f"finals/{fid}", "stato finale che nessun arco raggiunge", warning=True)
        if finals[fid].get("state") not in ("completed", "cancelled", "failed"):
            report.add("R10", f"finals/{fid}", "manca lo stato del run (state: completed | cancelled | failed) che il risultato del tool riporta")

    # R25 – the finals that ask the operator for data (rule C1: continuation of a request)
    check_input_requests(report, doc, nodes, edges, finals, details)

    # R27 – the steps the chat shows (rule C3: the mechanism of the credit server)
    check_steps(report, doc, nodes, scenarios)

    # R33 – the portal sends this code with every request: with another value the server answers agent-disabled to all of them
    agent = str(meta.get("agent") or "")
    if agent == TEMPLATE_AGENT_CODE or not PORTAL_AGENT_CODE.fullmatch(agent):
        report.add("R33", "meta.agent", f"«{agent}» non è il codice di un agente del portale (<Nome>_Agent, es. NetaCredit_Agent; non il nome della capability): se non è noto, chiedilo all'analista")

    # R21 – descriptor: what the platform knows of the capability
    descriptor = doc.get("descriptor")
    if not isinstance(descriptor, dict):
        report.add("R21", "descriptor", "manca il blocco descriptor (rotta, etichetta, alias, destinazione del classificatore, workflow, testi del dispatcher, istruzioni)")
    else:
        for key in ("route", "label", "alias", "scope_destination", "workflow_id", "offer", "purpose", "example_request"):
            if not str(descriptor.get(key) or "").strip():
                report.add("R21", "descriptor", f"{key} vuoto")
        if descriptor.get("route") != meta.get("capability"):
            report.add("R21", "descriptor", "route diverso da meta.capability")
        if descriptor.get("workflow_id") != meta.get("workflow_id"):
            report.add("R21", "descriptor", "workflow_id diverso da meta.workflow_id")
        if str(descriptor.get("scope_destination", "")).strip().lower() in ("analytics", "other"):
            report.add("R21", "descriptor", "scope_destination riservato alla piattaforma (analytics, other)")
        for iid in as_list(descriptor.get("instruction_ids")):
            if not (path.parent / "instructions" / f"{iid}.instructions.md").exists():
                report.add("R21", "descriptor", f"istruzione {iid} non trovata nel pacchetto")
        # history_text: the finals whose text the conversation history keeps as it is written (a derogation about personal data); only a completed answer can be kept.
        for fid in as_list(descriptor.get("history_text")):
            final = finals.get(fid)
            if final is None:
                report.add("R21", "descriptor", f"history_text: {fid} non è uno stato finale")
            elif final.get("state") != "completed" or final.get("error_code"):
                report.add("R21", "descriptor", f"history_text: {fid} non è una risposta conclusa senza errore: un errore non è mai contesto")
            elif isinstance(final.get("asks_input"), dict):
                report.add("R21", "descriptor", f"history_text: {fid} è una domanda di dati: la piattaforma la salva già com'è scritta")

    # R11 – tools: signature, state of the real API and its reference
    everything = all_tools(doc)
    open_ids = {q.get("id") for q in as_list(doc.get("open")) if isinstance(q, dict)}
    catalog_file = (path.parent / meta["domain_catalog"]) if meta.get("domain_catalog") else None
    catalog = catalog_entries(catalog_file) if catalog_file and catalog_file.exists() else None
    if catalog_file and catalog is None:
        report.add("R11", "meta", f"domain_catalog: {meta['domain_catalog']} non trovato")
    for name, tool in everything.items():
        where = f"tools/{name}"
        if not tool.get("in") or not tool.get("out"):
            report.add("R11", where, "manca la firma (in, out)")
        if tool.get("provided_by") == "capability":
            for ref in as_list(tool.get("backed_by")):
                if ref not in everything or everything[ref].get("provided_by") == "capability":
                    report.add("R11", where, f"backed_by: {ref} non è uno strumento di dominio")
            continue
        status = tool.get("status")
        if status not in ("existing", "change", "new", "unknown"):
            report.add("R11", where, "manca lo stato dell'API vera (status: existing | change | new | unknown)")
            continue
        if status in ("existing", "change"):
            if not tool.get("api"):
                report.add("R11", where, f"uno strumento {status} indica la voce del catalogo (api)")
            elif catalog_file is None:
                report.add("R11", where, "api senza meta.domain_catalog")
            elif catalog is not None and tool["api"] not in catalog:
                report.add("R11", where, f"api: {tool['api']} non è nel catalogo del dominio")
        if status in ("change", "new"):
            if not tool.get("api_card") or not tool.get("gap"):
                report.add("R11", where, f"uno strumento {status} indica la scheda API (api_card) e cosa manca (gap)")
            elif catalog_file is None:
                report.add("R11", where, "api_card senza meta.domain_catalog")
            elif not (catalog_file.parent / "api" / f"{tool['api_card']}.api.md").exists():
                report.add("R11", where, f"api_card: scheda {tool['api_card']}.api.md non trovata accanto al catalogo")
        if status == "unknown":
            if tool.get("open") not in open_ids:
                report.add("R11", where, "uno strumento unknown indica la domanda aperta che lo chiarirà (open)")

    # R22 – every domain tool has its mock, consistent with the signature
    check_mocks(report, path, doc)

    # R26 – every request for data has a scenario in which the operator answers it
    check_continuation_scenarios(report, finals, scenarios)

    # R28, R29 – the answers that can be followed (rule C4)
    check_follow_ups(report, doc, nodes, finals, details, scenarios)

    # R30, R31, R32 – the conversational contract of the platform: texts of the capability, sources of the I nodes, scenarios (rules C5 and C6)
    check_conversation(report, doc, nodes, details, scenarios)

    # R12 – scenarios
    needed = {f"{nid}.{o}" for nid, n in nodes.items() for o in as_list(n.get("outcomes")) if isinstance(o, str)}
    covered = {o for s in scenarios for o in as_list((s.get("covers") or {}).get("outcomes"))}
    for outcome in sorted(needed - covered):
        report.add("R12", "scenarios", f"esito {outcome} senza scenario")
    for s in scenarios:
        if str(s.get("test", "")).strip().lower().startswith("da scrivere"):
            report.add("R12", f"scenarios/{s.get('id')}", "scenario senza test", warning=True)

    # R13 – open questions
    for q in as_list(doc.get("open")):
        if q.get("status") == "aperta" and q.get("blocks") == "generazione":
            report.add("R13", f"open/{q.get('id')}", f"domanda aperta che blocca la generazione: {q.get('question')}")

    # R14 – H kind and expiry
    expiry = (meta.get("platform_defaults") or {}).get("pending_expiry_minutes")
    for nid, node in nodes.items():
        if node.get("type") != "H":
            continue
        if node.get("kind") not in {"approval", "choice", "text", "data", "wait"}:
            report.add("R14", f"nodes/{nid}", "manca il tipo di conferma (kind)")
        if not (node.get("expiry") or expiry):
            report.add("R14", f"nodes/{nid}", "manca la scadenza dell'attesa (expiry o meta.platform_defaults.pending_expiry_minutes)")

    # R15 – business rules
    rule_scenarios = {r for s in scenarios for r in as_list((s.get("covers") or {}).get("rules"))}
    instruction_files = [p.name for p in package.glob("*.md")] if package.exists() else []
    for rid, rule in rules.items():
        where = rule.get("where") or {}
        for kind in as_list(rule.get("kind")):
            if kind not in where:
                report.add("R15", f"rules/{rid}", f"tipo {kind} senza posizione in where")
        for kind in ("guide", "criterion"):
            if kind in where:
                for ref in re.split(r",\s*", str(where[kind])):
                    stem = ref.split("#")[0].strip().removesuffix(".md")
                    if stem and not any(stem in f for f in instruction_files):
                        report.add("R15", f"rules/{rid}", f"{kind}: nessun file del pacchetto instructions/ per «{ref}»")
        if "constraint" in where:
            target = str(where["constraint"]).split(":")[0].strip().split()[0]
            if target not in nodes or nodes[target].get("type") not in {"D", "I", "H"}:
                report.add("R15", f"rules/{rid}", f"constraint deve indicare un nodo D (o il verificatore di un I) esistente, trovato «{target}»")
        if not rule.get("source"):
            report.add("R15", f"rules/{rid}", "manca la fonte")
        if rid not in rule_scenarios:
            report.add("R15", f"rules/{rid}", "nessuno scenario prova la regola")

    # R17 – references between blocks
    for nid in details:
        if nid not in nodes:
            report.add("R17", f"node-details/{nid}", "dettagli di un nodo che non esiste")
    for e in edges:
        for key in ("from", "to", "on_limit"):
            value = e.get(key)
            if value and value not in nodes and value not in {"START", "END"}:
                report.add("R17", f"edges/{e.get('from')}->{e.get('to')}", f"{key} {value} non è un nodo")
    for nid, detail in details.items():
        for name in as_list((detail or {}).get("tools")):
            if name not in tools:
                report.add("R17", f"node-details/{nid}", f"strumento {name} non dichiarato")
        for rid in as_list((detail or {}).get("rules")) + ([detail["rule"]] if isinstance((detail or {}).get("rule"), str) and detail["rule"].startswith("B") else []):
            if rid not in rules:
                report.add("R17", f"node-details/{nid}", f"regola {rid} non dichiarata")
        for key in ("instructions",):
            for ref in instruction_refs((detail or {}).get(key)):
                if not (path.parent / ref).exists():
                    report.add("R17", f"node-details/{nid}", f"file {ref} non trovato nel pacchetto")
    for item in as_list(doc.get("casefile")):
        for key in ("written_by", "read_by"):
            for nid in as_list(item.get(key)):
                if nid not in nodes:
                    report.add("R17", f"casefile/{item.get('field')}", f"{key} {nid} non è un nodo")
    for s in scenarios:
        for outcome in as_list((s.get("covers") or {}).get("outcomes")):
            if outcome not in needed:
                report.add("R17", f"scenarios/{s.get('id')}", f"esito {outcome} che nessun nodo dichiara")
        for rid in as_list((s.get("covers") or {}).get("rules")):
            if rid not in rules:
                report.add("R17", f"scenarios/{s.get('id')}", f"regola {rid} non dichiarata")

    # R19 – executable scenarios: vocabulary, fixtures, references
    check_executable_scenarios(report, doc, nodes, scenarios, finals, load_mocks(path))

    # R20 – every constraint is proved by a scenario that violates it
    check_violated_constraints(report, doc, scenarios)

    # R23 – real use: every domain tool is an existing API of the catalog, verified, with the same signature
    schemas_block = doc.get("schemas") or {}
    for name, tool in domain_tools(doc).items():
        where = f"tools/{name}"
        if tool.get("status") != "existing":
            report.add("R23", where, f"lo strumento è {tool.get('status')}: per l'uso reale serve un'API esistente")
            continue
        entry = (catalog or {}).get(tool.get("api"))
        if entry is None:
            report.add("R23", where, f"api: {tool.get('api')} non è nel catalogo del dominio")
            continue
        if entry.get("status") != "available" or entry.get("verified") is not True:
            report.add("R23", where, f"la voce {tool['api']} del catalogo non è available e verified")
        if entry.get("kind") != tool.get("kind"):
            report.add("R23", where, f"tipo diverso dal catalogo ({entry.get('kind')})")
        for side in ("in", "out"):
            mine, theirs = field_names(tool.get(side), schemas_block), field_names(entry.get(side), {})
            if mine is not None and theirs is not None and mine != theirs:
                report.add("R23", where, f"campi di {side} diversi dal catalogo: solo nella scheda {sorted(mine - theirs)}, solo nel catalogo {sorted(theirs - mine)}")

    # R24 – no open question that blocks the real use
    for q in as_list(doc.get("open")):
        if q.get("status") == "aperta" and q.get("blocks") == "uso-reale":
            report.add("R24", f"open/{q.get('id')}", f"domanda aperta che blocca l'uso reale: {q.get('question')}")

    # R18 – signature: status, signer, date and the fingerprint of what was signed
    if meta.get("status") != "pronta" or not meta.get("signed_by"):
        report.add("R18", "meta", "la scheda non è firmata (signed_by) o non è in stato pronta")
    else:
        if not meta.get("signed_at"):
            report.add("R18", "meta", "manca la data della firma (signed_at)")
        if str(meta.get("signed_version")) != str(meta.get("version")):
            report.add("R18", "meta", f"la firma è della versione {meta.get('signed_version')}, la scheda è alla {meta.get('version')}: va rifirmata")
        if meta.get("signed_hash") != fingerprint(path, doc):
            report.add("R18", "meta", "il contenuto è cambiato dopo la firma (impronta diversa): va rifirmata")

    return report, doc


# Fields of meta that describe the state of the card, not its content: they stay out of the fingerprint.
UNSIGNED_META = {"status", "level", "date", "signed_by", "signed_at", "signed_version", "signed_hash"}


def text_keys(value):
    """Keys as text, so that a key YAML read as a boolean (R16) cannot break the sorting of the fingerprint."""
    if isinstance(value, dict):
        return {str(k): text_keys(v) for k, v in value.items()}
    if isinstance(value, list):
        return [text_keys(v) for v in value]
    return value


def fingerprint(path: Path, doc: dict) -> str:
    """Fingerprint of what the generation and the oracle read: the structured blocks (meta without its state fields), the instruction files and the mock files of the package."""
    content = {name: value for name, value in doc.items() if name != "meta"}
    content["meta"] = {k: v for k, v in (doc.get("meta") or {}).items() if k not in UNSIGNED_META}
    digest = hashlib.sha256(json.dumps(text_keys(content), sort_keys=True, ensure_ascii=False, default=str).encode("utf-8"))
    for folder, pattern in (("instructions", "*.md"), ("mock", "*.mock.yaml")):
        package = path.parent / folder
        if package.exists():
            for file in sorted(package.glob(pattern)):
                digest.update(file.name.encode("utf-8"))
                digest.update(file.read_text(encoding="utf-8").replace("\r\n", "\n").encode("utf-8"))
    return digest.hexdigest()[:16]


def sign(path: Path, signer: str) -> str:
    """Writes the signature in the meta block: status pronta, signer, date, signed version and fingerprint. Only on a card at L4 without findings (L6, the real use, is not required)."""
    report, doc = lint(path)
    blocking = [f for f in report.findings if not f.warning and f.rule != "R18" and f.rule not in LEVEL_RULES["L6"]]
    if blocking:
        raise ValueError(f"la scheda ha {len(blocking)} violazioni: correggile prima di firmare")
    meta = doc.get("meta") or {}
    values = {
        "status": "pronta",
        "signed_by": signer,
        "signed_at": datetime.date.today().isoformat(),
        "signed_version": str(meta.get("version")),
        "signed_hash": fingerprint(path, doc),
    }
    text = path.read_text(encoding="utf-8")
    match = re.search(r"```yaml scheda:meta\r?\n(.*?)```", text, re.S)
    if match is None:
        raise ValueError("blocco scheda:meta non trovato")
    body = match.group(1)
    for key, value in values.items():
        line = f"{key}: {json.dumps(value, ensure_ascii=False)}"
        pattern = re.compile(rf"^{key}:[^\r\n]*", re.M)
        body = pattern.sub(lambda _: line, body, count=1) if pattern.search(body) else body.rstrip("\r\n") + "\n" + line + "\n"
    path.write_text(text[:match.start(1)] + body + text[match.end(1):], encoding="utf-8")
    return values["signed_hash"]


# Vocabulary of the executable scenarios (formalism §5.1): step → allowed keys.
STEP_KEYS = {
    "setup": {"capabilities", "history_table", "culture"},
    "model": {"agent", "replies"},
    "node": {"id", "results"},
    "mock": {"fail_next", "change", "vanish_after_calls"},
    "clock": {"advance_minutes"},
    "operator": {"writes", "clicks", "confirms", "capture"},
    "expect": {
        "state", "outcome", "error_code", "error_code_present", "route_kind", "pending_kind", "version", "actions", "options",
        "text_contains", "text_not_contains", "text_starts_with", "writes", "model_calls", "node_calls", "node_goal",
        "consumption_empty", "run_changed", "request_changed", "calls", "steps", "model_input",
    },
}
EXPECT_STATES = {"pending", "completed", "cancelled", "expired", "failed"}
PENDING_KINDS = {"approval", "choice", "none"}
NODE_RESULT_OUTCOMES = {"Verified", "Unverified", "LimitReached", "NoOutput"}
PLACEHOLDER = re.compile(r"\{([a-z_]+)\}")


def model_agents(doc: dict) -> set[str]:
    """Agent ids the scenarios may script: the models of the nodes of the capability and the platform agents."""
    agents: set[str] = set()
    for detail in (doc.get("node-details") or {}).values():
        model = (detail or {}).get("model") or {}
        if isinstance(model, dict):
            if "agent_id" in model:
                agents.add(model["agent_id"])
            for inner in model.values():
                if isinstance(inner, dict) and "agent_id" in inner:
                    agents.add(inner["agent_id"])
    agents.update(as_list((doc.get("test-hooks") or {}).get("platform_agents")))
    return agents


def all_strings(value) -> list[str]:
    """Every string inside a value, at any depth."""
    if isinstance(value, str):
        return [value]
    if isinstance(value, dict):
        return [s for item in value.values() for s in all_strings(item)]
    if isinstance(value, list):
        return [s for item in value for s in all_strings(item)]
    return []


def named_texts(value, found: dict | None = None) -> dict:
    """Every «name: text» pair of a block, at any depth: the codes of the notices and of the finals with their text."""
    found = {} if found is None else found
    if isinstance(value, dict):
        for key, item in value.items():
            if isinstance(item, str):
                found.setdefault(str(key), item)
            else:
                named_texts(item, found)
    elif isinstance(value, list):
        for item in value:
            named_texts(item, found)
    return found


CONSTRAINT_CODE = re.compile(r"→\s*(?:[A-Za-z]+\s+)*?([a-z][a-z0-9]*(?:-[a-z0-9]+)+|[A-Z][A-Za-z0-9]+)\s*$")

# Outcome names that say «data are missing»: a final they lead to should declare asks_input.
ASKING_OUTCOME = re.compile(r"^(NeedsInput|Ask[A-Z]\w*|Missing\w*)$")


def slot_names(detail: dict) -> list[str]:
    """The fields an I node puts together (node-details.<id>.slots): a name or { name, empty }."""
    return [str(s.get("name") if isinstance(s, dict) else s) for s in as_list(detail.get("slots"))]


def check_input_requests(report: "Report", doc: dict, nodes: dict, edges: list, finals: dict, details: dict) -> None:
    """R25: a final that asks the operator for data names the I node that reads the answer, the beginning of its text (the platform recognizes the question with it) and the slots."""
    texts = all_strings(doc.get("texts"))
    schemas = doc.get("schemas") or {}
    for fid, final in finals.items():
        asks = final.get("asks_input")
        where = f"finals/{fid}"
        if asks is None:
            if (doc.get("meta") or {}).get("input_requests_declared") is True:
                report.add("R25", where, "il finale non dichiara se chiede dati all'operatore: asks_input con nodo e prefissi, oppure asks_input: none (meta.input_requests_declared)")
            continue
        if asks == "none":
            continue
        node = nodes.get(asks.get("node"))
        if node is None or node.get("type") != "I":
            report.add("R25", where, f"asks_input.node: {asks.get('node')} non è un nodo I")
            continue
        for prefix in as_list(asks.get("prefixes")):
            if not any(t.strip().startswith(str(prefix)) for t in texts):
                report.add("R25", where, f"il prefisso «{prefix}» non inizia nessun testo della sezione texts")
        slots = slot_names(details.get(asks["node"]) or {})
        if not slots:
            report.add("R25", where, f"il nodo {asks['node']} non dichiara slots: i campi che la piattaforma mette insieme tra la richiesta precedente e la risposta")
            continue
        detail = details.get(asks["node"]) or {}
        known = field_names(detail.get("model_output") or detail.get("output"), schemas)
        for slot in slots:
            if known is not None and slot not in known:
                report.add("R25", where, f"slot {slot} non è un campo del contratto del modello del nodo {asks['node']} (model_output, altrimenti output)")

    # A final reached by an outcome that says «data are missing» and that does not declare it is probably an omission.
    for edge in edges:
        final = edge.get("final")
        if edge.get("to") == "END" and final in finals and "asks_input" not in finals[final] and ASKING_OUTCOME.match(str(edge.get("outcome", ""))):
            report.add("R25", f"finals/{final}", f"raggiunto dall'esito {edge.get('outcome')}: se chiede dati all'operatore dichiara asks_input (continuazione di una richiesta)", warning=True)


def check_continuation_scenarios(report: "Report", finals: dict, scenarios: list) -> None:
    """R26: for every final that asks for data a scenario shows the operator answering with only a part (covers.continuation), in at least two turns."""
    asking = {fid for fid, f in finals.items() if isinstance(f.get("asks_input"), dict)}
    covered: dict[str, list] = {}
    for s in scenarios:
        for fid in as_list((s.get("covers") or {}).get("continuation")):
            covered.setdefault(fid, []).append(s)
            if fid not in asking:
                report.add("R26", f"scenarios/{s.get('id')}", f"continuation: {fid} non è un finale che chiede dati (asks_input)")
    for fid in sorted(asking):
        proving = covered.get(fid, [])
        if not proving:
            report.add("R26", f"finals/{fid}", "nessuno scenario prova la continuazione (covers.continuation)")
            continue
        for s in proving:
            turns = sum(1 for step in as_list(s.get("run")) if isinstance(step, dict) and "operator" in step)
            if s.get("executable") is False or turns < 2:
                report.add("R26", f"scenarios/{s.get('id')}", "uno scenario di continuazione è eseguibile e ha almeno due turni dell'operatore")

def _bare(text: str) -> str:
    """A text without the markdown bars and the spaces at its sides: the header of a table starts with «| »."""
    return str(text).strip().lstrip("|").strip()


def check_follow_ups(report: "Report", doc: dict, nodes: dict, finals: dict, details: dict, scenarios: list) -> None:
    """R28 and R29 (rule C4): a completed answer that the operator can follow up («e XYZ999?») names the I node that reads the follow-up, the beginning of its text (the platform recognizes the answer in the
    history with it: the final is one of descriptor.history_text, so its text is kept) and the slots; a scenario shows the follow-up in two turns (covers.follow_up)."""
    meta = doc.get("meta") or {}
    descriptor = doc.get("descriptor") if isinstance(doc.get("descriptor"), dict) else {}
    kept = set(as_list(descriptor.get("history_text")))
    texts = [_bare(t) for t in all_strings(doc.get("texts"))]
    schemas = doc.get("schemas") or {}
    following: set[str] = set()
    for fid, final in finals.items():
        follow = final.get("follow_up")
        where = f"finals/{fid}"
        asks = isinstance(final.get("asks_input"), dict)
        if follow is None:
            if meta.get("follow_ups_declared") is True and final.get("state") == "completed" and not final.get("error_code") and not asks:
                report.add("R28", where, "la risposta conclusa non dichiara se si può seguire: follow_up con nodo e prefissi, oppure follow_up: none (meta.follow_ups_declared)")
            continue
        if follow == "none":
            continue
        following.add(fid)
        if final.get("state") != "completed" or final.get("error_code"):
            report.add("R28", where, "solo una risposta conclusa senza errore si può seguire")
        if asks:
            report.add("R28", where, "una domanda di dati si continua già con asks_input (regola C1): follow_up è delle risposte")
        if fid not in kept:
            report.add("R28", where, "il testo della risposta deve stare nella cronologia perché la piattaforma la riconosca: il finale è tra descriptor.history_text")
        node = nodes.get(follow.get("node"))
        if node is None or node.get("type") != "I":
            report.add("R28", where, f"follow_up.node: {follow.get('node')} non è un nodo I")
            continue
        for prefix in as_list(follow.get("prefixes")):
            if not any(t.startswith(_bare(prefix)) for t in texts):
                report.add("R28", where, f"il prefisso «{prefix}» non inizia nessun testo della sezione texts")
        slots = slot_names(details.get(follow["node"]) or {})
        if not slots:
            report.add("R28", where, f"il nodo {follow['node']} non dichiara slots: i campi che la piattaforma mette insieme tra la richiesta precedente e il seguito")
            continue
        detail = details.get(follow["node"]) or {}
        known = field_names(detail.get("model_output") or detail.get("output"), schemas)
        for slot in slots:
            if known is not None and slot not in known:
                report.add("R28", where, f"slot {slot} non è un campo del contratto del modello del nodo {follow['node']}")

    covered: dict[str, list] = {}
    for s in scenarios:
        for fid in as_list((s.get("covers") or {}).get("follow_up")):
            covered.setdefault(fid, []).append(s)
            if fid not in following:
                report.add("R29", f"scenarios/{s.get('id')}", f"follow_up: {fid} non è una risposta che si può seguire (follow_up nel finale)")
    for fid in sorted(following):
        proving = covered.get(fid, [])
        if not proving:
            report.add("R29", f"finals/{fid}", "nessuno scenario prova il seguito (covers.follow_up)")
            continue
        for s in proving:
            turns = sum(1 for step in as_list(s.get("run")) if isinstance(step, dict) and "operator" in step)
            if s.get("executable") is False or turns < 2:
                report.add("R29", f"scenarios/{s.get('id')}", "uno scenario di seguito è eseguibile e ha almeno due turni dell'operatore")


STEP_CODE = re.compile(r"^[a-z][a-z0-9]*(-[a-z0-9]+)*$")
STEP_KINDS = {"agent", "tool", "check", "workflow"}
WAITING_STEPS = ("approval", "operator-input")

# The notices and the texts of the platform a card can say in its own words (texts.<lang>.notices): the others are not known to the platform.
NOTICE_OVERRIDES = {
    "not_understood", "choose_an_option", "text_does_not_confirm", "corrections_exhausted", "edits_exhausted", "stale_version",
    "stale_answer", "run_expired", "failed", "unclear",
}
# What a scenario can say it proves (covers.conversation): the conversational behaviours of the platform (rule C5) and the reading of the table of the analysis (rule C6).
CONVERSATION_CODES = {
    "not_understood", "text_does_not_confirm", "corrections_exhausted", "edits_exhausted", "stale_answer", "expired",
    "table_pointer", "table_thousands", "provenance",
}
# A verifier that checks where a value the model «copied» came from: «<value>-not-in-message», «<value>-not-in-sources».
PROVENANCE_CODE = re.compile(r"-not-in-(message|sources)$")


def source_names(detail: dict) -> set[str]:
    """The names of the sources an I node reads (node-details.<id>.sources): a name or { name, trust }."""
    return {str(s.get("name") if isinstance(s, dict) else s) for s in as_list(detail.get("sources"))}


def check_conversation(report: "Report", doc: dict, nodes: dict, details: dict, scenarios: list) -> None:
    """R30, R31 and R32 (rules C5 and C6). The platform owns the conversational behaviour (notices, a text for an answer that arrives late or after the wait expired, an example for a request that is not clear,
    the reading of the table of the analysis with the check of where a value came from): the card gives only what is its own and proves it with scenarios. With meta.conversation_declared the findings are errors
    (obligatory for the new cards); without it they are warnings, so the cards born before the rule keep their level."""
    strict = (doc.get("meta") or {}).get("conversation_declared") is True

    def add(rule: str, where: str, message: str) -> None:
        report.add(rule, where, message, warning=not strict)

    has_wait = any(n.get("type") == "H" for n in nodes.values())
    has_effect = any(n.get("type") == "E" for n in nodes.values())
    has_approval = any(n.get("type") == "H" and n.get("kind") == "approval" for n in nodes.values())

    # R30 – the texts of the capability: an example of a request (always) and what was not done when a run stops without doing its action (when it has waits or an effect)
    texts = doc.get("texts") if isinstance(doc.get("texts"), dict) else {}
    for lang in ("it", "en"):
        block = texts.get(lang) if isinstance(texts.get(lang), dict) else {}
        if not str(block.get("example_message") or "").strip():
            add("R30", f"texts/{lang}", "manca example_message: un esempio di messaggio che la capability capisce; la piattaforma lo mostra quando la richiesta non è chiara")
        if (has_wait or has_effect) and not str(block.get("nothing_done") or "").strip():
            add("R30", f"texts/{lang}", "manca nothing_done: la frase che dice cosa non è stato fatto quando il run si ferma (attesa scaduta, errore): la piattaforma la compone nei suoi testi")
        notices = block.get("notices")
        if notices is not None and not isinstance(notices, dict):
            add("R30", f"texts/{lang}/notices", "notices è una mappa codice → testo")
        for code in (notices or {}) if isinstance(notices, dict) else []:
            if code not in NOTICE_OVERRIDES:
                add("R30", f"texts/{lang}/notices/{code}", f"avviso sconosciuto alla piattaforma: i codici sono {sorted(NOTICE_OVERRIDES)}")

    # R31 – every I node reads the message, the last exchange and the table of the analysis (every vertical agent has the Analytics domain), and the code checks what the model says it copied
    reads_table: list[str] = []
    for nid, node in nodes.items():
        if node.get("type") != "I":
            continue
        detail = details.get(nid) or {}
        names = source_names(detail)
        if "history_table" in names:
            reads_table.append(nid)
        elif not str(detail.get("history_table_not_applicable") or "").strip():
            add("R31", f"node-details/{nid}", "l'I non dichiara la fonte history_table: la tabella dell'ultima analisi può sempre esserci; se il nodo non legge nulla da lì dichiara history_table_not_applicable con il motivo")
        if "message" not in names:
            add("R31", f"node-details/{nid}", "l'I non dichiara la fonte message (il messaggio dell'operatore)")
        codes = [str(v.get("code")) for v in as_list(detail.get("verifier")) if isinstance(v, dict) and v.get("code")]
        if not any(PROVENANCE_CODE.search(c) for c in codes) and not str(detail.get("provenance_not_applicable") or "").strip():
            add("R31", f"node-details/{nid}", "nessun verificatore controlla la provenienza (un codice che finisce con -not-in-message o -not-in-sources): il modello non possiede un valore che dice di aver copiato; se il nodo non copia valori dichiara provenance_not_applicable con il motivo")

    # R32 – what the scenarios must prove
    proven: dict[str, list] = {}
    for s in scenarios:
        for code in as_list((s.get("covers") or {}).get("conversation")):
            proven.setdefault(str(code), []).append(s)
            if code not in CONVERSATION_CODES:
                add("R32", f"scenarios/{s.get('id')}", f"covers.conversation: {code} non è un comportamento noto ({sorted(CONVERSATION_CODES)})")
            if s.get("executable") is False:
                add("R32", f"scenarios/{s.get('id')}", "uno scenario che prova un comportamento colloquiale è eseguibile")
    required: dict[str, str] = {}
    if has_wait:
        required["not_understood"] = "una risposta non capita in un'attesa: la domanda torna con un avviso, mai uguale e muta"
    if has_approval:
        required["text_does_not_confirm"] = "un testo scritto sulla conferma: non conferma e lo dice"
        required["stale_answer"] = "una seconda conferma della stessa richiesta: non cambia nulla e lo dice"
    if has_wait or has_effect:
        required["expired"] = "una risposta dopo la scadenza dell'attesa: lo dice e dice cosa fare"
    if reads_table:
        required["table_pointer"] = f"una riga della tabella dell'analisi indicata a parole (nodo {', '.join(reads_table)}): il codice legge la cella"
    for code, what in required.items():
        if code not in proven:
            add("R32", "scenarios", f"nessuno scenario prova {code} (covers.conversation): {what}")
    for sid in {str(s.get("id")) for ss in proven.values() for s in ss}:
        scenario = next(s for ss in proven.values() for s in ss if str(s.get("id")) == sid)
        if any(c in as_list((scenario.get("covers") or {}).get("conversation")) for c in ("table_pointer", "table_thousands", "provenance")):
            if not any(isinstance(step, dict) and isinstance(step.get("setup"), dict) and "history_table" in step["setup"] for step in as_list(scenario.get("run"))):
                add("R32", f"scenarios/{sid}", "uno scenario che prova la lettura della tabella dichiara setup: { history_table: .. }")


def has_names(value) -> bool:
    """A name or text in both languages: { it: "...", en: "..." } with both not empty."""
    return isinstance(value, dict) and all(isinstance(value.get(lang), str) and value.get(lang).strip() for lang in ("it", "en"))


def check_steps(report: "Report", doc: dict, nodes: dict, scenarios: list) -> None:
    """R27: the steps the chat shows (rule C3). Every node has an entry of the steps block (or «none» when it has no executor of its own): a stable code in kebab-case, a kind from the closed list
    and the name in both languages, with the notes of its outcomes in both languages; every H has the waiting step of the platform (approval for an approval, operator-input for the others).
    The expectations `steps` of the scenarios name only codes the card declares."""
    block = doc.get("steps")
    if not isinstance(block, dict):
        report.add("R27", "steps", "manca il blocco steps: i passi che la chat mostra (codice, tipo e nomi it/en di ogni nodo, passi di attesa)")
        return

    waiting = block.get("waiting") or {}
    needed = {"approval" if n.get("kind") == "approval" else "operator-input" for n in nodes.values() if n.get("type") == "H"}
    for code in sorted(needed):
        if not has_names(waiting.get(code)):
            report.add("R27", f"steps/waiting/{code}", "il passo di attesa non ha il nome in italiano e in inglese")
    for code in waiting:
        if code not in WAITING_STEPS:
            report.add("R27", f"steps/waiting/{code}", f"passo di attesa sconosciuto: solo {', '.join(WAITING_STEPS)}")
        elif code not in needed:
            report.add("R27", f"steps/waiting/{code}", "nessun nodo H aspetta a questo passo")

    entries = block.get("nodes") or {}
    codes: dict[str, str] = {}
    for nid, node in nodes.items():
        entry = entries.get(nid)
        where = f"steps/nodes/{nid}"
        if entry is None:
            report.add("R27", where, "il nodo non ha un passo: dichiaralo oppure scrivi none se non ha un executor suo")
            continue
        if entry == "none":
            continue
        if not isinstance(entry, dict):
            report.add("R27", where, "un passo è un oggetto { code, kind, name, notes } oppure none")
            continue
        code = str(entry.get("code", ""))
        if not STEP_CODE.match(code):
            report.add("R27", where, f"codice «{code}» non valido: minuscole e trattini, per esempio intake")
        elif code in codes:
            report.add("R27", where, f"codice «{code}» già usato dal nodo {codes[code]}: un passo ha un codice solo")
        else:
            codes[code] = nid
        if entry.get("kind") not in STEP_KINDS:
            report.add("R27", where, f"tipo «{entry.get('kind')}» non è tra {', '.join(sorted(STEP_KINDS))}")
        if not has_names(entry.get("name")):
            report.add("R27", where, "il nome non è in italiano e in inglese")
        notes = entry.get("notes") or {}
        for key, note in notes.items():
            if not has_names(note):
                report.add("R27", f"{where}/notes/{key}", "la nota dell'esito non è in italiano e in inglese")
        missing = [o for o in as_list(node.get("outcomes")) if isinstance(o, str) and o not in notes]
        if missing:
            report.add("R27", where, f"esiti senza nota: {', '.join(missing)} (il passo mostra l'esito del nodo)", warning=True)
    for nid in entries:
        if nid not in nodes:
            report.add("R27", f"steps/nodes/{nid}", "passo di un nodo che non esiste")

    declared = set(codes) | set(waiting)
    for s in scenarios:
        for step in as_list(s.get("run")):
            expect = step.get("expect") if isinstance(step, dict) else None
            for code in as_list(((expect or {}).get("steps") or {}).get("codes")):
                if code not in declared:
                    report.add("R27", f"scenarios/{s.get('id')}", f"expect.steps.codes cita «{code}», che il blocco steps non dichiara")


def check_violated_constraints(report: "Report", doc: dict, scenarios: list) -> None:
    """R20: a constraint is proved only by a scenario where the input breaks it (for example the R node proposes what is forbidden) and the code must stop it."""
    by_id = {s.get("id"): s for s in scenarios}
    texts = named_texts(doc.get("texts"))
    for rule in as_list(doc.get("rules")):
        if "constraint" not in as_list(rule.get("kind")):
            continue
        rid = rule.get("id", "?")
        where = f"rules/{rid}"
        violated = as_list(rule.get("violated_in"))
        if not violated:
            report.add("R20", where, "un vincolo dichiara violated_in: gli scenari in cui l'ingresso lo viola e il codice lo deve fermare")
            continue
        expects: list[str] = []
        expected_strings: list[str] = []
        for sid in violated:
            s = by_id.get(sid)
            if s is None:
                report.add("R20", where, f"violated_in: {sid} non è uno scenario")
                continue
            if s.get("executable") is False:
                report.add("R20", where, f"violated_in: {sid} non è eseguibile, quindi non prova il vincolo")
                continue
            if rid not in as_list((s.get("covers") or {}).get("rules")):
                report.add("R20", where, f"violated_in: {sid} non dichiara {rid} in covers.rules")
            expects += [json.dumps(plain(step["expect"]), ensure_ascii=False) for step in as_list(s.get("run")) if isinstance(step, dict) and "expect" in step]
            expected_strings += [v for step in as_list(s.get("run")) if isinstance(step, dict) and "expect" in step for v in all_strings(step["expect"])]
        # The code the constraint produces (after the last arrow) should be seen by an expectation: as such, or through the text it names.
        match = CONSTRAINT_CODE.search(str((rule.get("where") or {}).get("constraint", "")))
        if match and expects:
            code = match.group(1)
            text = texts.get(code, "")
            seen = any(code in e for e in expects) or (text != "" and any(len(v) >= 15 and v in text for v in expected_strings))
            if not seen:
                report.add("R20", where, f"nessuna attesa degli scenari di violated_in controlla «{code}», l'effetto del vincolo", warning=True)


def check_executable_scenarios(report: "Report", doc: dict, nodes: dict, scenarios: list, finals: dict, mocks: dict) -> None:

    fixtures = doc.get("fixtures") or {}
    models = fixtures.get("models") or {}
    proposals = fixtures.get("proposals") or {}
    tables = fixtures.get("tables") or {}
    mocks = {name: m for name, m in mocks.items() if isinstance(m, dict)}
    agents = model_agents(doc)
    reasoning_nodes = {nid for nid, n in nodes.items() if n.get("type") == "R"}

    for s in scenarios:
        sid = s.get("id", "?")
        where = f"scenarios/{sid}"
        if s.get("executable") is False:
            report.add("R19", where, f"non eseguibile: {s.get('reason')}", warning=True)
            continue
        run = as_list(s.get("run"))
        if not run:
            report.add("R19", where, "scenario senza run e senza executable: false")
            continue
        captured: set[str] = set()
        expects = 0
        for index, step in enumerate(run, start=1):
            at = f"{where}/run/{index}"
            if not isinstance(step, dict) or len(step) != 1:
                report.add("R19", at, "ogni passo ha una sola chiave")
                continue
            (kind, body), = step.items()
            if kind not in STEP_KEYS:
                report.add("R19", at, f"passo «{kind}» non è nel vocabolario")
                continue
            body = body or {}
            allowed = STEP_KEYS[kind]
            for key in body:
                if key not in allowed:
                    report.add("R19", at, f"«{key}» non è ammesso nel passo {kind}")
            if kind == "mock":
                check_mock_step(report, at, body, mocks)
            if kind == "setup" and "history_table" in body and body["history_table"] not in tables:
                report.add("R19", at, f"tabella {body['history_table']} non dichiarata nelle fixture")
            if kind == "model":
                if body.get("agent") not in agents:
                    report.add("R19", at, f"agente {body.get('agent')} non è un modello della capability né un agente di piattaforma")
                for reply in as_list(body.get("replies")):
                    check_reply(report, at, reply, models)
            if kind == "node":
                if body.get("id") not in reasoning_nodes:
                    report.add("R19", at, f"{body.get('id')} non è un nodo R")
                for result in as_list(body.get("results")):
                    if result.get("outcome") not in NODE_RESULT_OUTCOMES:
                        report.add("R19", at, f"esito del nodo {result.get('outcome')} non ammesso")
                    if result.get("outcome") == "NoOutput" and "output" in result:
                        report.add("R19", at, "un risultato NoOutput non ha uscita")
                    if result.get("outcome") != "NoOutput" and result.get("output") not in proposals:
                        report.add("R19", at, f"uscita {result.get('output')} non dichiarata nelle fixture")
            if kind == "operator":
                actions = [k for k in ("writes", "clicks", "confirms") if k in body]
                if len(actions) != 1:
                    report.add("R19", at, "un passo operator fa una sola cosa: writes, clicks o confirms")
                target = body.get("confirms")
                if target is not None and target != "last" and target not in captured:
                    report.add("R19", at, f"confirms «{target}»: nessun passo precedente l'ha catturato")
                if "capture" in body:
                    captured.add(body["capture"])
            if kind == "expect":
                expects += 1
                if "state" in body and body["state"] not in EXPECT_STATES:
                    report.add("R19", at, f"stato {body['state']} non ammesso")
                if "pending_kind" in body and body["pending_kind"] not in PENDING_KINDS:
                    report.add("R19", at, f"pending_kind {body['pending_kind']} non ammesso")
                if "outcome" in body and body["outcome"] not in finals:
                    report.add("R19", at, f"esito {body['outcome']} non è uno stato finale")
                for agent in (body.get("model_calls") or {}):
                    if agent not in agents:
                        report.add("R19", at, f"model_calls: agente {agent} sconosciuto")
                if "model_input" in body:
                    mi = body["model_input"] if isinstance(body["model_input"], dict) else {}
                    if mi.get("agent") not in agents:
                        report.add("R19", at, f"model_input: agente {mi.get('agent')} sconosciuto")
                    if not (isinstance(mi.get("call"), int) and mi["call"] >= 1):
                        report.add("R19", at, "model_input: call è un numero da 1 in su")
                    if not (mi.get("contains") or mi.get("not_contains")):
                        report.add("R19", at, "model_input: contains o not_contains")
                for nid in (body.get("node_calls") or {}):
                    if nid not in reasoning_nodes:
                        report.add("R19", at, f"node_calls: {nid} non è un nodo R")
                for tool, count in (body.get("calls") or {}).items():
                    if tool not in mocks:
                        report.add("R19", at, f"calls: {tool} non ha uno strumento finto")
                    elif not isinstance(count, int) or count < 0:
                        report.add("R19", at, f"calls: {tool} vuole un numero da 0 in su")
                for tool, counts in (body.get("writes") or {}).items():
                    if "success" not in mocks.get(tool, {}):
                        report.add("R19", at, f"writes: {tool} non è uno strumento finto di scrittura")
                    elif not isinstance(counts, dict) or not all(isinstance(n, int) for n in counts.values()):
                        report.add("R19", at, f"writes: {tool} vuole {{ chiave: numero }}")
        if expects == 0:
            report.add("R19", where, "scenario senza attese (expect)")


def canonical(key) -> str:
    return str(key).strip().upper()


def check_mock_step(report: "Report", at: str, body: dict, mocks: dict) -> None:
    """R19 for a mock step: the tool has a mock, the forced answer exists, the key has an answer, the changed fields are fields of the answer."""
    for command, args in body.items():
        args = args or {}
        tool = args.get("tool")
        mock = mocks.get(tool)
        if mock is None:
            report.add("R19", at, f"mock.{command}: {tool} non ha uno strumento finto")
            continue
        if command == "fail_next":
            if args.get("answer") not in (mock.get("forced") or {}):
                report.add("R19", at, f"fail_next: {args.get('answer')} non è tra le risposte forced di {tool}")
            continue
        key = args.get("key")
        answers = {canonical(k): v for k, v in (mock.get("answers") or {}).items()}
        if canonical(key) not in answers:
            report.add("R19", at, f"mock.{command}: {tool} non ha una risposta per {key}")
            continue
        if command == "change":
            fields = set((answers[canonical(key)] or {}).keys())
            changed = set((args.get("set") or {}).keys()) | set((args.get("increment") or {}).keys())
            if not changed:
                report.add("R19", at, "change senza set né increment")
            for name in sorted(changed - fields):
                report.add("R19", at, f"change: {name} non è un campo della risposta di {tool}")
        if command == "vanish_after_calls" and not (isinstance(args.get("calls"), int) and args["calls"] >= 0):
            report.add("R19", at, "vanish_after_calls: calls è un numero da 0 in su")


def check_mocks(report: "Report", path: Path, doc: dict) -> None:
    """R22: every domain tool has a mock in mock/, consistent with its signature."""
    tools = domain_tools(doc)
    schemas_block = doc.get("schemas") or {}
    mocks = load_mocks(path)
    validator = schema_validator("mockFile") if jsonschema is not None else None
    for name in sorted(set(mocks) - set(tools)):
        report.add("R22", f"mock/{name}", "strumento finto di uno strumento di dominio che la scheda non dichiara")
    valid = {n: m for n, m in mocks.items() if isinstance(m, dict)}

    def out_of(tool_name: str) -> set[str] | None:
        return field_names((tools.get(tool_name) or {}).get("out"), schemas_block)

    for name, tool in tools.items():
        where = f"mock/{name}"
        mock = mocks.get(name)
        if mock is None:
            report.add("R22", where, f"manca il file {mock_path(path, name).relative_to(path.parent).as_posix()}")
            continue
        if not isinstance(mock, dict):
            report.add("R22", where, str(mock))
            continue
        if validator is not None:
            for error in validator.iter_errors(mock):
                report.add("R22", where + "/" + "/".join(str(p) for p in error.absolute_path), error.message)
        inputs = set((tool.get("in") or {}).keys()) if isinstance(tool.get("in"), dict) else set()
        outputs = out_of(name)
        if mock.get("tool") != name:
            report.add("R22", where, f"tool: {mock.get('tool')} diverso dal nome del file")
        keys = mock.get("key") if isinstance(mock.get("key"), list) else [mock.get("key")]
        each = mock.get("each")
        item_names: set[str] | None = None
        if each is not None:
            # Read by list (formalism §5.2): one input field carries the list, the answer has one element for each value.
            if len(keys) != 1:
                report.add("R22", where, "each: la chiave è un solo campo d'ingresso, quello che porta l'elenco")
            into = each.get("into") if isinstance(each, dict) else None
            if outputs is not None and into not in outputs:
                report.add("R22", where, f"each/into: {into} non è un campo d'uscita")
            item_names = item_fields(tool.get("out"), into) if into else None
            if item_names is None:
                report.add("R22", where, f"each: l'uscita {into} non dichiara i campi degli elementi, nella forma «[ {{ campo: tipo, .. }} ] | null»")
            item_key = each.get("item_key") if isinstance(each, dict) else None
            if item_key and item_names is not None and item_key not in item_names:
                report.add("R22", where, f"each/item_key: {item_key} non è un campo degli elementi")
        else:
            for key_name in ("whole", "omit", "common"):
                if key_name in mock:
                    report.add("R22", where, f"{key_name} vale solo con each (lettura per elenco)")
        for key_field in keys:
            if key_field not in inputs:
                report.add("R22", where, f"key: {key_field} non è un campo d'ingresso")
        for answer_key in ((mock.get("answers") or {}) if len(keys) > 1 else {}):
            if len(str(answer_key).split("/")) != len(keys):
                report.add("R22", where, f"answers/{answer_key}: la chiave ha {len(str(answer_key).split('/'))} parti, i campi della chiave sono {len(keys)} (separate da «/»)")
        write = tool.get("kind") == "write"
        if write:
            if "success" not in mock:
                report.add("R22", where, "una scrittura ha success")
            if mock.get("idempotent_by") is not None and mock["idempotent_by"] not in inputs:
                report.add("R22", where, f"idempotent_by: {mock['idempotent_by']} non è un campo d'ingresso")
            if mock.get("missing") is not None:
                report.add("R22", where, "una scrittura non ha missing: una chiave senza risposta propria passa ai controlli")
        else:
            for key in ("checks", "success", "idempotent_by"):
                if key in mock:
                    report.add("R22", where, f"una lettura non ha {key}")
        missing = mock.get("missing")
        if each is not None:
            if "missing" in mock:
                report.add("R22", where, "con each la risposta per un valore senza voce è each.missing, l'elemento")
            element_missing = each.get("missing") if isinstance(each, dict) else None
            if isinstance(element_missing, dict) and item_names is not None:
                for extra in sorted(set(element_missing) - item_names):
                    report.add("R22", where, f"each/missing: {extra} non è un campo degli elementi")
        if isinstance(missing, dict):
            for placeholder in re.findall(r"\{([A-Za-z_][A-Za-z0-9_]*)\}", json.dumps(missing, ensure_ascii=False)):
                if placeholder not in inputs:
                    report.add("R22", where, f"missing: {{{placeholder}}} non è un campo d'ingresso")
        computed = set((mock.get("computed") or {}).keys())

        def fields_ok(answer, label: str, fields: set[str] | None = outputs) -> None:
            if isinstance(answer, dict) and fields is not None:
                for extra in sorted(set(answer) - fields):
                    report.add("R22", where, f"{label}: {extra} non è un campo d'uscita")

        if outputs is not None:
            for extra in sorted(computed - outputs):
                report.add("R22", where, f"computed: {extra} non è un campo d'uscita")
        if each is not None:
            for label, answer in (mock.get("whole") or {}).items():
                fields_ok(answer, f"whole/{label}")
            if isinstance(mock.get("common"), dict):
                fields_ok(mock["common"], "common")
                if isinstance(each, dict) and each.get("into") in mock["common"]:
                    report.add("R22", where, "common non porta l'elenco degli elementi: lo compone il motore")
        for key, answer in (mock.get("answers") or {}).items():
            fields_ok(answer, f"answers/{key}", item_names if each is not None else outputs)
            if isinstance(answer, dict) and computed & set(answer):
                report.add("R22", where, f"answers/{key}: {sorted(computed & set(answer))} è calcolato, non va scritto")
        for check in as_list(mock.get("checks")):
            fields_ok(check.get("answer"), "checks/answer")
            when = check.get("when") or {}
            for condition, args in when.items():
                if condition == "missing" and args not in valid:
                    report.add("R22", where, f"checks: missing {args} non ha uno strumento finto")
                if condition == "not_in":
                    for field in (args or {}):
                        if field not in inputs:
                            report.add("R22", where, f"checks: not_in {field} non è un campo d'ingresso")
                if condition in ("equals", "differs"):
                    other = (args or {}).get("tool")
                    if other not in valid:
                        report.add("R22", where, f"checks: {condition} cita {other}, che non ha uno strumento finto")
                    elif (fields := out_of(other)) is not None and (args or {}).get("field") not in fields:
                        report.add("R22", where, f"checks: {condition} {other}.{args.get('field')} non è un campo d'uscita")
                    if condition == "differs" and (args or {}).get("input") not in inputs:
                        report.add("R22", where, f"checks: differs input {args.get('input')} non è un campo d'ingresso")
        success = mock.get("success") or {}
        fields_ok(success.get("answer"), "success/answer")
        for effect in as_list(success.get("effects")):
            other = effect.get("tool")
            if other not in valid:
                report.add("R22", where, f"effects: {other} non ha uno strumento finto")
                continue
            fields = out_of(other)
            changed = set((effect.get("set") or {}).keys()) | set((effect.get("increment") or {}).keys())
            if fields is not None:
                for extra in sorted(changed - fields):
                    report.add("R22", where, f"effects: {extra} non è un campo d'uscita di {other}")
        for key, answer in (mock.get("forced") or {}).items():
            fields_ok(answer, f"forced/{key}")


def catalog_entries(path: Path) -> dict:
    """The entries of a domain catalog, by id."""
    entries = load_blocks(path, "catalogo").get("apis")
    return {e.get("id"): e for e in as_list(entries) if isinstance(e, dict)}


def lint_catalog(path: Path) -> Report:
    report = Report()
    entries = as_list(load_blocks(path, "catalogo").get("apis"))
    if jsonschema is not None:
        for error in schema_validator("catalog").iter_errors(entries):
            report.add("K1", "/".join(str(p) for p in error.absolute_path) or "(radice)", error.message)
    seen: set[str] = set()
    for entry in entries:
        eid = entry.get("id", "?")
        if eid in seen:
            report.add("K2", eid, "id ripetuto")
        seen.add(eid)
        card = entry.get("api_card")
        if entry.get("status") in ("in-change", "planned") and card and not (path.parent / "api" / f"{card}.api.md").exists():
            report.add("K2", eid, f"scheda API {card}.api.md non trovata")
    return report


def lint_api_card(path: Path) -> Report:
    report = Report()
    card = load_blocks(path, "api").get("card") or {}
    if jsonschema is not None:
        for error in schema_validator("apiCard").iter_errors(card):
            report.add("A1", "/".join(str(p) for p in error.absolute_path) or "(radice)", error.message)
    cid = card.get("id")
    if f"{cid}.api.md" != path.name:
        report.add("A2", "id", f"id {cid} diverso dal nome del file")
    catalog_file = path.parent.parent / "catalogo.md"
    entries = catalog_entries(catalog_file) if catalog_file.exists() else {}
    expected = "in-change" if card.get("status") == "change" else "planned"
    citing = [e for e in entries.values() if e.get("api_card") == cid]
    if not citing:
        report.add("A2", "catalogo", f"nessuna voce del catalogo ({catalog_file.name}) ha api_card: {cid}")
    elif not any(e.get("status") == expected for e in citing):
        report.add("A2", "catalogo", f"la voce del catalogo che la cita dovrebbe essere {expected}")
    if card.get("status") == "change" and (card.get("change") or {}).get("of") not in entries:
        report.add("A2", "change", f"change.of: {(card.get('change') or {}).get('of')} non è nel catalogo")
    for request in as_list(card.get("requested_by")):
        scheda = path.parent / str(request.get("card", ""))
        if not scheda.is_file():
            report.add("A3", "requested_by", f"scheda {request.get('card')} non trovata")
            continue
        tool = all_tools(load_blocks(scheda)).get(request.get("tool"))
        if tool is None or tool.get("api_card") != cid:
            report.add("A3", "requested_by", f"lo strumento {request.get('tool')} di {scheda.name} non cita questa scheda in api_card")
    if card.get("examples") and not (path.parent / card["examples"]).is_file():
        report.add("A3", "examples", f"file {card['examples']} non trovato")
    return report


def check_reply(report: "Report", at: str, reply, models: dict) -> None:
    if isinstance(reply, str):
        return
    if not isinstance(reply, dict) or "fixture" not in reply:
        report.add("R19", at, "una risposta è un testo o { fixture: nome, parametri }")
        return
    template = models.get(reply["fixture"])
    if template is None:
        report.add("R19", at, f"fixture {reply['fixture']} non dichiarata")
        return
    missing = set(PLACEHOLDER.findall(template)) - set(reply)
    if missing:
        report.add("R19", at, f"fixture {reply['fixture']}: mancano i parametri {sorted(missing)}")


def render_reply(reply, models: dict) -> str:
    if isinstance(reply, str):
        return reply
    template = models[reply["fixture"]]
    return PLACEHOLDER.sub(lambda m: str(reply.get(m.group(1), m.group(0))), template)


def export_scenarios(path: Path) -> dict:
    """The executable scenarios with the fixtures resolved: what the oracle reads."""
    doc = load_blocks(path)
    fixtures = doc.get("fixtures") or {}
    models = fixtures.get("models") or {}
    proposals = fixtures.get("proposals") or {}
    tables = fixtures.get("tables") or {}
    hooks = doc.get("test-hooks") or {}
    exported = []
    for s in as_list(doc.get("scenarios")):
        if s.get("executable") is False:
            continue
        steps = []
        for step in as_list(s.get("run")):
            (kind, body), = step.items()
            body = dict(body or {})
            if kind == "model":
                body["replies"] = [render_reply(r, models) for r in as_list(body.get("replies"))]
            if kind == "node":
                body["results"] = [{**r, "output": proposals[r["output"]]} if "output" in r else dict(r) for r in as_list(body.get("results"))]
            if kind == "setup" and "history_table" in body:
                body["history_table"] = tables[body["history_table"]]
            steps.append({kind: body})
        exported.append({"id": s["id"], "title": s.get("title"), "covers": s.get("covers"), "run": steps})
    meta = doc.get("meta") or {}
    return {
        "capability": meta.get("capability"),
        "agent": meta.get("agent"),
        "workflow_id": meta.get("workflow_id"),
        "scheda_version": str(meta.get("version")),
        "signed_hash": meta.get("signed_hash"),
        "default_capabilities": as_list(hooks.get("default_capabilities")),
        "platform_agents": as_list(hooks.get("platform_agents")),
        "test_hooks": plain({k: v for k, v in hooks.items() if k not in ("default_capabilities", "platform_agents")}),
        "mocks": {name: mock for name, mock in load_mocks(path).items() if isinstance(mock, dict)},
        "scenarios": exported,
    }


def cell(value) -> str:
    """A text for a cell of a Markdown table."""
    return str(value).replace("|", "\\|").replace("\n", " ").strip()


def summarize_mock_value(value) -> str:
    """A short description of one answer of a mock: scalars as written, lists and mappings by size."""
    if isinstance(value, dict):
        parts = []
        for key, item in value.items():
            if isinstance(item, list):
                parts.append(f"{key}: {len(item)} element{'o' if len(item) == 1 else 'i'}")
            elif isinstance(item, dict):
                parts.append(f"{key}: {{{', '.join(f'{k}={v}' for k, v in item.items())}}}")
            else:
                parts.append(f"{key}: {'assente' if item is None else item}")
        return "; ".join(parts)
    return str(value)


def describe_expect(body: dict) -> list[str]:
    """What an operator can check by hand in an `expect` step; the internal counters (calls of models and nodes, versions) are left out."""
    parts = []
    if "state" in body:
        parts.append(f"stato `{body['state']}`")
    if body.get("outcome"):
        parts.append(f"esito `{body['outcome']}`")
    if body.get("error_code"):
        parts.append(f"codice d'errore `{body['error_code']}`")
    if body.get("pending_kind") and body["pending_kind"] != "none":
        parts.append(f"in attesa di `{body['pending_kind']}`")
    if body.get("actions"):
        parts.append("azioni disponibili: " + ", ".join(f"`{a}`" for a in as_list(body["actions"])))
    if body.get("options"):
        parts.append("opzioni: " + ", ".join(f"`{a}`" for a in as_list(body["options"])))
    if body.get("text_starts_with"):
        parts.append(f"il testo inizia con «{body['text_starts_with']}»")
    for text in as_list(body.get("text_contains")):
        parts.append(f"il testo contiene «{text}»")
    for text in as_list(body.get("text_not_contains")):
        parts.append(f"il testo NON contiene «{text}»")
    for tool, per_key in (body.get("writes") or {}).items():
        for key, count in (per_key or {}).items():
            parts.append(f"scritture `{tool}` su {key}: {count}")
    return parts


def describe_scenario(scenario: dict, models: dict | None = None) -> tuple[list[str], list[str], list[str], str]:
    """The steps of the operator, what to expect, what the test makes the models say, and how the scenario can be tried by hand."""
    models = models or {}
    steps: list[str] = []
    expects: list[str] = []
    scripted: list[str] = []
    needs: set[str] = set()
    for step in as_list(scenario.get("run")):
        (kind, body), = step.items()
        body = body or {}
        if kind == "model":
            for reply in as_list(body.get("replies")):
                shown = render_reply(reply, models) if isinstance(reply, str) or reply.get("fixture") in models else json.dumps(reply, ensure_ascii=False)
                scripted.append(f"`{body.get('agent')}`: {cell(shown)[:140]}")
                if not shown.lstrip().startswith(("{", "[")):
                    needs.add("RISPOSTA NON VALIDA DEL MODELLO")
        elif kind == "node":
            for result in as_list(body.get("results")):
                scripted.append(f"nodo {body.get('id')}: {result.get('outcome')}" + (f" ({result['output']})" if result.get("output") else ""))
        elif kind == "operator":
            if "writes" in body:
                steps.append(f"scrive «{body['writes']}»")
            if body.get("confirms"):
                steps.append("clic su **Conferma**")
            if "clicks" in body:
                steps.append(f"clic su `{body['clicks']}`")
        elif kind == "expect":
            parts = describe_expect(body)
            if parts:
                expects.append("; ".join(parts))
        elif kind == "setup":
            if "history_table" in body:
                needs.add("una tabella di Analytics nella cronologia")
            if "capabilities" in body:
                needs.add("capability abilitate: " + ", ".join(as_list(body["capabilities"])))
        elif kind in ("mock", "clock"):
            needs.add("COMANDA IL FINTO O L'OROLOGIO")
    if scenario.get("executable") is False:
        how = "solo modello vero o test automatici: " + cell(scenario.get("reason", "")).strip()
    elif "COMANDA IL FINTO O L'OROLOGIO" in needs:
        how = "non a mano: il test impone un errore, un cambio dei dati o il passare del tempo al finto"
    elif "RISPOSTA NON VALIDA DEL MODELLO" in needs:
        how = "non a mano: il test fa rispondere il modello con un testo che non è JSON (guasto simulato)"
    else:
        how = "a mano" + ("; l'esito vale se il modello vero legge come il modello del test" if scripted else "")
        if needs:
            how += "; serve " + "; ".join(sorted(needs))
    return steps, expects, scripted, how


def export_manual_guide(path: Path) -> str:
    """The guide for the manual try of one capability (Markdown): data of the mocks, outcomes and scenarios, all taken from the card."""
    doc = load_blocks(path)
    meta = doc.get("meta") or {}
    descriptor = doc.get("descriptor") or {}
    text = path.read_text(encoding="utf-8")
    out = [
        f"# Prova manuale – {descriptor.get('label', meta.get('capability'))}",
        "",
        f"> Generato da `scheda_lint.py --export-manual-guide` dalla scheda `{path.name}` (capability `{meta.get('capability')}`, versione {meta.get('version')}, impronta {meta.get('signed_hash') or 'non firmata'}). **Non si modifica a mano**: si corregge la scheda e si rigenera. Le parti comuni a tutte le capability (limiti dell'ambiente, instradamento, dove guardare) sono in `Docs/NetaCreditAgent-ProvaManuale.md`.",
        "",
        "## Come si sceglie",
        f"- Scelta esplicita: «{descriptor.get('label')}: …» (alias `{descriptor.get('alias')}`).",
        f"- Frase libera, per esempio: «{descriptor.get('example_request', '')}» (destinazione del classificatore `{descriptor.get('scope_destination')}`).",
        "",
        "## Dati finti",
        "Gli strumenti di dominio rispondono con questi dati (sorgente: cartella `mock/` della scheda). Una chiave che non è in elenco riceve la risposta «mancante» dello strumento.",
        "",
    ]
    for name, mock in sorted(load_mocks(path).items()):
        if not isinstance(mock, dict):
            continue
        key = mock.get("key")
        out += [f"### `{name}`", f"Chiave: `{', '.join(key) if isinstance(key, list) else key}`." if key else "Senza chiave.", ""]
        out += ["| Chiave | Risposta |", "|---|---|"]
        for answer_key, value in (mock.get("answers") or {}).items():
            out.append(f"| `{answer_key}` | {cell(summarize_mock_value(value))} |")
        if "missing" in mock:
            out.append(f"| (chiave assente) | {cell(summarize_mock_value(mock['missing']))} |")
        if isinstance(mock.get("each"), dict):
            # Read by list: the answer has one element for each code; some codes change the whole answer or give no element.
            if isinstance(mock["each"].get("missing"), dict):
                out.append(f"| (codice senza voce) | {cell(summarize_mock_value(mock['each']['missing']))} |")
            for code, whole in (mock.get("whole") or {}).items():
                out.append(f"| `{code}` (risposta intera) | {cell(summarize_mock_value(whole))} |")
            for code in as_list(mock.get("omit")):
                out.append(f"| `{code}` | la fonte non dà l'elemento di questo codice |")
        out.append("")
    match = re.search(r"^##\s+\d+\.\s+Dati dimostrativi\s*\n(.*?)(?=^##\s)", text, re.S | re.M)
    if match:
        out += ["## Dati dimostrativi (dalla scheda)", match.group(1).strip(), ""]
    finals = as_list(doc.get("finals"))
    if finals:
        out += ["## Esiti possibili", "", "| Esito | Scrive? | Stato | Codice d'errore | Testo |", "|---|---|---|---|---|"]
        for final in finals:
            out.append(f"| `{final.get('id')}` | {cell(final.get('wrote'))} | {cell(final.get('state'))} | {cell(final.get('error_code') or '')} | {cell(final.get('text'))} |")
        out.append("")
    out += [
        "## Scenari",
        "Dagli scenari della scheda: ciò che l'operatore scrive o clicca, ciò che il test fa dire al modello e al nodo di ragionamento (per sapere come deve leggere il modello vero perché l'esito valga) e ciò che deve vedere. Con un modello vero il testo può differire in ciò che il modello propone (motivi, canale): contano esito, codice d'errore, stato e i valori ricalcolati dal codice.",
        "",
        "| Scenario | Cosa si prova | L'operatore | Il test fa rispondere | Atteso | Come provarlo |",
        "|---|---|---|---|---|---|",
    ]
    models = (doc.get("fixtures") or {}).get("models") or {}
    for scenario in as_list(doc.get("scenarios")):
        steps, expects, scripted, how = describe_scenario(scenario, models)
        out.append(
            f"| {scenario.get('id')} | {cell(scenario.get('title'))} | {cell(' → '.join(steps)) or '—'} | {cell('; '.join(scripted)) or '—'} | {cell(' → '.join(f'({i}) {e}' for i, e in enumerate(expects, 1))) or '—'} | {how} |"
        )
    out.append("")
    return "\n".join(out)


def instruction_refs(value) -> list[str]:
    if isinstance(value, str):
        return [value]
    if isinstance(value, dict):
        return [v for v in value.values() if isinstance(v, str)]
    return []


def strongly_connected(graph: dict[str, set[str]]) -> list[set[str]]:
    index: dict[str, int] = {}
    low: dict[str, int] = {}
    stack: list[str] = []
    on_stack: set[str] = set()
    result: list[set[str]] = []
    counter = [0]

    def visit(node: str) -> None:
        index[node] = low[node] = counter[0]
        counter[0] += 1
        stack.append(node)
        on_stack.add(node)
        for target in graph[node]:
            if target not in index:
                visit(target)
                low[node] = min(low[node], low[target])
            elif target in on_stack:
                low[node] = min(low[node], index[target])
        if low[node] == index[node]:
            component = set()
            while True:
                item = stack.pop()
                on_stack.discard(item)
                component.add(item)
                if item == node:
                    break
            result.append(component)

    for node in graph:
        if node not in index:
            visit(node)
    return result


def reached_level(report: Report) -> str:
    reached = "L1"
    for level, rule_ids in LEVEL_RULES.items():
        if any(report.failed(r) for r in rule_ids):
            break
        reached = level
    return reached


def lint_other(path: Path, as_json: bool) -> int:
    """Lint of a domain catalog or of an API card: one line per rule, exit 0 without errors."""
    try:
        catalog = path.name == "catalogo.md"
        report = lint_catalog(path) if catalog else lint_api_card(path)
    except (OSError, ValueError) as error:
        print(f"ERRORE: {error}", file=sys.stderr)
        return 2
    rules = CATALOG_RULES if catalog else API_CARD_RULES
    errors = [f for f in report.findings if not f.warning]
    if as_json:
        print(json.dumps({"kind": "catalogo" if catalog else "api", "findings": [f.__dict__ for f in report.findings]}, ensure_ascii=False, indent=2))
    else:
        for rule, title in rules.items():
            items = [f for f in report.findings if f.rule == rule]
            state = "ok" if not [f for f in items if not f.warning] else f"{len(items)} violazioni"
            print(f"{rule:3} {title}: {state}")
            for f in items:
                print(f"    {'avviso' if f.warning else 'errore'} · {f.where}: {f.message}")
    return 0 if not errors else 1


def main() -> int:
    parser = argparse.ArgumentParser(description="Lint della scheda di capability")
    parser.add_argument("file", type=Path)
    parser.add_argument("--json", action="store_true", help="risultato in JSON")
    parser.add_argument("--sign", metavar="NOME", help="firma la scheda (stato pronta, firmatario, data, versione, impronta); solo se non ha violazioni")
    parser.add_argument("--export-scenarios", metavar="FILE", type=Path, help="scrive in JSON gli scenari eseguibili con le fixture risolte (per l'oracolo)")
    parser.add_argument("--export-mocks", metavar="CARTELLA", type=Path, help="scrive in JSON gli strumenti finti del pacchetto, un file <strumento>.mock.json per strumento (per la capability)")
    parser.add_argument("--export-manual-guide", metavar="FILE", type=Path, help="scrive in Markdown la guida alla prova manuale della capability (dati finti, esiti e scenari dalla scheda)")
    args = parser.parse_args()
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")

    if args.export_manual_guide:
        try:
            guide = export_manual_guide(args.file)
        except (OSError, ValueError, KeyError) as error:
            print(f"ESPORTAZIONE NON ESEGUITA: {error}", file=sys.stderr)
            return 1
        args.export_manual_guide.parent.mkdir(parents=True, exist_ok=True)
        args.export_manual_guide.write_text(guide, encoding="utf-8", newline="\n")
        print(f"Guida alla prova manuale scritta in {args.export_manual_guide}.")
        return 0

    if args.export_mocks:
        mocks = {name: mock for name, mock in load_mocks(args.file).items() if isinstance(mock, dict)}
        args.export_mocks.mkdir(parents=True, exist_ok=True)
        for old in args.export_mocks.glob("*.mock.json"):
            old.unlink()
        for name, mock in mocks.items():
            (args.export_mocks / f"{name}.mock.json").write_text(json.dumps(mock, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        print(f"{len(mocks)} strumenti finti esportati in {args.export_mocks}.")
        return 0

    if args.file.name == "catalogo.md" or args.file.name.endswith(".api.md"):
        return lint_other(args.file, args.json)

    if args.export_scenarios:
        try:
            exported = export_scenarios(args.file)
        except (OSError, ValueError, KeyError) as error:
            print(f"ESPORTAZIONE NON ESEGUITA: {error}", file=sys.stderr)
            return 1
        args.export_scenarios.write_text(json.dumps(exported, ensure_ascii=False, indent=2), encoding="utf-8")
        print(f"{len(exported['scenarios'])} scenari esportati in {args.export_scenarios}.")
        return 0

    if args.sign:
        try:
            digest = sign(args.file, args.sign)
        except (OSError, ValueError) as error:
            print(f"FIRMA NON ESEGUITA: {error}", file=sys.stderr)
            return 1
        print(f"Scheda firmata da {args.sign}, impronta {digest}.")

    try:
        report, doc = lint(args.file)
    except (OSError, ValueError) as error:
        print(f"ERRORE: {error}", file=sys.stderr)
        return 2

    declared = (doc.get("meta") or {}).get("level", "L0")
    reached = reached_level(report)
    if args.json:
        print(json.dumps({
            "declared": declared,
            "reached": reached,
            "findings": [f.__dict__ for f in report.findings],
        }, ensure_ascii=False, indent=2))
    else:
        for level, rule_ids in LEVEL_RULES.items():
            for rule in rule_ids:
                items = [f for f in report.findings if f.rule == rule]
                errors = [f for f in items if not f.warning]
                state = "ok" if not errors else f"{len(errors)} violazioni"
                print(f"[{level}] {rule:6} {RULE_TITLES[rule]}: {state}")
                for f in items:
                    print(f"         {'avviso' if f.warning else 'errore'} · {f.where}: {f.message}")
        print(f"\nLivello dichiarato: {declared} · livello raggiunto: {reached}")
    return 0 if reached >= declared else 1


if __name__ == "__main__":
    sys.exit(main())
