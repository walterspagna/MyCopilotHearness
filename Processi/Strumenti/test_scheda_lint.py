"""Tests of scheda_lint.py: each test breaks the reference card in one place and checks that the lint finds it.

Run: python -m unittest Processi/Strumenti/test_scheda_lint.py
"""

import re
import shutil
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
import scheda_lint  # noqa: E402

REFERENCE = Path(__file__).parents[1] / "Schede" / "GestioneSolleciti" / "GestioneSolleciti.scheda.md"
CATALOG = Path(__file__).parents[1] / "Cataloghi" / "credito"


class SchedaLintTests(unittest.TestCase):
    def setUp(self) -> None:
        # Same layout as Processi/: the card finds its catalog through meta.domain_catalog (../../Cataloghi/credito/catalogo.md).
        self.root = Path(tempfile.mkdtemp())
        self.folder = self.root / "Schede" / "GestioneSolleciti"
        shutil.copytree(REFERENCE.parent / "instructions", self.folder / "instructions")
        shutil.copytree(REFERENCE.parent / "mock", self.folder / "mock")
        shutil.copytree(CATALOG, self.root / "Cataloghi" / "credito")
        self.text = REFERENCE.read_text(encoding="utf-8")

    def tearDown(self) -> None:
        shutil.rmtree(self.root, ignore_errors=True)

    def lint(self, text: str) -> scheda_lint.Report:
        path = self.folder / "prova.scheda.md"
        path.write_text(text, encoding="utf-8")
        report, _ = scheda_lint.lint(path)
        return report

    def replace(self, old: str, new: str) -> str:
        self.assertIn(old, self.text, "the reference card changed: update the test")
        return self.text.replace(old, new, 1)

    def test_the_reference_card_once_signed_reaches_l5_but_not_l6_while_its_tools_are_unknown(self) -> None:
        path = self.sign(self.text)
        report, _ = scheda_lint.lint(path)
        self.assertEqual(scheda_lint.reached_level(report), "L5")
        self.assertTrue(report.failed("R23"))
        self.assertTrue(report.failed("R24"))

    def test_a_draft_card_without_the_signature_stops_at_l4_with_only_the_signature_missing(self) -> None:
        draft = re.sub(r"^status: .*$", 'status: "in revisione"', re.sub(r"^signed_\w+: .*\n", "", self.text, flags=re.M), count=1, flags=re.M)
        report = self.lint(draft)
        self.assertEqual(scheda_lint.reached_level(report), "L4")
        self.assertEqual([f.rule for f in report.findings if not f.warning and f.rule not in ("R23", "R24")], ["R18"])

    def test_an_outcome_without_an_edge_is_found(self) -> None:
        report = self.lint(self.replace("- { from: D2, outcome: ActivePlan, to: END, final: NotRemindable }\n", ""))
        self.assertTrue(report.failed("R2"))
        self.assertEqual(scheda_lint.reached_level(report), "L1")

    def test_an_outcome_named_yes_is_found(self) -> None:
        report = self.lint(self.replace("outcomes: [Possible, NotPossible]", "outcomes: [Yes, No]"))
        self.assertTrue(report.failed("R16"))

    def test_an_effect_with_a_tool_that_is_not_destructive_is_found(self) -> None:
        report = self.lint(self.replace("  destructive: true\n", "  destructive: false\n"))
        self.assertTrue(report.failed("R5"))

    def test_an_effect_reached_without_an_approval_is_found(self) -> None:
        report = self.lint(self.replace("- { from: D3, outcome: Valid,    to: H2", "- { from: D3, outcome: Valid,    to: E1"))
        self.assertTrue(report.failed("R4"))

    def test_a_cycle_without_a_limit_and_without_an_operator_is_found(self) -> None:
        text = self.replace(", condition: validation_rounds < 1, max_rounds: 1, carries: findings, on_limit: D4", ", condition: validation_rounds < 1, carries: findings")
        report = self.lint(text)
        self.assertTrue(report.failed("R3"))

    def test_a_final_state_without_a_text_is_found(self) -> None:
        report = self.lint(self.replace("- { id: NotRemindable,", "- { id: NotRemindableX,"))
        self.assertTrue(report.failed("R10"))

    def test_an_outcome_without_a_scenario_is_found(self) -> None:
        report = self.lint(self.replace("covers: { outcomes: [D2.ActivePlan], rules: [B3] }", "covers: { rules: [B3] }"))
        self.assertTrue(report.failed("R12"))
        self.assertEqual(scheda_lint.reached_level(report), "L3")

    def test_a_rule_whose_guide_has_no_file_is_found(self) -> None:
        report = self.lint(self.replace('guide: "domain.md#come-decidere", criterion', 'guide: "nonesiste.md", criterion'))
        self.assertTrue(report.failed("R15"))

    def test_a_constraint_that_names_no_node_is_found(self) -> None:
        report = self.lint(self.replace('constraint: "D2: hasActivePlan', 'constraint: "Z9: hasActivePlan'))
        self.assertTrue(report.failed("R15"))

    def test_an_open_question_that_blocks_the_generation_is_found(self) -> None:
        report = self.lint(self.replace("blocks: uso-reale,", "blocks: generazione,"))
        self.assertTrue(report.failed("R13"))

    def sign(self, text: str) -> Path:
        path = self.folder / "prova.scheda.md"
        path.write_text(text, encoding="utf-8")
        scheda_lint.sign(path, "analista di prova")
        return path

    def test_a_signed_card_with_nothing_open_reaches_l5(self) -> None:
        path = self.sign(self.text)
        report, doc = scheda_lint.lint(path)
        self.assertEqual(scheda_lint.reached_level(report), "L5")
        self.assertEqual(doc["meta"]["status"], "pronta")
        self.assertEqual(doc["meta"]["signed_by"], "analista di prova")

    def test_a_change_of_a_node_after_the_signature_breaks_it(self) -> None:
        path = self.sign(self.text)
        path.write_text(path.read_text(encoding="utf-8").replace("  title: Ricerca del cliente\n", "  title: Ricerca del cliente nella fonte\n", 1), encoding="utf-8")
        report, _ = scheda_lint.lint(path)
        self.assertTrue(report.failed("R18"))
        self.assertEqual(scheda_lint.reached_level(report), "L4")

    def test_a_change_of_an_instruction_file_after_the_signature_breaks_it(self) -> None:
        path = self.sign(self.text)
        domain = self.folder / "instructions" / "netacredit-solleciti-domain.instructions.md"
        domain.write_text(domain.read_text(encoding="utf-8") + "\n- Una regola in più.\n", encoding="utf-8")
        report, _ = scheda_lint.lint(path)
        self.assertTrue(report.failed("R18"))

    def test_a_change_of_the_narrative_or_of_the_state_does_not_break_it(self) -> None:
        path = self.sign(self.text)
        text = path.read_text(encoding="utf-8").replace("## 1. Obiettivo (L0, sintesi)", "## 1. Obiettivo", 1)
        path.write_text(text, encoding="utf-8")
        report, _ = scheda_lint.lint(path)
        self.assertFalse(report.failed("R18"))

    def test_a_new_version_without_a_new_signature_breaks_it(self) -> None:
        path = self.sign(self.text)
        path.write_text(re.sub(r"^version: .*$", "version: 99.0", path.read_text(encoding="utf-8"), count=1, flags=re.M), encoding="utf-8")
        report, _ = scheda_lint.lint(path)
        self.assertTrue(report.failed("R18"))

    def test_a_card_with_findings_cannot_be_signed(self) -> None:
        with self.assertRaises(ValueError):
            self.sign(self.replace("- { from: D2, outcome: ActivePlan, to: END, final: NotRemindable }\n", ""))

    def test_a_reference_to_a_missing_instruction_file_is_found(self) -> None:
        (self.folder / "instructions" / "netacredit-solleciti-intake.instructions.md").unlink()
        report = self.lint(self.text)
        self.assertTrue(report.failed("R17"))

    def test_a_scenario_step_outside_the_vocabulary_is_found(self) -> None:
        report = self.lint(self.replace("    - clock: { advance_minutes: 61 }", "    - sleep: { minutes: 61 }"))
        self.assertTrue(report.failed("R19"))

    def test_a_scenario_that_scripts_an_unknown_agent_is_found(self) -> None:
        report = self.lint(self.replace("- model: { agent: netacredit-scope,", "- model: { agent: netacredit-nobody,"))
        self.assertTrue(report.failed("R19"))

    def test_a_scenario_that_uses_a_missing_fixture_is_found(self) -> None:
        report = self.lint(self.replace("results: [{ outcome: Verified, output: BLK001 }]", "results: [{ outcome: Verified, output: BLK999 }]"))
        self.assertTrue(report.failed("R19"))

    def test_a_fixture_without_its_parameter_is_found(self) -> None:
        report = self.lint(self.replace("replies: [{ fixture: intake_code, code: ZZZ999 }]", "replies: [{ fixture: intake_code }]"))
        self.assertTrue(report.failed("R19"))

    def test_a_confirmation_of_a_result_never_captured_is_found(self) -> None:
        report = self.lint(self.replace("    - operator: { confirms: second }", "    - operator: { confirms: third }"))
        self.assertTrue(report.failed("R19"))

    def test_an_expected_outcome_that_is_not_a_final_state_is_found(self) -> None:
        report = self.lint(self.replace("expect: { outcome: Rejected,", "expect: { outcome: Refused,"))
        self.assertTrue(report.failed("R19"))

    def test_a_card_without_the_descriptor_is_found(self) -> None:
        start = self.text.index("```yaml scheda:descriptor")
        end = self.text.index("```", start + 10) + 3
        report = self.lint(self.text[:start] + self.text[end:])
        self.assertTrue(report.failed("R21"))

    def test_a_descriptor_with_a_reserved_destination_is_found(self) -> None:
        report = self.lint(self.replace("scope_destination: reminders", "scope_destination: other"))
        self.assertTrue(report.failed("R21"))

    def test_a_final_without_the_state_of_the_run_is_found(self) -> None:
        report = self.lint(self.replace("- { id: Registered,       wrote: \"yes\", state: completed,", "- { id: Registered,       wrote: \"yes\","))
        self.assertTrue(report.failed("R10"))

    def test_a_key_that_yaml_reads_as_a_boolean_is_found(self) -> None:
        report = self.lint(self.replace("    applies_to: \"ogni risposta", "    on: \"ogni risposta"))
        self.assertTrue(report.failed("R16"))

    def test_a_constraint_without_a_scenario_that_violates_it_is_found(self) -> None:
        report = self.lint(self.replace("  violated_in: [S04b]\n", ""))
        self.assertTrue(report.failed("R20"))

    def test_a_violating_scenario_that_does_not_cover_the_rule_is_found(self) -> None:
        report = self.lint(self.replace("  violated_in: [S04b]", "  violated_in: [S01]"))
        self.assertTrue(report.failed("R20"))

    def test_a_violating_scenario_that_never_checks_the_effect_gives_a_warning(self) -> None:
        report = self.lint(self.replace(
            'node_goal: { call: 2, contains: ["open-promise-blocks-reminder"] }, writes: { reminder_store.register: { ABC126: 0 } }',
            "writes: { reminder_store.register: { ABC126: 0 } }"))
        self.assertFalse(report.failed("R20"))
        self.assertTrue(any(f.rule == "R20" and f.warning for f in report.findings))

    def test_the_export_resolves_the_fixtures_and_skips_what_is_not_executable(self) -> None:
        path = self.folder / "prova.scheda.md"
        path.write_text(self.text, encoding="utf-8")
        exported = scheda_lint.export_scenarios(path)
        ids = [s["id"] for s in exported["scenarios"]]
        self.assertNotIn("S22", ids)
        s26 = next(s for s in exported["scenarios"] if s["id"] == "S26")
        reply = s26["run"][0]["model"]["replies"][0]
        self.assertIn('"customerRefInMessage":"ZZZ999"', reply)
        s01 = next(s for s in exported["scenarios"] if s["id"] == "S01")
        self.assertEqual(s01["run"][1]["node"]["results"][0]["output"]["customerCode"], "ABC123")
        self.assertEqual(exported["default_capabilities"], ["CreditGestioneSollecitiAgent"])
        self.assertEqual(exported["mocks"]["reminder_store.get_state"]["answers"]["ABC123"]["remindersSent"], 4)
        self.assertEqual(exported["mocks"]["reminder_store.register"]["forced"]["Timeout"], "timeout")

    def test_the_manual_guide_is_taken_from_the_card(self) -> None:
        path = self.folder / "prova.scheda.md"
        path.write_text(self.text, encoding="utf-8")
        guide = scheda_lint.export_manual_guide(path)
        self.assertIn("# Prova manuale – Gestione solleciti", guide)
        self.assertIn("| `ABC123` |", guide)  # a customer of the mocks
        self.assertIn("## Dati dimostrativi (dalla scheda)", guide)  # section 15 of the card, as written
        self.assertIn("`Registered`", guide)  # the finals
        s01 = next(line for line in guide.splitlines() if line.startswith("| S01 "))
        self.assertIn("scrive «Sollecita ABC123» → clic su **Conferma**", s01)
        self.assertIn("scritture `reminder_store.register` su ABC123: 1", s01)
        s18 = next(line for line in guide.splitlines() if line.startswith("| S18 "))
        self.assertIn("non a mano", s18)  # the test changes the data of the mock
        s22 = next(line for line in guide.splitlines() if line.startswith("| S22 "))
        self.assertIn("solo modello vero o test automatici", s22)  # executable: false

    def test_a_reply_of_the_model_that_is_not_json_is_not_something_to_try_by_hand(self) -> None:
        scenario = {"id": "X", "run": [{"model": {"agent": "a", "replies": ["not an object"]}}, {"operator": {"writes": "ciao"}}]}
        _, _, scripted, how = scheda_lint.describe_scenario(scenario)
        self.assertTrue(how.startswith("non a mano"))
        self.assertEqual(len(scripted), 1)

    # Domain tools, mocks and catalog (formalism §5, §5.2, §10)

    def mock_file(self, tool: str) -> Path:
        return self.folder / "mock" / f"{tool}.mock.yaml"

    def edit_mock(self, tool: str, old: str, new: str) -> None:
        file = self.mock_file(tool)
        text = file.read_text(encoding="utf-8")
        self.assertIn(old, text, "the reference mock changed: update the test")
        file.write_text(text.replace(old, new, 1), encoding="utf-8")

    def test_a_domain_tool_without_the_state_of_the_real_api_is_found(self) -> None:
        report = self.lint(self.replace("    hint: \"API del prodotto: riscontri\"\n    status: unknown\n    open: Q4\n", "    hint: \"API del prodotto: riscontri\"\n"))
        self.assertTrue(report.failed("R11"))

    def test_an_unknown_tool_that_names_no_open_question_is_found(self) -> None:
        report = self.lint(self.replace("    hint: \"API del prodotto: riscontri\"\n    status: unknown\n    open: Q4\n", "    hint: \"API del prodotto: riscontri\"\n    status: unknown\n    open: Q9\n"))
        self.assertTrue(report.failed("R11"))

    def test_a_new_tool_without_its_api_card_is_found(self) -> None:
        report = self.lint(self.replace(
            "    hint: \"API del prodotto: riscontri\"\n    status: unknown\n    open: Q4\n",
            "    hint: \"API del prodotto: riscontri\"\n    status: new\n    api_card: credito.reconciliation.by-document\n    gap: \"non esiste un'API dei riscontri\"\n"))
        self.assertTrue(report.failed("R11"))

    def test_a_domain_tool_without_its_mock_is_found(self) -> None:
        self.mock_file("demo_credit_get_reconciliations").unlink()
        report = self.lint(self.text)
        self.assertTrue(report.failed("R22"))
        self.assertEqual(scheda_lint.reached_level(report), "L2")

    def test_a_mock_answer_with_a_field_outside_the_signature_is_found(self) -> None:
        self.edit_mock("reminder_store.get_state", "remindersSent: 4,", "remindersSent: 4, lastChannel: phone,")
        report = self.lint(self.text)
        self.assertTrue(report.failed("R22"))

    def test_a_mock_key_that_is_not_an_input_is_found(self) -> None:
        self.edit_mock("demo_credit_get_reconciliations", "key: documentReference", "key: reference")
        report = self.lint(self.text)
        self.assertTrue(report.failed("R22"))

    def test_a_write_mock_whose_check_names_a_tool_without_a_mock_is_found(self) -> None:
        self.edit_mock("reminder_store.register", "when: {missing: reminder_store.get_state}", "when: {missing: reminder_store.get_customer}")
        report = self.lint(self.text)
        self.assertTrue(report.failed("R22"))

    def test_a_write_mock_without_success_is_found(self) -> None:
        file = self.mock_file("reminder_store.register")
        text = file.read_text(encoding="utf-8")
        start, end = text.index("success:"), text.index("forced:")
        file.write_text(text[:start] + text[end:], encoding="utf-8")
        report = self.lint(self.text)
        self.assertTrue(report.failed("R22"))

    def test_a_mock_step_with_an_answer_that_is_not_forced_is_found(self) -> None:
        report = self.lint(self.replace("fail_next: { tool: reminder_store.register, answer: Timeout }", "fail_next: { tool: reminder_store.register, answer: Crash }"))
        self.assertTrue(report.failed("R19"))

    def test_a_mock_step_that_changes_a_field_the_answer_does_not_have_is_found(self) -> None:
        report = self.lint(self.replace("increment: { openPromises: 1 }", "increment: { promises: 1 }"))
        self.assertTrue(report.failed("R19"))

    def test_writes_expected_on_a_read_tool_is_found(self) -> None:
        report = self.lint(self.replace("writes: { reminder_store.register: { ABC125: 0 } }", "writes: { reminder_store.get_state: { ABC125: 0 } }"))
        self.assertTrue(report.failed("R19"))

    def test_a_change_of_a_mock_file_after_the_signature_breaks_it(self) -> None:
        path = self.sign(self.text)
        self.edit_mock("reminder_store.get_state", "remindersSent: 4,", "remindersSent: 5,")
        report, _ = scheda_lint.lint(path)
        self.assertTrue(report.failed("R18"))

    def catalog_entry(self, fields: str, verified: str = "true") -> None:
        catalog = self.root / "Cataloghi" / "credito" / "catalogo.md"
        entry = (
            "- id: credito.reconciliation.by-document\n"
            "  title: Riscontri di un documento\n"
            "  kind: read\n"
            "  status: available\n"
            f"  verified: {verified}\n"
            "  system: credito\n"
            "  in: { documentReference: string }\n"
            f"  out: {{ {fields} }}\n"
            "  identity: dal token\n"
            "  evidence: prova\n\n"
        )
        text = catalog.read_text(encoding="utf-8")
        catalog.write_text(text.replace("```yaml catalogo:apis\n", "```yaml catalogo:apis\n" + entry, 1), encoding="utf-8")

    def existing_reconciliations(self) -> str:
        return self.replace(
            "    hint: \"API del prodotto: riscontri\"\n    status: unknown\n    open: Q4\n",
            "    hint: \"API del prodotto: riscontri\"\n    status: existing\n    api: credito.reconciliation.by-document\n")

    def test_an_existing_tool_with_a_signature_different_from_the_catalog_is_found_at_l6(self) -> None:
        self.catalog_entry("documentReference: string, customerCode: string, amount: decimal, openAmount: decimal")
        report = self.lint(self.existing_reconciliations())
        self.assertFalse(report.failed("R11"))
        self.assertTrue(any(f.rule == "R23" and f.where == "tools/demo_credit_get_reconciliations" and "reconciliations" in f.message for f in report.findings))

    def test_an_existing_tool_with_the_signature_of_a_verified_entry_passes_r23(self) -> None:
        self.catalog_entry("documentReference: string, customerCode: string, amount: decimal, openAmount: decimal, reconciliations: []")
        report = self.lint(self.existing_reconciliations())
        self.assertFalse(any(f.rule == "R23" and f.where == "tools/demo_credit_get_reconciliations" for f in report.findings))

    def test_an_existing_tool_on_an_entry_not_verified_is_found_at_l6(self) -> None:
        self.catalog_entry("documentReference: string, customerCode: string, amount: decimal, openAmount: decimal, reconciliations: []", verified="false")
        report = self.lint(self.existing_reconciliations())
        self.assertTrue(any(f.rule == "R23" and f.where == "tools/demo_credit_get_reconciliations" for f in report.findings))

    def test_an_existing_tool_missing_from_the_catalog_is_found(self) -> None:
        report = self.lint(self.existing_reconciliations())
        self.assertTrue(report.failed("R11"))

    def test_the_reference_catalog_has_no_findings(self) -> None:
        report = scheda_lint.lint_catalog(self.root / "Cataloghi" / "credito" / "catalogo.md")
        self.assertEqual([f for f in report.findings if not f.warning], [])

    def test_a_planned_entry_without_its_api_card_is_found(self) -> None:
        catalog = self.root / "Cataloghi" / "credito" / "catalogo.md"
        text = catalog.read_text(encoding="utf-8").replace(
            "- id: credito.payment-condition.search\n  title: Condizioni di pagamento per un numero di rate\n  kind: read\n  status: available\n",
            "- id: credito.payment-condition.search\n  title: Condizioni di pagamento per un numero di rate\n  kind: read\n  status: planned\n  api_card: credito.payment-condition.search\n", 1)
        catalog.write_text(text, encoding="utf-8")
        report = scheda_lint.lint_catalog(catalog)
        self.assertTrue(report.failed("K2"))

    def api_card(self, cid: str, tool: str) -> Path:
        path = self.root / "Cataloghi" / "credito" / "api" / f"{cid}.api.md"
        path.write_text(
            "# Scheda API\n\n```yaml api:card\n"
            f"id: {cid}\nstatus: new\ntitle: Riscontri di un documento\n"
            f"requested_by: [ {{ capability: CreditGestioneSollecitiAgent, tool: {tool}, card: ../../../Schede/GestioneSolleciti/prova.scheda.md }} ]\n"
            "purpose: Spiegare il residuo di una fattura al ragionatore\nkind: read\n"
            "in: { documentReference: string }\nout: { documentReference: string }\nerrors: [ \"documento inesistente: errore\" ]\n"
            "identity: dal token\nexamples: ../../../Schede/GestioneSolleciti/mock/demo_credit_get_reconciliations.mock.yaml\n"
            "acceptance: [ \"stessa firma del finto\" ]\n```\n", encoding="utf-8")
        return path

    def test_a_new_api_card_cited_by_the_card_and_by_the_catalog_has_no_findings(self) -> None:
        cid = "credito.reconciliation.by-document"
        self.lint(self.replace(
            "    hint: \"API del prodotto: riscontri\"\n    status: unknown\n    open: Q4\n",
            f"    hint: \"API del prodotto: riscontri\"\n    status: new\n    api_card: {cid}\n    gap: \"non esiste un'API dei riscontri\"\n"))
        catalog = self.root / "Cataloghi" / "credito" / "catalogo.md"
        catalog.write_text(catalog.read_text(encoding="utf-8").replace("```yaml catalogo:apis\n", (
            "```yaml catalogo:apis\n"
            f"- {{ id: {cid}, title: Riscontri di un documento, kind: read, status: planned, verified: false, system: credito, "
            f"in: {{ documentReference: string }}, out: {{ documentReference: string }}, identity: dal token, evidence: prova, api_card: {cid} }}\n\n"), 1), encoding="utf-8")
        report = scheda_lint.lint_api_card(self.api_card(cid, "demo_credit_get_reconciliations"))
        self.assertEqual([f for f in report.findings if not f.warning], [])
        self.assertEqual([f for f in scheda_lint.lint_catalog(catalog).findings if not f.warning], [])

    def test_an_api_card_that_no_catalog_entry_and_no_tool_cites_is_found(self) -> None:
        self.lint(self.text)
        report = scheda_lint.lint_api_card(self.api_card("credito.reconciliation.by-document", "demo_credit_get_reconciliations"))
        self.assertTrue(report.failed("A2"))
        self.assertTrue(report.failed("A3"))


class StatelessReadOnlyCardTests(unittest.TestCase):
    """The Riscontri card uses a composite mock key, forced reads, `calls` and finals in state failed."""

    CARD = Path(__file__).parents[1] / "Schede" / "Riscontri" / "Riscontri.scheda.md"

    def setUp(self) -> None:
        self.root = Path(tempfile.mkdtemp())
        self.folder = self.root / "Schede" / "Riscontri"
        shutil.copytree(self.CARD.parent / "instructions", self.folder / "instructions")
        shutil.copytree(self.CARD.parent / "mock", self.folder / "mock")
        shutil.copytree(CATALOG, self.root / "Cataloghi" / "credito")
        self.text = self.CARD.read_text(encoding="utf-8")

    def tearDown(self) -> None:
        shutil.rmtree(self.root, ignore_errors=True)

    def lint(self, text: str, mock: tuple[str, str] | None = None) -> scheda_lint.Report:
        if mock:
            file = self.folder / "mock" / "reconciliation_source.find.mock.yaml"
            content = file.read_text(encoding="utf-8")
            self.assertIn(mock[0], content, "the mock changed: update the test")
            file.write_text(content.replace(mock[0], mock[1], 1), encoding="utf-8")
        path = self.folder / "prova.scheda.md"
        path.write_text(text, encoding="utf-8")
        report, _ = scheda_lint.lint(path)
        return report

    def sign(self, text: str) -> Path:
        path = self.folder / "prova.scheda.md"
        path.write_text(text, encoding="utf-8")
        scheda_lint.sign(path, "analista di prova")
        return path

    def test_the_card_reaches_l5_with_no_errors_before_l6(self) -> None:
        path = self.sign(self.text)
        report, _ = scheda_lint.lint(path)
        self.assertEqual([f for f in report.findings if not f.warning and f.rule not in ("R23", "R24")], [])
        self.assertEqual(scheda_lint.reached_level(report), "L5")

    def test_a_card_that_declares_its_input_requests_needs_every_final_to_say_it(self) -> None:
        declared = self.text.replace("version: 0.2\n", "version: 0.2\ninput_requests_declared: true\n", 1)
        self.assertNotEqual(declared, self.text)
        report = self.lint(declared)
        missing = [f.where for f in report.findings if f.rule == "R25" and not f.warning]
        self.assertIn("finals/Reconciled", missing)
        self.assertNotIn("finals/AskReference", missing)

        complete = re.sub(r"^(- \{ id: \w+, +wrote: .*?) \}$", r"\1, asks_input: none }", declared, flags=re.M)
        complete = complete.replace("asks_input: { node: I1, prefixes: [\"Per cercare i riscontri indicami\", \"To look for the reconciliations I need\"] }, asks_input: none }", "asks_input: { node: I1, prefixes: [\"Per cercare i riscontri indicami\", \"To look for the reconciliations I need\"] } }")
        report = self.lint(complete)
        self.assertFalse(report.failed("R25"), [f.message for f in report.findings if f.rule == "R25"])
        self.assertFalse(report.failed("SCHEMA"))

    def test_a_final_that_asks_for_data_names_an_i_node(self) -> None:
        report = self.lint(self.text.replace("asks_input: { node: I1,", "asks_input: { node: D1,", 1))
        self.assertTrue(report.failed("R25"))
        self.assertEqual(scheda_lint.reached_level(report), "L2")

    def test_a_prefix_that_begins_no_text_of_the_card_is_found(self) -> None:
        self.assertIn('prefixes: ["Per cercare i riscontri indicami"', self.text)
        report = self.lint(self.text.replace('prefixes: ["Per cercare i riscontri indicami"', 'prefixes: ["Per trovare i riscontri indicami"', 1))
        self.assertTrue(report.failed("R25"))

    def test_an_i_node_that_asks_without_slots_is_found(self) -> None:
        report = self.lint(re.sub(r"^  slots: \[section, year, number\].*\n", "", self.text, count=1, flags=re.M))
        self.assertTrue(report.failed("R25"))

    def test_a_slot_that_is_not_a_field_of_the_model_output_is_found(self) -> None:
        self.assertIn("slots: [section, year, number]", self.text)
        report = self.lint(self.text.replace("slots: [section, year, number]", "slots: [section, year, day]", 1))
        self.assertTrue(report.failed("R25"))

    def test_a_final_that_an_asking_outcome_reaches_without_asks_input_is_a_warning(self) -> None:
        text = re.sub(r', asks_input: \{ node: I1, prefixes: \[[^\]]*\] \} \}', " }", self.text, count=1)
        self.assertNotEqual(text, self.text)
        report = self.lint(re.sub(r", continuation: \[AskReference\]", "", text))
        self.assertTrue(any(f.rule == "R25" and f.warning and f.where == "finals/AskReference" for f in report.findings))
        self.assertFalse(report.failed("R25"))

    def test_a_final_that_asks_for_data_without_a_continuation_scenario_is_found(self) -> None:
        text = re.sub(r", continuation: \[AskReference\]", "", self.text)
        self.assertNotEqual(text, self.text)
        report = self.lint(text)
        self.assertTrue(report.failed("R26"))
        self.assertEqual(scheda_lint.reached_level(report), "L3")

    def test_a_continuation_scenario_of_a_final_that_does_not_ask_is_found(self) -> None:
        self.assertIn("rules: [B10], continuation: [AskReference] }", self.text)
        report = self.lint(self.text.replace("rules: [B10], continuation: [AskReference] }", "rules: [B10], continuation: [AskReference, Reconciled] }", 1))
        self.assertTrue(report.failed("R26"))

    def test_a_continuation_scenario_with_one_turn_of_the_operator_is_found(self) -> None:
        report = scheda_lint.Report()
        finals = {"Ask": {"asks_input": {"node": "I1", "prefixes": ["Per"]}}}
        one_turn = {"id": "S1", "covers": {"continuation": ["Ask"]}, "run": [{"operator": {"writes": "x"}}, {"expect": {"state": "completed"}}]}
        scheda_lint.check_continuation_scenarios(report, finals, [one_turn])
        self.assertTrue(report.failed("R26"))
        two_turns = {**one_turn, "run": [*one_turn["run"], {"operator": {"writes": "y"}}]}
        report = scheda_lint.Report()
        scheda_lint.check_continuation_scenarios(report, finals, [two_turns])
        self.assertFalse(report.failed("R26"))

    def test_a_composite_key_with_a_field_that_is_not_an_input_is_found(self) -> None:
        report = self.lint(self.text, ("key: [sectionalCode, documentYear, documentNumber]", "key: [sectionalCode, year, documentNumber]"))
        self.assertTrue(report.failed("R22"))

    def test_an_answer_key_with_the_wrong_number_of_parts_is_found(self) -> None:
        report = self.lint(self.text, ("A/2026/100:", "A/2026:"))
        self.assertTrue(report.failed("R22"))

    def test_an_expected_call_count_on_an_unknown_tool_is_found(self) -> None:
        self.assertIn("calls: { reconciliation_source.find:", self.text)
        report = self.lint(self.text.replace("calls: { reconciliation_source.find:", "calls: { reconciliation_source.fetch:", 1))
        self.assertTrue(report.failed("R19"))

    def test_a_final_with_a_run_state_outside_the_vocabulary_is_found(self) -> None:
        report = self.lint(self.text.replace("state: failed,    error_code: reconciliation-unavailable", "state: broken,    error_code: reconciliation-unavailable", 1))
        self.assertTrue(report.failed("R10"))


if __name__ == "__main__":
    unittest.main()
