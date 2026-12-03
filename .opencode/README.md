# Dawati project-local OpenCode configuration

This directory is intended to be merged into the existing local repository at `C:\Users\shambrain\Documents\GitHub\Dawati`. It contains the OMO Slim project config, its custom-agent prompt files, and project-local skills.

## Correct locations

- `.opencode/oh-my-opencode-slim.jsonc` — registers the Dawati OMO Slim custom agents and enables local skills.
- `.opencode/oh-my-opencode-slim/<agent>.md` — full prompt for each custom OMO Slim agent. OMO Slim resolves these prompt files by agent name.
- `.opencode/oh-my-opencode-slim/orchestrator_append.md` — project-specific rules appended to the Orchestrator.
- `.opencode/skills/<skill-id>/SKILL.md` — native OpenCode-discoverable project skills.

Do not copy these OMO prompt files into `.opencode/agents/`: that is OpenCode's separate native-agent mechanism and is not how this OMO Slim custom-agent roster is registered. The OMO agent roster is in the JSONC file; the Markdown files supply their prompts.

## Safe merge instructions

1. Back up the existing `.opencode` folder and `AGENTS.md` if present.
2. Extract/merge this package into the existing Dawati root; do not replace the whole repository or delete the existing `marriage-apr24`, `marriage-oct23`, or `PB6-SQLANY` folders.
3. Compare the resulting files before accepting overwrite prompts. Preserve any existing user-authored config and merge deliberately.
4. Review the JSONC before trusting project config. Project-local OMO Slim config and prompts can change agent behavior and tool permissions.
5. Start a fresh OpenCode session in the Dawati repository. Ask the Orchestrator to list its available agents and skills, then ping the configured agents.

The package does not include legacy data, PBL/PBD/EXE binaries or database exports.
