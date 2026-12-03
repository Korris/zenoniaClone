---
name: project-uses-vietnamese-review-writeups
description: zenoniaClone code-reviewer write-ups are in Vietnamese, concise, ending with GO/NO-GO or Status + unresolved questions
metadata:
  type: feedback
---

In `D:\zenoniaClone`, existing code-reviewer write-ups under `plans/*/reports/code-reviewer-*.md` are written in Vietnamese (matching the project's "trả lời người dùng bằng tiếng Việt" rule in project CLAUDE.md), not English, even though this agent's own instructions template is in English.

**Why:** the project CLAUDE.md requires Vietnamese responses, and prior write-ups (phase-06, phase-07 reviews) set this precedent; the user reads these directly.

**How to apply:** when reviewing code in this repo, write the output in Vietnamese. Keep structure: table of Critical/High findings with status, test results, a short "edge case / fresh-eyes" section, explicit **GO**/**NO-GO** verdict when asked for a deploy decision, and "Câu hỏi còn mở" (unresolved questions) at the end. Sacrifice grammar for concision per user's global CLAUDE.md instruction.
