# M5 implementation plan: Clean

## Prerequisite

Do not start M5 implementation until M4 is complete and every M4 safety test passes, as required by the roadmap. Review the completed file-operation interfaces and safety results before implementing this plan. Complete and verify one roadmap task at a time.

## M5-1: Rule loading and validation

- Load version 1 rules from built-in data; do not accept user-supplied deletion rules. Validate required fields, supported versions, actions, known folders, exact relative paths, match conditions and default selections. Reject malformed or unsafe rules with a reason.
- Restrict permanent actions and AppData exceptions to validated built-in rules. Record official evidence and its verification date for each rule; resolve missing or ambiguous evidence before enabling a rule.
- Test valid and invalid rules, unsafe paths, unsupported values, duplicate IDs and action/default restrictions.

## M5-2: Analyze each version 1 rule

- Resolve LocalAppData and Downloads with Windows known-folder APIs. Detect browser profiles using dedicated code and allow only the cache folders specified in CLEANUP_RULES.md; skip a browser's rule while it is running.
- Analyze files without changing them. Enforce each rule's exact root, name, age and depth restrictions; both creation and modification times must be older than the threshold. Refuse uncertain paths, links, online-only files and protected locations. Report unavailable roots and other skipped items with reasons.
- Capture the information required by M4 to recheck identity at action time. Keep analysis cancellable and responsive. Treat the Recycle Bin through its Windows function, never by traversing its storage; reconcile its preview and explicit confirmation with S1 before enabling it.
- Test every rule for matching and non-matching items, too-new timestamps, outside paths, links and missing roots; also test running browsers where applicable. Use only test-owned temporary files and injected known folders or Windows services, never real user data.

## M5-3: Review, confirmation and results

- Show each group with count, size, risk, explanation and an exact file review. Select only eligible low-risk groups by default. Let users choose items before explicitly approving a plan.
- Separate permanent deletion from recycling in the confirmation, state that permanent deletion cannot be undone and that recycling does not immediately free space, and make Cancel the default. Route all actions through the completed M4 interfaces and recheck identity immediately before action. Never fall back from recycling to permanent deletion.
- Show verified results, including space freed, items recycled and skipped items grouped by reason. If the app closes during a run, report only verified completed actions on the next appropriate view; do not restart cleaning automatically.
- Test selection, mixed actions, confirmation and cancellation, changed files, failures and accurate results. Inspect the screen and confirmation for keyboard use, themes and scaling; check Narrator as specified in the test plan.

## M5-4: Excluded folders

- Add user-managed excluded folders and apply exclusions to analysis and again when approving and executing a plan. Compare path components safely and fail closed on uncertain paths. Persist settings without storing scan results.
- Test exact folders, descendants, similarly named siblings, changed exclusions, invalid paths and persistence.

## M5-5: Biggest files action

- Reconcile this task with M4-6, which already calls for the same action on Space used. Reuse the completed M4 implementation; do not add a duplicate action. Verify that Biggest files offers a reviewed, explicitly confirmed Recycle Bin action and disables or refuses protected paths.
- Test changed identities, inaccessible files and unavailable recycling, and verify the original remains when recycling fails.

## Completion

- Run the build and full tests, including positive and negative coverage for every rule. Review S1–S14 and the five file-operation review questions. Inspect the implemented screens and record any outstanding manual checks honestly.
- Update the roadmap only as individual tasks meet their requirements. Finish M5 only when every rule's required tests pass.
