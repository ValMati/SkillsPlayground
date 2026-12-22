# AGENTS.md

## Testing

Name tests `<MethodUnderTest>Should<ExpectedBehavior>When<Condition>`, in PascalCase without underscores. Tests go through the HTTP API, so the method under test is the API operation.

Example: `CreateCategoryShouldListItToUsersWhenCallerIsManager`.

## Agent skills

### Issue tracker

Issues and specs are tracked in GitHub Issues for `ValMati/SkillsPlayground`, via the `gh` CLI. See `docs/agents/issue-tracker.md`.

### Triage labels

Default vocabulary: each of the five triage roles uses its own name as the label string. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: one `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.
