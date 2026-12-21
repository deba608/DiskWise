# M4 implementation plan

Implement and verify one roadmap task at a time. Safety rules in SAFETY.md take precedence over this plan. No file-operation feature should be exposed until its complete safety checks are in place.

## M4-1: Protected locations and path checks

- Define a fail-closed path-checking result with a reason, and retain exact Windows path names including trailing dots and spaces.
- Resolve protected Windows, application and profile locations from the system; refuse uncertain or unavailable values. Protect drive and profile roots, sensitive folder names, repository roots and their descendants. Allow AppData exceptions only for exact folders authorized by a built-in cleanup rule.
- Compare whole path components, case-insensitively. Inspect every path component for reparse points and obtain the final path from an open handle; reject redirects, inaccessible paths and inconsistencies. Account for changes between checking and action when integrating the operation implementations.
- Test protected and allowed paths, sibling prefixes, long and exact names, repositories, profiles, inaccessible paths, and parent junctions, using only test-owned temporary files.

## M4-2: File identity

- Capture the volume serial number, 128-bit file ID, size and last-write time from a handle. Recheck immediately before acting and refuse changed, replaced, unavailable or online-only items.
- Test edits, replacement at the same name, and unsupported or inaccessible identity information.

## M4-3 and M4-4: Removal

- Implement recycling on a dedicated STA thread with the required Windows recycle flag and progress-sink check. Refuse if recycling cannot be guaranteed; verify the original path is gone.
- Implement permanent deletion only for an approved built-in permanent rule, after explicit confirmation, through the same checked handle. Never fall back from recycling to permanent deletion.
- Test approved-plan enforcement, refusal paths, identity changes and result verification with test-owned files.

## M4-5: Moves, undo and recovery

- Flush a planned journal record before each same-volume move, never overwrite, and verify and record the outcome. Refuse to move when journaling fails.
- Restore in reverse order only when identity, size and time match and the original path is free. Recover incomplete records on startup by checking both paths.
- Test conflicts, write failures, interruption before and after moving, edited files and occupied original paths.

## Completion gates

- Run the complete build and test suite, including the file-operation cases in TEST_PLAN.md. Inspect the result and review SAFETY.md S1–S14 and its five review questions.
- Document limitations and manual checks honestly. Tick each roadmap task only after its implementation and required verification are complete. Do not start M5 or M6 before every M4 safety test passes.
