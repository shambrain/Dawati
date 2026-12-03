# Phase 2A — Virtual machine report

**Outcome: an isolated VM was created and booted. Execution inside it is BLOCKED on guest OS credentials.**
No legacy binary was executed anywhere. No original was modified.

---

## 1. Host preflight — verified

| Item | Value |
|---|---|
| Windows edition / build | Windows 10 **Pro**, 20H2, build **19042.985**, x64 |
| Administrator | **NO** — the session is not elevated |
| CPU | Intel i5-10210U, 4C/8T |
| VT-x / SLAT | enabled / present; `HypervisorPresent = False` |
| RAM | 7.84 GB total, **1.42 GB free** at check time |
| Disk free | C: 45.3 GB · D: 128.4 GB · E: 166 GB |
| Hypervisor | **VMware Workstation 17.6.2** (`vmrun 1.17.0 build-24409262`) |
| Hyper-V / VirtualMachinePlatform / WSL | not available on this edition |
| VirtualBox / QEMU | not installed |

**Neither firmware, BIOS nor Windows features were changed. No software was installed. No reboot occurred.**

## 2. Hypervisor selection

VMware Workstation 17.6.2 is already installed and functional, so per the brief's rule *"if a suitable hypervisor is already installed and operational, use it"*, it was selected. **QEMU was not pursued**, because a working hypervisor exists and running two competing stacks is unnecessary.

The DOS/QEMU/FreeDOS route was independently **ruled out by evidence**, not by preference: the engine is 32-bit PE and the media has no DOS component (`PHASE-2A-ENGINE-PROVENANCE.md` §2).

### Capability probe
Before touching any user asset, a throwaway empty VM (`vm\probe\probe.vmx`, 128 MB, no disks, no NIC) was created and started headless. **It started successfully (exit 0)** and was stopped. This proved VM execution works without elevation, and it touched nothing belonging to the user.

## 3. The existing XP VM — inspected, then cloned

| Property | Value |
|---|---|
| Path | `D:\Vmware ISO\Windows XP Professional\` |
| Guest | `winxppro` (Windows XP Professional, 32-bit) |
| Disks | **two**: `Windows XP Professional.vmdk` (2.29 GB) + `Windows XP Professional-0.vmdk` (963 MB) |
| Snapshots | **none** — `.vmsd` was 0 bytes |
| RAM setting | `memsize = 1024` |
| Network | `ethernet0.connectionType = "nat"` |
| CD-ROM | referenced `H:\Mr.Robot\...x86_cd_vl...iso` — **drive H: does not exist**, so the reference is dangling |

### Two corrections to what we believed
1. **The "XP ISO" is not Windows XP media.** `D:\Vmware ISO\winPreVista.iso` is **71,991,296 bytes** — that is **VMware Tools for pre-Vista guests**. A Windows XP installation CD is ~600 MB. No XP installation media exists on this host.
2. **A single-disk copy would be unbootable** — the guest uses two IDE disks (`ide0:0` and `ide0:1`). Both must travel together.

### Cloning
Both disks were copied to `C:\Users\shambrain\Documents\Dawati-Forensics\vm\xp-lab\` (**3.54 GB**) and verified:

| Disk | SHA-256 source = copy |
|---|---|
| `Windows XP Professional.vmdk` | **match** (`F5FA887E…41BB`) |
| `Windows XP Professional-0.vmdk` | **match** (`2CA53DF1…A8E6`) |

**The original VM was never booted and never mounted.**

## 4. ⚠️ The user's XP disks changed during this session

When first inspected (Phase 2A), `Windows XP Professional.vmdk` was **2,200,633,344 bytes** with mtime 2026-06-28. At clone time it was **2,287,271,936 bytes** with mtime **2026-12-01 11:19**. It grew by **86,638,592 bytes**.

- No process of this session wrote to those files — the only VM touched was my empty probe, which has no disks.
- The most likely explanation is that VMware (or a user session) opened the VM and the sparse disk grew.
- **Consequence:** my clone is a faithful copy of the disk **as it was at clone time**, not of the June state. Any later forensic statement about the guest must cite which state it describes.
- **Reported, not hidden.** This is exactly the kind of silent change the project's hash discipline exists to catch.

## 5. The isolated lab VM that was built

`C:\Users\shambrain\Documents\Dawati-Forensics\vm\xp-lab\Dawati-XP-Isolated.vmx`

| Isolation control | Setting |
|---|---|
| Network adapters | **`ethernet0.present = FALSE`** (and `ethernet1`) — no NIC at all, so no internet, no LAN, no host-only adapter |
| Shared folders | `sharedFolder.maxNum = "0"` + `isolation.tools.hgfs.disable = TRUE` |
| Drag & drop | `isolation.tools.dnd.disable = TRUE` |
| Copy / paste | `isolation.tools.copy.disable = TRUE`, `isolation.tools.paste.disable = TRUE` |
| USB | `usb.present = FALSE` |
| Sound / floppy / serial / parallel | all `FALSE` |
| Guest tools upgrade | `tools.upgrade.policy = "manual"` (no auto-install) |
| CD-ROM | present but `startConnected = FALSE`, empty — so media can be attached read-only **deliberately** |
| RAM | 512 MB (host has only ~1.4 GB free) |
| Disks | the two **verified copies** |

The original `.vmx` had **NAT networking and drag-and-drop enabled**; both were removed for the lab, as the brief requires.

### Execution result
- `vmrun start … nogui` → **exit 0**, VM running.
- `vmrun checkToolsState` → **`installed`** — VMware Tools is present in the guest.
- **Snapshot `S0-Isolated-Clean` created successfully** (0 → 1 snapshots), giving a clean revert point.
- `vmrun stop … soft` → **exit 0**, clean shutdown; snapshot retained.

## 6. BLOCKER — guest credentials

`vmrun runProgramInGuest`, `copyFileFromGuestToHost` and `listProcessesInGuest` all require a **guest OS user name and password**:

```
Error: Command requires valid user name and password for the guest OS
```

The Windows XP account credentials are not known to this session, and **guessing them was not attempted** — that would be credential attacking, which is out of scope and unacceptable.

**This is the single obstacle between a booted VM and executing `dbeng50`/`dbinfo` inside it.**

### What resolves it (no work is wasted)
Either of these unblocks the lab immediately:
- **Give the guest account name and password** for the cloned XP VM (it is a copy; using it does not affect the original), or
- **Supply Windows XP installation media**, in which case a fresh guest with a known account is built and the engine installed from the sealed bundle.

Everything else is ready: the engine media is hash-verified, the isolation is configured, the snapshot exists, the procedure is written, and the databases have verified disposable copies.

## 7. Status

| Gate | State |
|---|---|
| Hypervisor operational | **GREEN** — proven with a probe VM |
| Guest OS available | **GREEN** — cloned, hash-verified |
| Isolation configured (no NIC, no shares, no DnD) | **GREEN** |
| Clean snapshot | **GREEN** — `S0-Isolated-Clean` |
| Engine media verified in-guest | pending |
| **Guest credentials** | **RED — BLOCKED** |
| Engine executed in guest | **NO** |
| Database opened anywhere | **NO** |

**An isolated environment was genuinely created and booted. It was not possible to execute anything inside it.**
