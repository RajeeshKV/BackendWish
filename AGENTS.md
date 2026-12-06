<!-- ai-dev-kit:start -->
# Mandatory development policy
Before planning or editing, load the relevant installed SKILL.md files. Backend: dotnet-engineering and clean-dotnet-code. Every backend data-access change: cache-first-dotnet. Deployment, startup, Docker or EF migrations: render-dotnet-deployment. Before completion: verify-changes.
Cache eligible reads without routine expiration; invalidate after committed mutations; never sacrifice security or required consistency. Keep Program.cs a small composition root. Use enums for closed sets, constants and validated typed options for other literals; no hardcoded secrets. Render Docker deployments default to ApplyAndRun migration mode, applying reviewed committed EF migrations before serving. Never run production migrations during development. Keep documentation current and measure database calls. Report exceptions and unrun tests. Existing security and correctness requirements take precedence.

## Token and Context Optimization
- Load only task-relevant skills.
- Use Ponytail for implementation simplicity.
- Use Caveman for concise communication.
- Prefer Serena for semantic code exploration when configured.
- Prefer RTK for verbose supported terminal commands.
- Use Handoff when continuing work in a fresh session.
- Search before reading entire files.
- Avoid redundant file reads and tool calls.
- Prefer targeted edits over full-file rewrites.
- Preserve all mandatory engineering, security,
  caching, documentation and testing requirements.
- Never sacrifice correctness to reduce tokens.
<!-- ai-dev-kit:end -->
