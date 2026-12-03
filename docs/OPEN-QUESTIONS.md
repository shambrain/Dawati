# Facts that still need confirmation

The agents must proceed with safe forensic work without blocking on these questions, but must not silently choose a business rule where the answer affects historical records or print output.

## Data / annual reuse

1. Do the DB snapshots represent different years, test copies, or backup points? Which is the current working database and which contain records that must be retained?
2. Is a new marriage/event collection created each year, or does the same category/name dataset get edited/reused? Are old editions kept in the same database or separate files?
3. Does every name belong to exactly one category and subcategory? Can it belong to multiple categories or appear in different yearly editions?
4. What is the exact business meaning of `last_word`? The field name and UI label are not sufficient to decide.
5. Is `full_name` entered manually, calculated from `name_1`…`name_5`, or maintained by script? If both exist, which value is authoritative when they differ?
6. What does `mr` contain (honorific/title/prefix)? Are other titles allowed?
7. Which `mark` values are possible and do they represent selection to print, a selected/active flag, or multiple meanings by table?
8. Does deleting a subcategory intentionally delete its names, or should the new program archive them?

## Operator workflow

9. What OS and Windows version are in actual daily use? Is future Linux/macOS support required immediately or only an architectural option?
10. Is there one operator/workstation at a time or several users editing the same live data simultaneously?
11. Does the operator need a login/role system, or is one trusted local user sufficient?
12. Which output formats and label/envelope presets are actually used today? Which printer models and paper stocks?
13. Are there custom print layouts not included in this archive?
14. Does the operator need to edit the Word document after export, or is Word mainly needed as a save/print alternative?
15. Which date calendar and numeral style should appear on documents? Preserve existing dates first; do not automatically convert Gregorian/Hijri.

## Arabic / English

16. Should Arabic or English be selected by default on first run? The app should still show both large choices and allow a persistent switch.
17. Which Arabic terminology does the operator naturally use for category, subcategory, invitation, serial number and print operations? Review the glossary with a fluent speaker.
18. Should the app allow only Arabic/English, or may user names contain additional scripts?

## Deployment / backup

19. Where should backups be stored (local removable drive, network share, NAS or encrypted cloud folder)? Who controls any encryption recovery key?
20. Should Dawati remain fully offline? Are online updates or a multi-user central server required?

Until confirmed, use safe defaults: local-first single-user mode, separate source DB snapshot imports, no inferred event-year mapping, no deduplication, no hard deletes, no automatic serial repair, preserve both `full_name` and component fields, and show a first-launch language choice.
