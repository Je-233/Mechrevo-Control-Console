using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace PerformanceTuner.GpuCalibration;

// The worker serializes calls to the immediate context, including disposal.
internal sealed unsafe class Direct3DCalibrationLoad : IDisposable
{
    internal const string Version = "d3d11-uint-mix-v3";

    private const int GroupCount = 1024;
    private const int ThreadsPerGroup = 64;
    private const int ElementCount = GroupCount * ThreadsPerGroup;
    private const int Rounds = 512;
    private const uint IndexMultiplier = 0x9E3779B9;
    private const uint RoundMultiplier = 0x7FEB352D;
    private const uint RoundAddend = 0x846CA68B;
    private const int CompletionTimeoutMs = 2000;
    private const int DxgiErrorNotFound = unchecked((int)0x887A0002);
    private const int DxgiErrorWasStillDrawing = unchecked((int)0x887A000A);

    private static readonly TimeSpan CompletionTimeout = TimeSpan.FromMilliseconds(CompletionTimeoutMs);
    private static readonly Guid Factory1Id = new("770aae78-f26f-4dba-a829-253c83d1b387");
    private static readonly Guid DxgiDevice2Id = new("05008617-fbfd-4051-a790-144884b4f6a9");

    private readonly AutoResetEvent _queueCompleted;
    private nint _device;
    private nint _dxgiDevice2;
    private nint _context;
    private nint _output;
    private nint _outputView;
    private nint _staging;
    private nint _shader;
    private bool _faulted;
    private uint? _lastCompletedSeed;

    internal string AdapterLuid { get; }

    internal static Direct3DCalibrationLoad Open() => new();

    private Direct3DCalibrationLoad()
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64)
            throw new PlatformNotSupportedException("GPU calibration requires Windows x64.");

        _queueCompleted = new AutoResetEvent(false);
        nint factory = 0, candidate = 0, selected = 0, actualAdapter = 0;
        nint shaderCode = 0, diagnostics = 0;
        try
        {
            Guid factoryId = Factory1Id;
            Check(CreateDXGIFactory1(&factoryId, &factory), "CreateDXGIFactory1");
            var enumAdapters = (delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)Vtable(factory)[12];
            AdapterDescription selectedDescription = default;
            for (uint index = 0; ; index++)
            {
                int result = enumAdapters(factory, index, &candidate);
                if (result == DxgiErrorNotFound)
                    break;
                Check(result, "IDXGIFactory1.EnumAdapters1");

                AdapterDescription description = Describe(candidate);
                if (IsTarget(description))
                {
                    if (selected != 0)
                        throw new InvalidOperationException("More than one DXGI adapter matches 10DE:25A2:11401D05.");
                    selectedDescription = description;
                    selected = candidate;
                    candidate = 0;
                }
                Release(ref candidate);
            }

            if (selected == 0)
                throw new InvalidOperationException("DXGI adapter 10DE:25A2:11401D05 was not found.");

            const uint driverTypeUnknown = 0;
            const uint sdkVersion = 7;
            uint featureLevel11 = 0xB000;
            Check(D3D11CreateDevice(selected, driverTypeUnknown, 0, 0, &featureLevel11, 1, sdkVersion,
                out _device, null, out _context), "D3D11CreateDevice (feature level 11_0)");

            Guid dxgiDeviceId = DxgiDevice2Id;
            var queryInterface = (delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)Vtable(_device)[0];
            fixed (nint* dxgiDevice = &_dxgiDevice2)
                Check(queryInterface(_device, &dxgiDeviceId, dxgiDevice), "QueryInterface(IDXGIDevice2)");
            var getAdapter = (delegate* unmanaged[Stdcall]<nint, nint*, int>)Vtable(_dxgiDevice2)[7];
            Check(getAdapter(_dxgiDevice2, &actualAdapter), "IDXGIDevice.GetAdapter");
            AdapterDescription actual = Describe(actualAdapter);
            if (!IsTarget(actual) || actual.LuidHigh != selectedDescription.LuidHigh ||
                actual.LuidLow != selectedDescription.LuidLow)
                throw new InvalidOperationException("The D3D11 device adapter does not match the selected NVIDIA adapter.");
            AdapterLuid = $"{actual.LuidHigh:X8}:{actual.LuidLow:X8}";

            byte[] source = Encoding.ASCII.GetBytes($$"""
                RWBuffer<uint> Output : register(u0);

                [numthreads({{ThreadsPerGroup}}, 1, 1)]
                void main(uint3 threadId : SV_DispatchThreadID)
                {
                    uint index = threadId.x;
                    uint value = Output[index] ^ (index * 0x{{IndexMultiplier:X8}}u);
                    [loop]
                    for (uint round = 0; round < {{Rounds}}u; round++)
                    {
                        value ^= value >> 16;
                        value = value * 0x{{RoundMultiplier:X8}}u + 0x{{RoundAddend:X8}}u;
                        value ^= value >> 15;
                    }
                    Output[index] = value;
                }
                """);
            int compileResult;
            fixed (byte* bytes = source)
                compileResult = D3DCompile(bytes, (nuint)source.Length, 0, 0, 0, "main", "cs_5_0", 0, 0,
                    &shaderCode, &diagnostics);
            if (compileResult != 0)
            {
                string? detail = diagnostics == 0 ? null : Marshal.PtrToStringAnsi((nint)BlobPointer(diagnostics),
                    checked((int)BlobSize(diagnostics)))?.TrimEnd('\0', '\r', '\n');
                throw new COMException($"D3DCompile (cs_5_0) failed (HRESULT 0x{compileResult:X8}). {detail}".TrimEnd(),
                    compileResult);
            }

            nint* deviceTable = Vtable(_device);
            var createBuffer = (delegate* unmanaged[Stdcall]<nint, BufferDescription*, void*, nint*, int>)deviceTable[3];
            var createView = (delegate* unmanaged[Stdcall]<nint, nint, UavDescription*, nint*, int>)deviceTable[8];
            var createShader = (delegate* unmanaged[Stdcall]<nint, void*, nuint, nint, nint*, int>)deviceTable[18];

            const uint bindUnorderedAccess = 0x80;
            const uint usageStaging = 3;
            const uint cpuAccessRead = 0x20000;
            const uint formatR32UInt = 42;
            const uint uavDimensionBuffer = 1;
            var outputDesc = new BufferDescription { ByteWidth = ElementCount * sizeof(uint), BindFlags = bindUnorderedAccess };
            var stagingDesc = new BufferDescription
            {
                ByteWidth = outputDesc.ByteWidth, Usage = usageStaging, CpuAccessFlags = cpuAccessRead
            };
            var viewDesc = new UavDescription
            {
                Format = formatR32UInt, Dimension = uavDimensionBuffer, ElementCount = ElementCount
            };
            fixed (nint* output = &_output, staging = &_staging, view = &_outputView, shader = &_shader)
            {
                Check(createBuffer(_device, &outputDesc, null, output), "CreateBuffer (GPU output)");
                Check(createBuffer(_device, &stagingDesc, null, staging), "CreateBuffer (CPU staging)");
                Check(createView(_device, _output, &viewDesc, view), "CreateUnorderedAccessView (R32_UINT)");
                Check(createShader(_device, BlobPointer(shaderCode), BlobSize(shaderCode), 0, shader), "CreateComputeShader");
            }
        }
        catch
        {
            Dispose();
            throw;
        }
        finally
        {
            Release(ref diagnostics);
            Release(ref shaderCode);
            Release(ref actualAdapter);
            Release(ref candidate);
            Release(ref selected);
            Release(ref factory);
        }
    }

    internal void ExecuteBatch(CancellationToken token)
    {
        EnsureUsable();
        token.ThrowIfCancellationRequested();

        // A failed batch may leave a pending signal, so this session cannot reuse the event.
        _faulted = true;
        uint seed = unchecked((_lastCompletedSeed ?? 0u) + 1u);
        uint* clearValues = stackalloc uint[4] { seed, 0, 0, 0 };
        nint* contextTable = Vtable(_context);
        var clearView = (delegate* unmanaged[Stdcall]<nint, nint, uint*, void>)contextTable[51];
        var setView = (delegate* unmanaged[Stdcall]<nint, uint, uint, nint*, uint*, void>)contextTable[68];
        var setShader = (delegate* unmanaged[Stdcall]<nint, nint, nint*, uint, void>)contextTable[69];
        var dispatch = (delegate* unmanaged[Stdcall]<nint, uint, uint, uint, void>)contextTable[41];

        long started = Stopwatch.GetTimestamp();
        clearView(_context, _outputView, clearValues);
        nint view = _outputView;
        setView(_context, 0, 1, &view, null);
        setShader(_context, _shader, null, 0);
        dispatch(_context, GroupCount, 1, 1);
        view = 0;
        setView(_context, 0, 1, &view, null);
        setShader(_context, 0, null, 0);
        WaitForCompletion(started, token, "compute batch");

        _lastCompletedSeed = seed;
        _faulted = false;
    }

    internal void VerifyLastBatch(CancellationToken token)
    {
        EnsureUsable();
        token.ThrowIfCancellationRequested();
        if (_lastCompletedSeed is not uint seed)
            throw new InvalidOperationException("There is no completed GPU batch to verify.");

        _faulted = true;
        nint* contextTable = Vtable(_context);
        var copyResource = (delegate* unmanaged[Stdcall]<nint, nint, nint, void>)contextTable[47];
        var flush = (delegate* unmanaged[Stdcall]<nint, void>)contextTable[111];
        var map = (delegate* unmanaged[Stdcall]<nint, nint, uint, uint, uint, MappedSubresource*, int>)contextTable[14];
        var unmap = (delegate* unmanaged[Stdcall]<nint, nint, uint, void>)contextTable[15];
        var time = TimeProvider.System;
        long started = time.GetTimestamp();
        copyResource(_context, _staging, _output);
        flush(_context);

        const uint mapRead = 1;
        const uint mapDoNotWait = 0x100000;
        MappedSubresource mapped = default;
        WaitForStagingMap(TryMap, time, started, token);
        try
        {
            token.ThrowIfCancellationRequested();
            if (time.GetElapsedTime(started) >= CompletionTimeout)
                throw CompletionTimedOut("staging buffer readback");
            if (mapped.Data == null)
                throw new InvalidOperationException("The staging buffer returned a null data pointer.");

            ReadOnlySpan<uint> values = new(mapped.Data, ElementCount);
            for (int i = 0; i < ElementCount; i++)
            {
                uint expected;
                unchecked
                {
                    expected = seed ^ ((uint)i * IndexMultiplier);
                    for (int round = 0; round < Rounds; round++)
                    {
                        expected ^= expected >> 16;
                        expected = expected * RoundMultiplier + RoundAddend;
                        expected ^= expected >> 15;
                    }
                }

                uint actual = values[i];
                if (actual != expected)
                    throw new InvalidOperationException(
                        $"GPU batch {seed}, element {i}: expected 0x{expected:X8}, read 0x{actual:X8}.");
            }
        }
        finally
        {
            unmap(_context, _staging, 0);
        }
        _faulted = false;

        int TryMap()
        {
            MappedSubresource candidate = default;
            int result = map(_context, _staging, 0, mapRead, mapDoNotWait, &candidate);
            if (result == 0)
                mapped = candidate;
            return result;
        }
    }

    internal static void WaitForStagingMap(Func<int> tryMap, TimeProvider time, long started, CancellationToken token)
    {
        while (true)
        {
            token.ThrowIfCancellationRequested();
            if (time.GetElapsedTime(started) >= CompletionTimeout)
                throw CompletionTimedOut("staging buffer readback");

            int result = tryMap();
            if (result != DxgiErrorWasStillDrawing)
            {
                Check(result, "Map (read staging buffer)");
                return;
            }

            token.WaitHandle.WaitOne(1);
        }
    }

    private void WaitForCompletion(long started, CancellationToken token, string work)
    {
        token.ThrowIfCancellationRequested();
        var enqueueSetEvent = (delegate* unmanaged[Stdcall]<nint, nint, int>)Vtable(_dxgiDevice2)[16];
        Check(enqueueSetEvent(_dxgiDevice2, _queueCompleted.SafeWaitHandle.DangerousGetHandle()),
            "IDXGIDevice2.EnqueueSetEvent");
        WaitForQueueEvent(_queueCompleted, CompletionTimeout - Stopwatch.GetElapsedTime(started), token, work);

        // DXGI also signals the event when the device is removed.
        var getDeviceRemovedReason = (delegate* unmanaged[Stdcall]<nint, int>)Vtable(_device)[39];
        Check(getDeviceRemovedReason(_device), "ID3D11Device.GetDeviceRemovedReason");
        token.ThrowIfCancellationRequested();
        if (Stopwatch.GetElapsedTime(started) >= CompletionTimeout)
            throw CompletionTimedOut(work);
    }

    internal static void WaitForQueueEvent(AutoResetEvent completed, TimeSpan remaining, CancellationToken token, string work)
    {
        token.ThrowIfCancellationRequested();
        if (remaining > TimeSpan.Zero)
        {
            // Round up to the wait's millisecond resolution; the caller checks the original deadline.
            int milliseconds = checked((int)Math.Ceiling(remaining.TotalMilliseconds));
            int signaled = WaitHandle.WaitAny([token.WaitHandle, completed], milliseconds);
            token.ThrowIfCancellationRequested();
            if (signaled == 1)
                return;
        }
        throw CompletionTimedOut(work);
    }

    private static TimeoutException CompletionTimedOut(string work) =>
        new($"D3D11 {work} did not confirm completion within {CompletionTimeoutMs} ms.");

    private void EnsureUsable()
    {
        ObjectDisposedException.ThrowIf(_context == 0, this);
        if (_faulted)
            throw new InvalidOperationException("The GPU calibration session failed and cannot submit more work.");
    }

    public void Dispose()
    {
        Release(ref _shader);
        Release(ref _staging);
        Release(ref _outputView);
        Release(ref _output);
        Release(ref _context);
        Release(ref _dxgiDevice2);
        Release(ref _device);
        // Keep the handle valid through teardown if a cancelled or timed-out wait left a signal pending.
        _queueCompleted.Dispose();
    }

    private static bool IsTarget(in AdapterDescription desc) =>
        desc.VendorId == 0x10DE && desc.DeviceId == 0x25A2 && desc.SubsystemId == 0x11401D05;

    private static AdapterDescription Describe(nint adapter)
    {
        AdapterDescription desc = default;
        var getDesc = (delegate* unmanaged[Stdcall]<nint, AdapterDescription*, int>)Vtable(adapter)[8];
        Check(getDesc(adapter, &desc), "IDXGIAdapter.GetDesc");
        return desc;
    }

    private static void Check(int result, string operation)
    {
        if (result != 0)
            throw new COMException($"{operation} failed (HRESULT 0x{result:X8}).", result);
    }

    // The DXGI and D3D11 header vtable indices include inherited COM methods.
    private static nint* Vtable(nint instance) => *(nint**)instance;

    private static void Release(ref nint instance)
    {
        if (instance != 0)
        {
            ((delegate* unmanaged[Stdcall]<nint, uint>)Vtable(instance)[2])(instance);
            instance = 0;
        }
    }

    private static void* BlobPointer(nint blob) => ((delegate* unmanaged[Stdcall]<nint, void*>)Vtable(blob)[3])(blob);
    private static nuint BlobSize(nint blob) => ((delegate* unmanaged[Stdcall]<nint, nuint>)Vtable(blob)[4])(blob);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("dxgi.dll", ExactSpelling = true)]
    private static extern int CreateDXGIFactory1(Guid* interfaceId, nint* factory);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("d3d11.dll", ExactSpelling = true)]
    private static extern int D3D11CreateDevice(nint adapter, uint driverType, nint software, uint flags,
        uint* featureLevels, uint featureLevelCount, uint sdkVersion, out nint device, uint* selectedFeatureLevel,
        out nint immediateContext);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("d3dcompiler_47.dll", ExactSpelling = true, CharSet = CharSet.Ansi)]
    private static extern int D3DCompile(void* source, nuint length, nint sourceName, nint defines, nint include,
        string entryPoint, string target, uint flags1, uint flags2, nint* code, nint* diagnostics);

    [StructLayout(LayoutKind.Sequential)]
    private struct AdapterDescription
    {
        internal fixed char Description[128];
        internal uint VendorId, DeviceId, SubsystemId, Revision;
        internal nuint DedicatedVideoMemory, DedicatedSystemMemory, SharedSystemMemory;
        internal uint LuidLow;
        internal int LuidHigh;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BufferDescription
    {
        internal uint ByteWidth, Usage, BindFlags, CpuAccessFlags, MiscFlags, StructureByteStride;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct UavDescription
    {
        internal uint Format, Dimension, FirstElement, ElementCount, Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MappedSubresource
    {
        internal void* Data;
        internal uint RowPitch, DepthPitch;
    }
}
