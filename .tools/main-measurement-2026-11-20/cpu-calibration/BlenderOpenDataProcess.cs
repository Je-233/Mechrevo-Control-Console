using System.Runtime.InteropServices;
using System.Text;

namespace PerformanceTuner.CpuCalibration;

public sealed record BlenderProcessRequest(string ExecutablePath, IReadOnlyList<string> Arguments, string WorkingDirectory, string CacheRoot, string StandardOutputPath, string StandardErrorPath)
{
    internal string? RenderPipeName { get; init; }
}
public sealed record BlenderProcessResult(int ExitCode, string StandardOutput, string StandardError, int? ActiveProcessCount);
public interface IBlenderBenchmarkProcess { IBlenderBenchmarkSession Start(BlenderProcessRequest request); }
public interface IBlenderBenchmarkSession : IDisposable
{
    Task<BlenderProcessResult> Completion { get; }
    int? ActiveProcessCount { get; }
    Task TerminateAsync(CancellationToken token);
    bool ContainsProcess(int processId) => false;
}
internal interface IBlenderWin32
{
    nint OpenStandard(string path, bool inherit);
    nint CreateJob(uint flags);
    (nint Process, nint Thread) Create(BlenderProcessRequest request, uint flags, Dictionary<nint,nint[]> attributes, nint[] stdio, Dictionary<string,string> environment);
    bool Resume(nint thread);
    bool Terminate(nint job);
    uint Wait(nint process, uint milliseconds);
    int? Active(nint job);
    int ExitCode(nint process);
    void Close(nint handle);
    bool ContainsProcess(nint job, int processId) => false;
}

public sealed class BlenderOpenDataProcess : IBlenderBenchmarkProcess
{
    private const uint KillOnJobClose = 0x2000, CreateSuspended = 4, CreateUnicodeEnvironment = 0x400, ExtendedStartupInfoPresent = 0x80000, CreateNoWindow = 0x08000000;
    private const int JobList = 0x2000d, HandleList = 0x20002;
    private readonly IBlenderWin32 api;
    private readonly Func<string,bool> isLink;
    public BlenderOpenDataProcess() : this(new WindowsApi(), BlenderPaths.IsLink) { }
    internal BlenderOpenDataProcess(IBlenderWin32 api, Func<string,bool> isLink) => (this.api, this.isLink) = (api, isLink);
    public IBlenderBenchmarkSession Start(BlenderProcessRequest request)
    {
        if (api is WindowsApi && !OperatingSystem.IsWindowsVersionAtLeast(10)) throw new PlatformNotSupportedException();
        string Check(string p) => BlenderPaths.Check(request.CacheRoot,p,isLink);
        var r = request with { ExecutablePath = Check(request.ExecutablePath), WorkingDirectory = Check(request.WorkingDirectory), StandardOutputPath = Check(request.StandardOutputPath), StandardErrorPath = Check(request.StandardErrorPath) };
        if (r.StandardOutputPath.Equals(r.StandardErrorPath, StringComparison.OrdinalIgnoreCase)) throw new IOException("Output paths must differ.");
        var env = Environment.GetEnvironmentVariables().Cast<System.Collections.DictionaryEntry>().ToDictionary(e => (string)e.Key,e => (string)e.Value!,StringComparer.OrdinalIgnoreCase);
        env.Remove("PERFORMANCE_TUNER_RENDER_PIPE");
        if (r.RenderPipeName is not null) env["PERFORMANCE_TUNER_RENDER_PIPE"] = r.RenderPipeName;
        var dirs = new[] { "APPDATA", "LOCALAPPDATA", "TEMP", "TMP" }.Select(key => env[key] = BlenderPaths.EnvironmentDirectory(r.CacheRoot, key, isLink)).ToArray();
        foreach (var dir in dirs.Append(Path.GetDirectoryName(r.StandardErrorPath)!).Append(Path.GetDirectoryName(r.StandardOutputPath)!)) Directory.CreateDirectory(dir);
        nint job = 0, process = 0, thread = 0;
        nint[] stdio = new nint[3];
        try
        {
            job = api.CreateJob(KillOnJobClose);
            stdio[0] = api.OpenStandard("NUL", true);
            stdio[1] = api.OpenStandard(r.StandardOutputPath, true);
            stdio[2] = api.OpenStandard(r.StandardErrorPath, true);
            (process,thread) = api.Create(r, CreateSuspended | CreateUnicodeEnvironment | ExtendedStartupInfoPresent | CreateNoWindow, new() { [HandleList] = stdio, [JobList] = [job] }, stdio, env);
            if (!api.Resume(thread))
            {
                if (!api.Terminate(job) || api.Wait(process, uint.MaxValue) != 0 || api.Active(job) != 0) throw new IOException("Resume failed; termination could not be confirmed.");
                throw new IOException("ResumeThread failed; contained process terminated.");
            }
            var session = new Session(api,job,process,r);
            job = process = 0;
            return session;
        }
        finally
        {
            foreach (var h in stdio.Append(thread).Append(job).Append(process)) if (h != 0) api.Close(h);
        }
    }
    private sealed class Session : IBlenderBenchmarkSession
    {
        private readonly IBlenderWin32 api;
        private readonly nint job, process;
        private readonly object gate = new();
        private bool disposed;
        public Task<BlenderProcessResult> Completion { get; }
        public Session(IBlenderWin32 api,nint job,nint process,BlenderProcessRequest request)
        {
            (this.api,this.job,this.process) = (api,job,process);
            Completion = MonitorAsync(request);
        }
        public int? ActiveProcessCount { get { lock (gate) return disposed ? null : api.Active(job); } }
        public bool ContainsProcess(int processId) { lock (gate) return !disposed && api.ContainsProcess(job, processId); }
        private async Task<BlenderProcessResult> MonitorAsync(BlenderProcessRequest r)
        {
            int exit;
            while (true)
            {
                lock (gate)
                {
                    ObjectDisposedException.ThrowIf(disposed,this);
                    var wait = api.Wait(process,0);
                    if (wait != 0 && wait != 258) throw new IOException("WaitForSingleObject failed.");
                    if (wait == 0)
                    {
                        var count = api.Active(job) ?? throw new IOException("Job process count unknown.");
                        if (count == 0) { exit = api.ExitCode(process); break; }
                    }
                }
                await Task.Delay(10).ConfigureAwait(false);
            }
            return new(exit, await File.ReadAllTextAsync(r.StandardOutputPath).ConfigureAwait(false), await File.ReadAllTextAsync(r.StandardErrorPath).ConfigureAwait(false), 0);
        }
        public async Task TerminateAsync(CancellationToken token)
        {
            lock (gate)
            {
                ObjectDisposedException.ThrowIf(disposed,this);
                // A canceled workload must still drain its job before releasing the handles.
                if (!api.Terminate(job)) throw new IOException("TerminateJobObject failed.");
            }
            await Completion.ConfigureAwait(false);
        }
        public void Dispose()
        {
            lock (gate)
            {
                if (disposed) return;
                disposed = true;
                api.Close(job); api.Close(process);
            }
        }
    }
}

internal sealed class WindowsApi : IBlenderWin32
{
    public bool ContainsProcess(nint job, int processId)
    {
        nint candidate = OpenProcess(0x1000, false, processId);
        if (candidate == 0) return false;
        try { return IsProcessInJob(candidate, job, out bool member) && member; }
        finally { Close(candidate); }
    }
    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    private static extern nint OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, int processId);
    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsProcessInJob(nint process, nint job, [MarshalAs(UnmanagedType.Bool)] out bool member);
    private static IOException Error(string operation) => new($"{operation}: Win32 {Marshal.GetLastWin32Error()}");
    public nint OpenStandard(string path, bool inherit)
    {
        var sa = new Native.Security { Size = Marshal.SizeOf<Native.Security>(), Inherit = inherit ? 1 : 0 };
        var input = path == "NUL";
        var file = Native.CreateFile(path, input ? 0x80000000u : 0x40000000u, 1, ref sa, input ? 3u : 1u, 0x80, 0);
        if (file == -1) throw Error("CreateFileW");
        return file;
    }
    public nint CreateJob(uint flags)
    {
        var job = Native.CreateJobObject(0,null);
        if (job == 0) throw Error("CreateJobObjectW");
        var limits = new Native.ExtendedLimitInformation { BasicLimitInformation = new Native.BasicLimitInformation { LimitFlags = flags } };
        if (Native.SetInformationJobObject(job,9,ref limits,(uint)Marshal.SizeOf<Native.ExtendedLimitInformation>())) return job;
        var error = Error("SetInformationJobObject"); Close(job); throw error;
    }
    public (nint Process,nint Thread) Create(BlenderProcessRequest request,uint flags,Dictionary<nint,nint[]> attributes,nint[] stdio, Dictionary<string,string> environment)
    {
        nuint bytes = 0;
        Native.InitializeProcThreadAttributeList(0,attributes.Count,0,ref bytes);
        if (bytes == 0) throw Error("Attribute list size");
        var list = Marshal.AllocHGlobal(checked((nint)bytes));
        var allocated = new List<nint>();
        bool initialized = false;
        try
        {
            initialized = Native.InitializeProcThreadAttributeList(list,attributes.Count,0,ref bytes);
            if (!initialized) throw Error("InitializeProcThreadAttributeList");
            foreach (var (key,handles) in attributes)
            {
                var size = handles.Length * IntPtr.Size;
                var buffer = Marshal.AllocHGlobal(size); allocated.Add(buffer);
                Marshal.Copy(handles,0,buffer,handles.Length);
                if (!Native.UpdateProcThreadAttribute(list,0,key,buffer,(nuint)size,0,0)) throw Error("UpdateProcThreadAttribute");
            }
            var startup = new Native.StartupInfoEx { StartupInfo = new Native.StartupInfo { Cb = Marshal.SizeOf<Native.StartupInfoEx>(), Flags = 0x100, StdInput = stdio[0], StdOutput = stdio[1], StdError = stdio[2] }, AttributeList = list };
            var block = string.Join('\0',environment.OrderBy(p=>p.Key,StringComparer.OrdinalIgnoreCase).Select(p=>p.Key+"="+p.Value))+"\0\0";
            var env = Marshal.StringToHGlobalUni(block); allocated.Add(env);
            var cmd = new StringBuilder();
            foreach (var arg in request.Arguments.Prepend(request.ExecutablePath))
            {
                if (arg.Contains('\0')) throw new ArgumentException("Embedded NUL in command line.");
                if (cmd.Length > 0) cmd.Append(' ');
                cmd.Append('"'); int slashes = 0;
                foreach (var c in arg)
                {
                    if (c == '\\') { slashes++; continue; }
                    cmd.Append('\\', c == '"' ? slashes * 2 + 1 : slashes).Append(c); slashes = 0;
                }
                cmd.Append('\\',slashes * 2).Append('"');
            }
            if (!Native.CreateProcess(request.ExecutablePath,cmd,0,0,true,flags,env,request.WorkingDirectory,ref startup,out var info)) throw Error("CreateProcessW");
            return (info.Process, info.Thread);
        }
        finally
        {
            if (initialized) Native.DeleteProcThreadAttributeList(list);
            foreach (var p in allocated) Marshal.FreeHGlobal(p);
            Marshal.FreeHGlobal(list);
        }
    }
    public bool Resume(nint thread) => Native.ResumeThread(thread) != uint.MaxValue;
    public bool Terminate(nint job) => Native.TerminateJobObject(job,1);
    public uint Wait(nint process,uint ms) => Native.WaitForSingleObject(process,ms);
    public int? Active(nint job) => Native.QueryActive(job);
    public int ExitCode(nint process) => Native.GetExitCodeProcess(process,out var code) ? (int)code : throw Error("GetExitCodeProcess");
    public void Close(nint handle) => Native.CloseHandle(handle);
    private static class Native
    {
        [StructLayout(LayoutKind.Sequential)] internal struct Security { public int Size; public nint Descriptor; public int Inherit; }
        [StructLayout(LayoutKind.Sequential)] internal struct BasicLimitInformation { public long PerProcessUserTimeLimit, PerJobUserTimeLimit; public uint LimitFlags; public UIntPtr MinimumWorkingSetSize, MaximumWorkingSetSize; public uint ActiveProcessLimit; public UIntPtr Affinity; public uint PriorityClass, SchedulingClass; }
        [StructLayout(LayoutKind.Sequential)] internal struct IoCounters { public ulong ReadOperationCount, WriteOperationCount, OtherOperationCount, ReadTransferCount, WriteTransferCount, OtherTransferCount; }
        [StructLayout(LayoutKind.Sequential)] internal struct ExtendedLimitInformation { public BasicLimitInformation BasicLimitInformation; public IoCounters IoInfo; public UIntPtr ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemoryUsed, PeakJobMemoryUsed; }
        [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)] internal struct StartupInfo { public int Cb; public string? Reserved, Desktop, Title; public uint X, Y, XSize, YSize, XCountChars, YCountChars, FillAttribute, Flags; public short ShowWindow, Reserved2; public IntPtr Reserved2Ptr, StdInput, StdOutput, StdError; }
        [StructLayout(LayoutKind.Sequential)] internal struct StartupInfoEx { public StartupInfo StartupInfo; public IntPtr AttributeList; }
        [StructLayout(LayoutKind.Sequential)] internal struct ProcessInformation { public IntPtr Process, Thread; public uint ProcessId, ThreadId; }
        [DllImport("kernel32", CharSet=CharSet.Unicode, SetLastError=true)] internal static extern nint CreateFile(string name,uint access,uint share,ref Security security,uint creation,uint flags,IntPtr template);
        [DllImport("kernel32", CharSet=CharSet.Unicode, SetLastError=true)] internal static extern nint CreateJobObject(IntPtr attrs,string? name);
        [DllImport("kernel32", SetLastError=true)] internal static extern bool SetInformationJobObject(nint job,int info,ref ExtendedLimitInformation data,uint length);
        [DllImport("kernel32", SetLastError=true)] internal static extern bool InitializeProcThreadAttributeList(IntPtr list,int count,int flags,ref nuint size);
        [DllImport("kernel32", SetLastError=true)] internal static extern bool UpdateProcThreadAttribute(IntPtr list,uint flags,IntPtr attribute,IntPtr value,nuint size,IntPtr previous,IntPtr returnSize);
        [DllImport("kernel32")] internal static extern void DeleteProcThreadAttributeList(IntPtr list);
        [DllImport("kernel32", EntryPoint="CreateProcessW", CharSet=CharSet.Unicode, SetLastError=true)] internal static extern bool CreateProcess(string app,StringBuilder command,IntPtr proc,IntPtr thread,bool inherit,uint flags,IntPtr env,string cwd,ref StartupInfoEx startup,out ProcessInformation info);
        [DllImport("kernel32", SetLastError=true)] internal static extern uint ResumeThread(IntPtr thread);
        [DllImport("kernel32", SetLastError=true)] internal static extern uint WaitForSingleObject(IntPtr handle,uint ms);
        [DllImport("kernel32", SetLastError=true)] internal static extern bool GetExitCodeProcess(IntPtr process,out uint code);
        [DllImport("kernel32", SetLastError=true)] internal static extern bool TerminateJobObject(nint job,uint code);
        [DllImport("kernel32", SetLastError=true)] internal static extern bool QueryInformationJobObject(nint job,int info,IntPtr data,uint length,out uint returned);
        [StructLayout(LayoutKind.Sequential)] private struct Accounting { public long TotalUserTime,TotalKernelTime,ThisPeriodTotalUserTime,ThisPeriodTotalKernelTime; public uint TotalPageFaults,TotalProcesses,ActiveProcesses,TerminatedProcesses; }
        internal static int? QueryActive(nint job) { var p=Marshal.AllocHGlobal(Marshal.SizeOf<Accounting>()); try { return QueryInformationJobObject(job,1,p,(uint)Marshal.SizeOf<Accounting>(),out _) ? (int)Marshal.PtrToStructure<Accounting>(p).ActiveProcesses : null; } finally { Marshal.FreeHGlobal(p); } }
        [DllImport("kernel32", SetLastError=true)] internal static extern bool CloseHandle(IntPtr handle);
    }
}

