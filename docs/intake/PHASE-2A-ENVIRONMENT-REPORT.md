# Phase 2A — Environment report

**Checked:** 2026-12-01, all read-only. No system setting was changed, no feature enabled, no software installed, no VM booted.

---

## 1. Operating system — actual state

| Property | Value | How verified |
|---|---|---|
| Caption | Microsoft Windows 10 Pro | `Win32_OperatingSystem` |
| Edition ID | Professional | registry `CurrentVersion` |
| DisplayVersion | **20H2** | registry |
| Build | **19042.985** (UBR 985) | `Win32_OperatingSystem` + registry |
| Architecture | 64-bit (x64) | `Win32_OperatingSystem` |
| Install date | 2025-02-03 | `Win32_OperatingSystem` |
| Last boot | 2026-10-12 | `Win32_OperatingSystem` |

**CONFIRMED: the host is Windows 10 Pro 20H2, build 19042.985.**

### Resolving the 20H2 / 22H2 discrepancy

There is no contradiction in the machine — there was an error in **my own Phase 1 text**, and it is now corrected.

- An early Phase 1 draft of `TECHNICAL-DECISIONS.md` stated that ".NET 10's supported set includes Windows 10 **22H2**". That was **wrong**. Microsoft's page (`learn.microsoft.com/dotnet/core/install/windows`, checked 2026-11-30) lists only **Windows 10 (21H2, 1809, 1607 — LTSC/Enterprise)** and states verbatim: *"Windows 10 support is limited to Long-Term Servicing Channel (LTSC) and Enterprise editions only."* There is **no 22H2 entry**. The draft was corrected in Phase 1 and the correction is preserved in `TECHNICAL-DECISIONS.md` §3.
- Separately, 22H2 is the final consumer release of Windows 10 (Nov 2022), which is why "22H2" is often quoted as "the supported Windows 10". **It is not supported for .NET 10 either**, because it is not an LTSC/Enterprise edition.
- The remaining 22H2 mention in `TECHNICAL-DECISIONS.md` line 84 is correct in context: *"upgrading to Windows 10 22H2 Pro would not fix it."*

**Net position:** host is 20H2 Pro; neither 20H2 nor 22H2 Pro is in the .NET 10 support matrix; this is unchanged from Phase 1 and remains decision G0.

### Support status

| Axis | Status |
|---|---|
| Windows servicing | **Ended May 2022** — ~4.5 years without security updates |
| .NET 10 supported OS list | **Not listed** (consumer Windows 10 excluded entirely) |
| Avalonia 12 platform tier | Reported as Tier 3, "commercial support only" by the Phase 1 architecture review — **not independently re-verified here** |
| Practical | .NET 10 and Avalonia 12.2.0 **run here** — the Phase 1 spike built, rendered and persisted successfully. Running is not supporting. |

---

## 2. Hardware

| Property | Value |
|---|---|
| CPU | Intel Core i5-10210U @ 1.60 GHz |
| Cores / threads | 4 / 8 |
| Virtualization firmware enabled | **True** |
| VM monitor mode extensions (VT-x) | **True** |
| Second-level address translation (EPT) | **True** |
| Hypervisor already present | **False** (`HypervisorPresent=False`) |
| RAM | **7.8 GB** |
| Disk C: | 45.3 GB free of 440.6 GB |
| Disk D: | **128.4 GB free** of 297.5 GB |
| Disk E: | 166.0 GB free of 190.8 GB |

**Assessment:** hardware virtualization is available and not yet claimed by a hypervisor, so a type-2 hypervisor can use VT-x directly. RAM is the binding constraint — 7.8 GB total means a guest must be small (1–1.5 GB) and the host should not run heavy builds while the VM runs.

## 3. Virtualization products and existing VMs

| Item | Finding |
|---|---|
| **VMware Workstation** | **17.6.2 — installed** (uninstall registry) |
| Hyper-V / VirtualMachinePlatform / WSL | **Not available** as optional features on this Windows 10 Pro install (`Get-WindowsOptionalFeature` returned "not available") |
| `hypervisorlaunchtype` | not set (Hyper-V not launching) |
| Existing VM images | `D:\Vmware ISO\Windows XP Professional\Windows XP Professional.vmdk` and `…-0.vmdk` |
| Other VM folders checked | `VirtualBox VMs`, `Documents\Virtual Machines`, `Documents\Hyper-V`, `ProgramData\…\Hyper-V`, `C:\VirtualBox VMs` — **all absent** |
| WSL | not present |

**This materially changes the lab outlook from Phase 1.** Phase 1 recorded "no virtualization available". That was wrong — it had not checked for VMware. VMware Workstation 17.6.2 plus an existing **Windows XP** image means a SQL Anywhere 5.0 lab is *physically* achievable on this machine without installing anything.

**Important:** the existing XP VMDK is a user asset. It must be **cloned** (linked or full), never booted directly, because booting writes to it. No VM has been booted in this phase.

## 4. Development toolchain

| Tool | Version | Note |
|---|---|---|
| .NET SDK | 10.0.402 (and 8.0.422) | latest 10.0.4xx is 10.0.404 |
| .NET runtime | 10.0.13 | latest in line is 10.0.15 — **two security patches behind** |
| ASP.NET Core runtime | 10.0.13 | — |
| Python | 3.14.3 | used for all binary analysis |
| Node.js | 24.13.1 | — |
| Git | 2.52.0.windows.1 | **no repository present** (see security report) |
| OMO Slim | 3.0.6 | schema-validated in Phase 1 |
| OpenCode | **version not exposed** | the `opencode` CLI is not on `PATH`; the harness does not surface its own version. Recorded as UNKNOWN rather than guessed. |

## 5. Two separate OS baselines (they must not be conflated)

| | **Development host** (this machine) | **End-user / product baseline** (provisional) |
|---|---|---|
| Purpose | build, test, spike | where Dawati will actually run |
| Current | Windows 10 Pro 20H2 build 19042.985 | not yet decided |
| Support | **unsupported** on every axis | must be supported |
| Provisional target | — | **Windows 11 25H2** (or later .NET 10-supported release) |
| Status | usable for development, not for delivery | **provisional, pending proof and owner approval** |

The end-user baseline is provisional. It is recorded so that packaging and support decisions have a target, not because it has been validated.

## 6. What this means for Phase 2A

| Capability | Status |
|---|---|
| Build and run .NET/Avalonia spikes | **available** |
| Build and run document PoCs | **available** |
| Static analysis of database files | **available** (done — see logical comparison) |
| SQL Anywhere engine | **INSTALLED at `C:\sqlany50`** — 44 files incl. `win32\dbeng50.exe` and the full utility set; version resource reads **`5.5.03 Build #1666`**. Not on `PATH`. **Running it on this host is prohibited by project rule** (see Correction F). |
| Build a SQL Anywhere 5.5 VM | **components present**: VMware 17.6.2 + XP image + exact-version engine media |
| Actually run the VM lab | **BLOCKED** — requires owner approval to clone/boot the XP VM and to run a 1997 installer in a guest; also RAM-constrained. A host-level action by the user is required. |

## 7. Constraints honoured in this phase

- No Windows update, upgrade or edition change.
- No BIOS/UEFI change; virtualization was already enabled and was not modified.
- No Hyper-V/WSL feature enabled.
- No hypervisor installed.
- No VM booted or cloned.
- No legacy binary or installer executed.
