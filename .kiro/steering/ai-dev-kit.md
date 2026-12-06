---
inclusion: always
---

<!-- ai-dev-kit:start -->
# Mandatory development policy
Before planning or editing, load the relevant installed SKILL.md files. Backend: dotnet-engineering and clean-dotnet-code. Every backend data-access change: cache-first-dotnet. Deployment, startup, Docker or EF migrations: render-dotnet-deployment. Before completion: verify-changes.
Cache eligible reads without routine expiration; invalidate after committed mutations; never sacrifice security or required consistency. Keep Program.cs a small composition root. Use enums for closed sets, constants and validated typed options for other literals; no hardcoded secrets. Render Docker deployments default to ApplyAndRun migration mode, applying reviewed committed EF migrations before serving. Never run production migrations during development. Keep documentation current and measure database calls. Report exceptions and unrun tests. Existing security and correctness requirements take precedence.

<!-- ai-dev-kit:end -->
