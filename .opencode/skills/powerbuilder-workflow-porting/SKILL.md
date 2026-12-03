---
name: powerbuilder-workflow-porting
description: Translate recovered PowerBuilder windows, menus, DataWindows and SQL into testable Dawati use cases without losing legacy business behavior.
---

# Workflow porting method

1. Export and read the original source before implementing a replacement.
2. Record each window/menu/DataWindow, control, event, SQL statement, validation, navigation, transaction and report output.
3. Convert observed behavior into a named use case and domain rule; cite the source object/event/query.
4. Keep display logic, selection logic, data writes and printing in separate application services.
5. Preserve all legacy fields even if the new UI presents them more clearly. Unknown fields remain opaque, not deleted.
6. Recreate sorting and range-selection semantics with tests for boundaries and ties.
7. Model serial-gap repair as an explicit command with preview, confirmation, audit and rollback.
8. Replace implicit destructive cascades with a reviewed impact preview and reversible policy unless the owner explicitly requires hard deletion.
9. Preserve print presets and compare with golden outputs before modernizing visuals.
10. Add an end-to-end test for each important legacy flow and an owner sign-off record.
