---
description: "Demo: switch to phase 2, Query rewriting and routing. Already built, writes no code"
allowed-tools: Bash(pwsh -NoProfile -File scripts/demo/switch-phase.ps1 2)
disable-model-invocation: true
---

This is a live demo. Phase 2 (Query rewriting and routing) is already built on its own branch.

1. Run exactly this command, once, from the repository folder. Use the Bash tool, because the PowerShell tool can't start PowerShell again:

   ```
   pwsh -NoProfile -File scripts/demo/switch-phase.ps1 2
   ```

2. If it succeeds, show me the demo note that it printed: what's new, the files to open and the commands to try. Don't run those commands. I will.
3. If it says "Stopped", show me the reason and wait.

Don't write, change, commit, stash or delete anything, and don't try to build a missing phase.
