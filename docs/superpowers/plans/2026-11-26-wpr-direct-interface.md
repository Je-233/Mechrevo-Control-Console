# WPR direct IControlManager Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development. Execute the single task with a fresh implementation agent and independent reviews.

**Goal:** Replace the standalone observer's failing automation dispatch with the two statically audited direct interface methods.
**Architecture:** Retain the current CLI/orchestration and introduce a minimal native-platform test seam plus explicit delegates. The current process owns one interface reference; diagnostic-only semantics remain unchanged.
**Tech Stack:** C#, package-free .NET10.0.15, Windows x64 interop, in-memory fake tests.
**Spec:** [Short design](../specs/2026-11-26-wpr-direct-interface-design.md).

## Global Constraints

Only workspace writes; no commits/push or deletion of historical evidence. Only workspace dotnet for offline fake tests/builds; no shell, external program, real WPR/COM/ETW/Blender/hardware/UAC or network. Every build uses new OutDir and redirected environment. No old runtime binary overwrite.
100ms/85°C, 50ms target, four warmups/three scored suites, actualWriteLocationVerified=false, CPU Unavailable unchanged.

## Review Focus

- wrong IID/slot could reach a mutating operation: validate real traversal against independent fake layout.
- VARIANT_BOOL width/true and BSTR encoding: callbacks check arguments and exact output.
- HRESULT failures and null values: preserve partial evidence without stale reuse.
- apartment/interface/BSTR lifetime: one owned ref and balanced allocation/free, including failures.
- passing high-level mocks alone misses native defects: test production NativeWprDirectory and final JSON together.

### Task 1: Replace automation with the two audited direct calls

**Files** under .tools/blender/scheduler-diagnostics-2026-11-26/temporary-directory-check/tool/:
- Modify NativeWprDirectory.cs (native boundary and minimal injected platform).
- Modify DirectoryObserver.cs (WprDirectoryValue return and success HRESULT propagation).
- Modify tests/Program.cs (existing fakes/output assertions and register added cases).
- Create tests/NativeWprDirectoryTests.cs (synthetic-vtable behavior tests).
- Modify tests/WprDirectoryCheck.Tests.csproj only to include new test source.
- Update README.md. Other source/project files only if a concrete compiler requirement; explain it. Controller owns shared docs.

**Exact contracts**:
- CLSID 971a7808-88be-4aad-9e1e-7c7e258512e3; IID c66bc1c2-d913-4bf0-9e08-014523e4a205.
- factory BSTR instance, REFCLSID, outer=0, CLSCTX=1, REFIID, LPVOID*. Same absolute system DLL path as before.
- x64 slot 18: HRESULT(this, BSTR*); slot 14: HRESULT(this, BSTR*, VARIANT_BOOL) with short -1. Slot 2: ULONG Release(this).
- Use precise unmanaged delegates and Marshal.ReadIntPtr/GetDelegateForFunctionPointer; do not introduce unsafe project flags or full interop library. Native tests use same signature delegate types rooted for the entire fixture lifetime, but independent literal slot numbers/arguments.
- internal readonly record struct WprDirectoryValue(string Value,int HResult). IWprDirectorySession ReadDirectory()/QueryXml() return this value. DirectoryObserver records exact successful HResult/hex; create/release keep null when no native result exposed. Failed observation Value remains null, errors retained; overall actualWriteLocationVerified remains false.
- Keep native-only initialization/factory/string conversion/free/uninitialization behind internal IWprDirectoryPlatform in NativeWprDirectory.cs: int Initialize(); int Create(string instance,in Guid classId,nint outer,uint classContext,in Guid interfaceId,out nint result); string DecodeBstr(nint value); void FreeBstr(nint value); void Uninitialize(). Default adapter uses existing P/Invokes, Marshal.PtrToStringBSTR/FreeBSTR. Native constructor(string) delegates to internal constructor(string,IWprDirectoryPlatform). Release stays actual vtable slot2, not a fake high-level Dispose.
- Preserve S_OK/S_FALSE initialization balance; failing initialization must not uninitialize or call factory. Failed factory (null output) or success+null rejects and balances successful init. Factory ownership is one reference, not mixed RCW/raw ownership.
- Output pointer begins zero. On failed HRESULT do not decode it; if callee returned a valid owned BSTR, release it. Successful null BSTR is invalid/incomplete; allocated empty BSTR is valid. Keep raw HRESULT for native failures; avoid stale COM IErrorInfo overriding it (e.g. explicit COMException or ThrowExceptionForHR with -1 errorInfo).
- No InvokeMember, GetObjectForIUnknown, ReleaseComObject or IDispatch.Invoke in the replacement. No setter/Query/control/retry.
- All high-level tests must use fakes. Native tests allocate only test memory/BSTRs and delegates; no actual CoInitializeEx, WPR factory or registry/API query. Adapter factory must be fake-injected.

**TDD and acceptance**:
- [ ] Write tests first; preserve an actual expected RED log. A necessary API seam compile failure may be recorded but should not be the only behavioral evidence. A minimal seam can retain the old IID request so a fake factory rejects it before any RCW/native automation access, proving the desired direct-IID test fails safely.
- [ ] Direct-route test exercises production NativeWprDirectory through synthetic vtable: fake factory verifies instance/class/IID/outer/context; returns E_NOINTERFACE for wrong IID (never let old automation consume a synthetic pointer). Only slots14/18/2 are valid target callbacks; assertion proves no IDispatch invocation, actual this, short -1 and exact getter-query-getter-release order.
- [ ] Valid outputs include Chinese/whitespace, embedded NUL and empty BSTR; preserve returned nonnegative HRESULT 1 instead of normalizing to0. End-to-end Program.Run JSON must expose these values and codes, diagnostic flags false for physical verification, cleanup before serialization.
- [ ] Getter/Query failed HRESULT is retained, no failed BSTR decoded/reused, later permitted observations still run; owned outputs freed once and interface released once. A decode failure also frees output.
- [ ] Initialization failure, S_FALSE init, factory failure and success-null cover ownership; repeated Dispose doesn't release/uninitialize twice. No automatic retries.
- [ ] Build Tests and Tool Release with zero warnings/errors using fresh output paths; run the entire standalone test suite once at final state. Do not run product454 tests, unchanged product/CPU projects or real tool Main.
- [ ] Self-review and write task-1-report.md + verification.json with exact commands, exit codes, RED/GREEN evidence, source and artifact hashes, and any execution deviation.


## Controller closeout

- [ ] Check source/artifact hashes and complete logs; do not rerun passing suites without a new concern.
- [ ] One task-scoped independent review; address Important/Critical findings.
- [ ] Sync shared README/AGENTS and current result boundaries, preserving historical evidence.
- [ ] One final whole-change independent review and final file/link/hash verification.
- [ ] Report offline result and next disclosed short-run preparation; no live permission inferred.
