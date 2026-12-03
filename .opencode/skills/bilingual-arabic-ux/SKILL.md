---
name: bilingual-arabic-ux
description: Build a genuinely bilingual Arabic/English interface with correct RTL/LTR, mixed-script input, fluent localization and accessible novice workflows.
---

# Bilingual UX workflow

1. Treat Arabic and English as complete product languages, not a translated menu layered over an English application.
2. Provide first-run language choice (`العربية`, `English`), OS-culture suggestion, persistent preference and a permanent in-app switch.
3. Place every visible string in localization resources; test that every key exists in both locales and has reviewed copy.
4. Arabic UI is RTL and English UI is LTR. Use logical Unicode order; never reverse strings manually.
5. User-entered fields accept Arabic, English and mixed values independent of interface language. Use proper shaping, the Unicode Bidirectional Algorithm and per-run direction.
6. Test digits in both styles, punctuation, parentheses, hyphen, slash, diacritics, long names, keyboard/IME, caret, selection and clipboard.
7. Store the exact value. Search normalization operates only on a separate index and never modifies stored values.
8. Use plain-language labels, one obvious next action, progressive disclosure, visible record counts, safe confirmation, undo and clear feedback.
9. Include keyboard navigation, focus indicator, accessible names, screen-reader labels, zoom/scalable text and adequate contrast.
10. Have fluent Arabic copy reviewed by a human. Never assume machine translation or literal English syntax is natural Arabic.

## Release block

If any key is missing in Arabic, a mixed-script name is reversed, a digit is misplaced, copy/paste corrupts text or a core flow is not understandable in Arabic, the feature is not ready.
