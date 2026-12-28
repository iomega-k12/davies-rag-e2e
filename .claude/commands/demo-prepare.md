---
description: "Prepare all finished phases before a demo: download and build everything"
allowed-tools: Bash(pwsh -NoProfile -File scripts/demo/prepare.ps1)
disable-model-invocation: true
---

Run exactly this command, once, from the repository folder. Use the Bash tool, because the PowerShell tool can't start PowerShell again. It can take several minutes, so allow up to 10:

```
pwsh -NoProfile -File scripts/demo/prepare.ps1
```

Then tell me which phases are ready, which aren't built yet, and which branch I'm on. If it says "Stopped", show me the reason and wait.

Don't write, change, commit, stash or delete anything.
