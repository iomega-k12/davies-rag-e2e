---
name: demo-prepare
description: "Prepare all finished phases before a demo: download and build everything"
disable-model-invocation: true
---

Run exactly this command in the terminal, once, from the repository folder. It can take several minutes, so wait until it ends:

```
pwsh -NoProfile -File scripts/demo/prepare.ps1
```

Then tell me which phases are ready, which aren't built yet, and which branch I'm on. If it says "Stopped", show me the reason and wait.

Don't write, change, commit, stash or delete anything.
