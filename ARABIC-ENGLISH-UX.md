# Bilingual Arabic / English UX specification

## 1. Language is a user choice, not a technical setting

- On first launch, display a simple language-choice screen with two large options: **العربية** and **English**. The language must be visually identifiable without knowing the other language.
- Detect the operating-system display culture and use it only to preselect/recommend a choice. Ask the user to confirm. Do not force Arabic because the machine locale is Arabic or force English because the installer is English.
- Persist the explicit choice across restarts. Keep a permanently visible language switch in the main application. Switching language must be immediate and must not clear a form, change selected records or rewrite any database text.
- Arabic mode: full RTL visual structure, Arabic labels, correct alignment/order, translated dialogs and help.
- English mode: full LTR visual structure and English copy.
- Do not show English-only secondary text in Arabic mode or Arabic-only text in English mode except where the user has entered a real bilingual name/value.

## 2. Translation completeness

Maintain centralized localization resources with stable keys; do not scatter literal strings through view code. Every user-facing string needs an English and professionally reviewed Arabic translation:

- First-run language choice, setup and onboarding.
- Main navigation, screen titles, buttons, menus, breadcrumbs and tabs.
- Category/subcategory/name labels and field descriptions.
- Search hints, filter names, sort labels and result counts.
- Empty states, success messages, warnings, confirmations and validation.
- Delete/archive/restore and serial-number repair dialogs.
- Print preview, page setup, label stock, printer calibration, PDF and Word export options.
- Backup/restore, import and migration status/error messages.
- Keyboard shortcuts, tooltips, accessibility labels, screen-reader text and help.

Add a localization completeness test that fails if any visible key lacks a reviewed translation. No silent English fallback in Arabic release builds. Avoid machine-translated literal strings as final copy.

## 3. Arabic quality requirements

- Use professionally proofread Modern Standard Arabic for product/UI copy. Avoid literal word-for-word English order where it sounds unnatural.
- Use RTL page/window flow for Arabic UI, but do not reverse underlying strings. Store text in logical Unicode order.
- Support Arabic letters, ligatures through shaping, diacritics, Arabic punctuation and Arabic/Latin mixed strings. Support digits `123` and Arabic-Indic digits `١٢٣` as input/display preferences without changing stored values.
- Allow a field to contain Arabic, English or both, regardless of current interface language. A mixed value such as `محمد Abdullah 12345` must remain in correct logical order and be editable/copyable.
- Direction is a property of the text run/control and the surrounding context. Do not try to solve BiDi by setting every string RTL or by reversing the text.
- Verify font fallback for all Arabic glyphs. Avoid legacy MCS fonts in the new app. Choose an appropriately licensed modern Arabic font after print and screen testing.
- Support keyboard navigation, Arabic IME/input method, caret movement, selection, clipboard, delete/backspace and search. Test on actual Windows keyboards and at least one second OS before claiming cross-platform readiness.

## 4. Safe search normalization

Keep exact source/display strings immutable unless the operator explicitly edits them. Search may use a separate normalized index:

- Unicode normalization (NFC) for the normalized search copy.
- Optional Arabic diacritic removal in the search key only.
- Optional search aliases for common alef/ya variants, explicitly documented.
- Do not conflate potentially distinct forms such as `ة` and `ه` by default; offer broader fuzzy search only as an optional mode.
- Store original user-entered text and original imported bytes/provenance separately.
- Never transliterate an Arabic name to Latin or a Latin name to Arabic automatically.

## 5. Beginner-friendly screen structure

Use a short, predictable workflow rather than exposing all database concepts at once:

1. **Choose collection/event** only if the verified business model needs one; otherwise show the current working collection without inventing a year.
2. **Choose category.** Show plain names and an obvious add/edit action.
3. **Choose subcategory.** Show parent context, record count and verified serial range.
4. **Manage/select names.** Search, edit, add, include/exclude, and see the current selection count.
5. **Preview documents.** Choose main list, index, label, envelope or other approved output.
6. **Save/export/print.** Provide distinct, plainly named choices for editable Word and final PDF.

Every screen should answer: “Where am I?”, “What is selected?”, “What happens if I press this?”, and “How do I go back?”

### Interaction psychology / accessibility

- One visually dominant next action per step; secondary actions lower emphasis.
- Use familiar plain-language labels, not icon-only controls or technical database terms.
- Progressive disclosure: show advanced filters and template settings when needed, not on the everyday path.
- Show record counts and changes before execution; confirm only irreversible/high-impact actions.
- Provide undo for edits/selection and a clear activity/receipt after serial repair, import and export.
- Keep destructive operations separated from everyday actions. Use archive/restore rather than immediate hard delete.
- Use generous spacing, readable text, consistent placement, clear focus, keyboard access and scalable UI. Never use color as the only success/warning/error indicator.
- Prefer direct words plus familiar icons; a symbol's meaning must be labelled in both languages.

## 6. Recommended glossary (review with a fluent Arabic speaker)

| English | Arabic (proposed) | Usage note |
|---|---|---|
| Dawati | دعوتي | Product name; retain proper brand spelling |
| Categories | الفئات | Top-level grouping |
| Subcategories | الفئات الفرعية | Child grouping |
| Names / Invitees | الأسماء / المدعوون | Use “الأسماء” for list screen; “المدعوون” where person/guest meaning is clear |
| Add name | إضافة اسم | Button |
| Edit | تعديل | Action |
| Save | حفظ | Action |
| Cancel | إلغاء | Action |
| Search | بحث | Search field/action |
| Selected for printing | محدد للطباعة | Selection state, not archival status |
| Serial number | الرقم التسلسلي | Numbering field |
| Missing numbers | الأرقام المفقودة | Gap report |
| Fill missing numbers | استكمال الأرقام المفقودة | User-triggered maintenance action |
| Preview | معاينة | Print preview |
| Print | طباعة | Action |
| Page setup | إعداد الصفحة | Paper/margins/orientation |
| Labels | ملصقات | Label layouts |
| Envelope | ظرف | Envelope output |
| Export PDF | تصدير إلى PDF | Final/sharing output |
| Editable Word document | مستند Word قابل للتحرير | DOCX output |
| Backup | نسخة احتياطية | Data protection |
| Restore | استعادة | Restore operation |
| Archive | أرشفة | Reversible hide/archive |
| Restore archived item | استعادة العنصر المؤرشف | Undo archive |
| Settings | الإعدادات | Main settings |
| Language | اللغة | Language choice |
| Arabic | العربية | Language choice |
| English | English | Keep standard product-language label |

The glossary is a draft, not a substitute for human linguistic review. Verify terminology with the intended operator and maintain consistency across UI, help and printed documents.
