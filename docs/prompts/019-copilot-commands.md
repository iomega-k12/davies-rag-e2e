# 019: Demo commands for GitHub Copilot

**Adds:** the phase commands for students who use GitHub Copilot in VS Code | **Branch:** all | **Outcome:** built

## Request

"like how we have got .claude switch hooks, can you add the same for .github (github copilot) because some of the students shall be using the vs code github copilot"

## Questions and decisions

| Question | Decision | Reason |
|---|---|---|
| Which format? | Skills in `.github\skills` | VS Code's documentation says prompt files stop working in February 2027, and that skills replace them |
| Which branches? | All of them | A command that is missing on one branch can't be used to leave it |

## How it works

- Each skill runs the same script as the Claude Code command, so there is one switch, not two.
- `disable-model-invocation: true` means that a phase changes only when somebody types the command.
- Claude Code's `allowed-tools` isn't a documented field for VS Code skills. Copilot may therefore ask before it runs the script.
