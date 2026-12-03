# Phase 2A — VM lab specification (summary)

**Full executable procedure:** `C:\Users\shambrain\Documents\Dawati-Forensics\reports\database-guardian-phase2a\PHASE-2A-VM-LAB-SPECIFICATION.md`
**Status: SPECIFIED, NOT RUNNABLE.** No VM was booted, cloned or modified.

---

## 1. What already exists (all verified read-only)

| Component | Finding |
|---|---|
| Hypervisor | **VMware Workstation 17.6.2**, `vmrun.exe` and `vmware-vdiskmanager.exe` present at `C:\Program Files (x86)\VMware\VMware Workstation\` |
| Existing guest | `D:\Vmware ISO\Windows XP Professional\` — **Windows XP Pro SP3, 32-bit** |
| Disks | **TWO**: `Windows XP Professional.vmdk` (2.2 GB) + `Windows XP Professional-0.vmdk` (963 MB). **Copying only one produces an unbootable VM.** |
| Snapshots | **NONE** — `.vmsd` is 0 bytes |
| Memory setting | `memsize = "1024"` |
| Networking | `ethernet0.connectionType = "nat"` — **must be changed for isolation** |
| CD-ROM | points to `H:\Mr.Robot\win-xp\...iso` — drive **H: does not exist**, so the reference is dangling |
| Host virtualization | VT-x enabled, SLAT present, **HypervisorPresent=False** (VMware can use VT-x directly) |
| Host RAM | 7.84 GB total, **1.42 GB free** at check time |
| Engine media | SQL Anywhere **5.5.03 build 1666**, 141/141 files hash-verified |

## 2. Guest and engine

- **Guest: Windows XP Professional SP3, 32-bit** — matches the PB6 runtime and the SQL Anywhere 5.5 Win32 engine.
- **Engine: SQL Anywhere 5.5.03 build 1666**, installed from the sealed bundle's root (Win32) media — not the `DEV16` 16-bit tree.
- Engine-runs-on-XP is **STRONG INFERENCE**, untested. If it fails, the fallback is Windows 2000 or Windows 98SE, both of which the media explicitly targets ("Windows 95 and Windows NT").

## 3. Resources

| Resource | Recommendation | Reason |
|---|---|---|
| vCPU | 1 | a 1997 single-threaded engine gains nothing from more, and the host has 4 cores |
| RAM | 1024–1536 MB | the VM is already configured for 1024; the host has only 1.42 GB free, so **the host must be idle** |
| Virtual disk | keep the existing two disks unchanged | resizing risks the guest |
| Snapshots | before install, after install, **before every database experiment** | the only safe rollback |

## 4. Network isolation — non-negotiable

The brief requires no internet or normal network access during database examination.

- Set the NIC to **disconnected / LAN-segment-off**, not merely "Host-only". Host-only still presents a virtual adapter to the host.
- **No shared folders with write access.** If transfer is needed: attach a **read-only ISO** containing the disposable DB copy, or copy in and then detach the device.
- Snapshot immediately after isolating, so a revert restores the isolated state.

## 5. Procedure, in order

1. **Hash the source databases** (record before-state).
2. **Clone the VM** — full clone or linked clone. **Never boot the original**; booting writes to the user's disks.
3. **Re-hash the originals** to prove the clone did not touch them; hash the clone's disks.
4. Boot the clone, take snapshot **S0-clean**.
5. Install SQL Anywhere 5.5.03 from the bundle media (inside the guest only). Snapshot **S1-installed**.
6. Verify the engine version inside the guest (`dbeng50` version / `dbinfo`).
7. Attach a **disposable copy** — never a master. Snapshot **S2-preattach**.
8. **Hash before attach, attach, hash after attach** to measure whether the engine mutated the file merely by opening it. Record the verdict.
9. Run catalog queries **after** dumping `SYS.SYSTABLE` to confirm object names.
10. Export findings as text/CSV into the guest; transfer out via the read-only device; hash the exports.
11. Revert the snapshot between database variants so each experiment starts clean.

## 6. Evidence to capture per database variant

Engine version · page size · database metadata · encoding · collation · encryption state · database options · transaction-log relationship · recovery/compatibility warnings · tables and columns with exact types and widths · nullability · defaults · primary keys · foreign keys **and referential actions** · unique and check constraints (as applicable to this generation) · indexes · triggers (**this settles `REFACTION`**) · views (`SYS.SYSVIEWS`) · stored procedures · row counts per table · NULL vs empty vs spaces-only counts · duplicate groups · category/family/name counts · serial min/max/distribution · date min/max · orphaned references.

> **`SYS.SYSCHECK` does not exist in this engine** and `SYS.SYSVIEWS` is plural. Both were corrected from the engine's own help file.

## 7. The four owner actions that gate this lab

1. **Approve cloning and booting** the XP VM (D1/D2 in the decisions document).
2. **Isolate the guest** (change the NIC from NAT) — a host-level VM setting change.
3. **Free host RAM** to ≥3 GB before power-on (only 1.42 GB free now).
4. **Resolve SQL Anywhere 5.5 licensing** for forensic use — the licence text is absent from the media.

## 8. Current readiness

| Gate | Status |
|---|---|
| Hypervisor available | **GREEN** |
| Guest OS available | **GREEN** (must be cloned) |
| Engine media complete and hash-verified | **GREEN** |
| Engine version known | **GREEN** — 5.5.03 build 1666 |
| Isolation procedure specified | **GREEN** |
| Host RAM sufficient | **RED** — 1.42 GB free |
| Owner approval to clone/boot | **RED** |
| Licensing for forensic use | **RED/UNKNOWN** |
| **Lab runnable today** | **NO** |

**The lab is not ready, and no database inspection has been performed.**
