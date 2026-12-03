# OpenCode + OMO Slim configuration model (checked 2026-11-30)

This project uses OMO Slim custom agents, not a parallel set of native OpenCode agents. The distinction matters:

- OpenCode native agents are Markdown profiles under `.opencode/agents/<name>.md`.
- OMO Slim custom agents are registered under `agents.<name>` in `.opencode/oh-my-opencode-slim.jsonc`.
- OMO Slim custom agent prompts can be externalized to `.opencode/oh-my-opencode-slim/<agent-name>.md`. The config retains the agent's `model`, `variant`, `description`, `skills_include_local` and `orchestratorPrompt`; omit the inline `prompt` when using the prompt file.
- Project skills are ordinary OpenCode skill directories at `.opencode/skills/<skill-id>/SKILL.md`; each needs valid YAML frontmatter with matching `name` and a useful `description`.
- OMO Slim's `skills_include_local: true` grants valid project-local skills to that agent. This does not itself make a skill executable; OpenCode loads skill text on demand and agent permissions still apply.

## Official documentation checked

- OpenCode Agents: https://opencode.ai/docs/agents/
- OpenCode Skills: https://opencode.ai/docs/skills/
- OpenCode Instructions: https://opencode.ai/docs/instructions/
- OMO Slim Configuration: https://github.com/alvinunreal/oh-my-opencode-slim/blob/master/docs/configuration.md
- OMO Slim Project-local Customization: https://github.com/alvinunreal/oh-my-opencode-slim/blob/master/docs/project-local-customization.md
- OMO Slim Skills: https://github.com/alvinunreal/oh-my-opencode-slim/blob/master/docs/skills.md

The OMO Slim docs checked describe JSONC project config, custom agents under `agents`, file-backed prompts in `.opencode/oh-my-opencode-slim/`, and local skill inclusion via `skills_include_local`. The plugin warns that project-local configuration/prompt files are trusted executable instructions; review before opening the repository in an agent-enabled session.

## Validation required on the user's machine

The exact installed OpenCode and OMO Slim versions/provider/model identifiers are not visible from this package build. On the local machine, validate against the installed OMO Slim schema and run its doctor/config validation. Then start a fresh OpenCode session and verify the eight specialist agents can be selected/delegated to, all eight project skills appear, and the provider can answer a small ping. Do not change the global configuration to make the project package work.
