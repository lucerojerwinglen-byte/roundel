#!/usr/bin/env node
// folder-guard: a PreToolUse hook that keeps each writing helper inside its own folders.
// Wired in the repo's .claude/settings.json (see settings.json next to this file):
//   node "$CLAUDE_PROJECT_DIR/.claude/hooks/folder-guard.mjs" || exit 2
// It runs for every Edit/Write; the hook input's agent_type says which helper is calling.
// The main session (no agent_type) and agents outside the team are not restricted.
// Helper-frontmatter `hooks:` did not fire in the 2026-12-04 live test, hence settings.json.
// Roles map to lines in docs/agents/stack.md, e.g. "- Test folders: tests/, e2e/".
// Exit 0 = allow. Exit 2 = block; stderr goes back to the helper as the reason.
// Master copy: secondbrain/playbook/hooks/. /brain-init copies it into each repo.
// shortcut: only Edit/Write/MultiEdit/NotebookEdit are checked; a file written through Bash
// is caught afterwards by the orchestrator's `git diff --name-only`, not here.
import fs from 'node:fs';
import path from 'node:path';

// Helper name (agent_type) → its line in the stack card.
const ROLES = {
  'test-writer': 'Test folders',
  'builder-frontend': 'Frontend folders',
  'builder-backend': 'Backend folders',
  designer: 'Preview folder',
};

function block(message) {
  process.stderr.write(`folder-guard: ${message}\n`);
  process.exit(2);
}

let input;
try {
  input = JSON.parse(fs.readFileSync(0, 'utf8'));
} catch {
  block('could not read the hook input, so the edit is blocked to be safe.');
}

const role = input?.agent_type;
if (!role || !Object.hasOwn(ROLES, role)) process.exit(0); // main session, or not a team helper

const file = input?.tool_input?.file_path ?? input?.tool_input?.notebook_path;
if (!file) block('the tool call has no file path, so the edit is blocked to be safe.');

const root = process.env.CLAUDE_PROJECT_DIR || input.cwd;
if (!root) block('no project folder known, so the edit is blocked to be safe.');

let card;
try {
  card = fs.readFileSync(path.join(root, 'docs', 'agents', 'stack.md'), 'utf8');
} catch {
  block('this repo has no stack card (docs/agents/stack.md), so no folders are allowed yet. Tell the orchestrator.');
}

const label = ROLES[role].toLowerCase() + ':';
const line = card
  .split(/\r?\n/)
  .map((l) => l.replace(/^\s*[-*]\s*/, '').replace(/\*\*/g, ''))
  .find((l) => l.toLowerCase().startsWith(label));
if (!line) block(`the stack card has no "${ROLES[role]}:" line, so no folders are allowed for this helper.`);
if (/\bTODO\b/i.test(line)) block(`the stack card's "${ROLES[role]}:" line is still TODO, so this helper has no folders yet. Tell the orchestrator.`);

const folders = line
  .slice(label.length)
  .split(/[,\s]+/)
  .map((s) => s.replace(/`/g, '').trim())
  .filter((s) => s && s !== '-' && s.toLowerCase() !== 'none');

// Windows paths are case-insensitive; elsewhere compare exactly.
const fold = process.platform === 'win32' ? (p) => p.toLowerCase() : (p) => p;
const abs = (p) => fold(path.resolve(root, p.replace(/\\/g, '/')));
const target = abs(file);

const inside = folders.some((folder) => {
  const rel = path.relative(abs(folder), target);
  return rel !== '' && !rel.startsWith('..') && !path.isAbsolute(rel);
});

if (!inside) {
  const shown = path.relative(path.resolve(root), path.resolve(root, file.replace(/\\/g, '/'))).replace(/\\/g, '/');
  block(
    `this helper may only write in ${folders.join(', ') || '(no folders)'} (from docs/agents/stack.md). ` +
      `Blocked: ${shown}. If this file really needs changing, stop and tell the orchestrator why.`,
  );
}
process.exit(0);
