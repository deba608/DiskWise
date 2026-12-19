---
name: add-cleanup-rule
description: Add or change a cleanup rule in DiskWise. Use when a new cache, log or temporary folder should be offered on the Clean screen.
---

# Add a cleanup rule

1. Read "Rule format" and "Adding a rule" in `docs/CLEANUP_RULES.md`.
2. Find proof that the data can be recreated or thrown away. Prefer official documentation. Without proof, stop.
3. Look at the folder on a real PC. Note what else is stored there.
4. Choose the smallest exact folder and conditions.
5. Choose the action. Use `recycle` if a person might have made or downloaded the files.
6. Leave it unselected by default unless it is low-risk and rebuilt automatically.
7. Write a one-sentence explanation that a beginner understands.
8. Add tests: a match, too new, outside the folder, a link inside, a missing folder, and the app running.
9. Add the rule to the table in `docs/CLEANUP_RULES.md`.
10. Follow `.agents/skills/build-and-test/SKILL.md`.

Do not copy rules from other projects. Write them from your own evidence.
