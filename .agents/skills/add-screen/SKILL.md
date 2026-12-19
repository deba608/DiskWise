---
name: add-screen
description: Build or change a DiskWise screen in WPF. Use for work on views, view models, navigation, the treemap or dialogs.
---

# Add or change a screen

1. Read "Style", "Every screen needs", "Accessibility" and the screen's own section in `docs/UI_SPEC.md`. Then read "Visual system" and "Wording" in `docs/UX_PLAN.md`.
2. Put state and commands in a view model. Keep code-behind for visual behaviour only.
3. Get data through the interfaces in `DiskWise.Core`. Never call Windows functions from a screen.
4. Run long work away from the interface thread, with progress and Cancel.
5. Build all four states: empty, working, partial and error.
6. Use theme colours. Do not write fixed colours.
7. Use a virtualized list for anything that can grow long.
8. Name every control for screen readers.
9. Test the view model without opening a window.

## Look at it

Open the app and check:

- light, dark and high contrast themes
- the smallest window size, 900 x 600
- 200% display scaling
- keyboard only, with visible focus
- long file names, and very small and very large sizes

For a destructive action, Cancel must be the default button, and the text must say whether it can be undone.
