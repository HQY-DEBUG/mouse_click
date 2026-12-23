// 文件：InputAccessGuard.cs
// 描述：发送输入前只读检查当前进程、前台窗口和目标像素窗口的完整性权限。
// 版本：v1.1
// 日期：2026/12/23
// 历史：
// v1.1 2026/12/23 受限窗口遮挡时等待原目标恢复，每次重新验证完整性。
// v1.0 2026/11/16 新增完整性级别与 UIAccess 预检，阻止已知权限不匹配时继续发送。

using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using MouseClick.Core;

namespace MouseClick.App.Interop;

// 2026/12/23 修改：WindowsClickOutput 每次按下前重新检查权限，只保留本次任务用于核对目标的窗口身份。
internal sealed class InputAccessGuard
{
    internal readonly record struct WindowTarget(IntPtr Handle, uint ProcessId);
    internal sealed class WindowDenied(string description, uint processId) : Win32Exception(5,
        $"{description}（PID {processId}）拒绝权限查询（Windows 错误 5）。请处理弹窗并确认目标窗口可见后重新启动连点。")
    {
        internal string WaitMessage => $"{description}（PID {processId}）拒绝访问，等待原窗口恢复（错误 5）";
    }

    private readonly Dictionary<ClickPoint, WindowTarget> _targets = new();
    private readonly Func<ClickPoint?, WindowTarget> _probe;
    private volatile string? _waiting;
    internal string? Waiting => _waiting;

    internal InputAccessGuard() : this(EnsureCanSend) { }
    internal InputAccessGuard(Func<ClickPoint?, WindowTarget> probe) => _probe = probe;

    // 2026/12/23 新增：MainForm 每次启动时清空上次匹配记录，重启任务后不得沿用旧窗口。
    internal void Reset() => _targets.Clear();

    // 2026/12/23 新增：只在按下前等待，跟随、首次定位和双击第二下没有可安全恢复的动作。
    internal bool BeforePress(ClickPoint? point, bool secondPress, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        try
        {
            WindowTarget target = _probe(point);
            if (point is not null)
            {
                if (target.Handle == IntPtr.Zero) _targets.Remove(point);
                else _targets[point] = target;
            }
            return false;
        }
        catch (WindowDenied denied) when (!secondPress && point is not null &&
            _targets.TryGetValue(point, out WindowTarget expected))
        {
            _waiting = denied.WaitMessage;
            try
            {
                while (true)
                {
                    token.WaitHandle.WaitOne(500);
                    token.ThrowIfCancellationRequested();
                    try
                    {
                        if (_probe(point) == expected)
                        {
                            token.ThrowIfCancellationRequested();
                            return true;
                        }
                        _waiting = $"等待原窗口回到坐标（{point.X}, {point.Y}）· PID {expected.ProcessId}";
                    }
                    catch (WindowDenied current)
                    {
                        _waiting = current.WaitMessage;
                    }
                }
            }
            finally
            {
                _waiting = null;
            }
        }
    }

    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const uint TokenQuery = 0x0008;
    private const int TokenIntegrityLevel = 25;
    private const int TokenUiAccess = 26;
    private const int ErrorInsufficientBuffer = 122;

    // 2026/12/23 修改：前台和像素窗口都通过检查后才返回可用于恢复的目标身份。
    private static WindowTarget EnsureCanSend(ClickPoint? target)
    {
        using SafeAccessTokenHandle currentToken = OpenQueryToken((uint)Environment.ProcessId);
        uint currentIntegrity = ReadIntegrity(currentToken);
        bool hasUiAccess = ReadUiAccess(currentToken);
        IntPtr foreground = GetForegroundWindow();
        EnsureWindowCanReceive(foreground, currentIntegrity, hasUiAccess, "前台窗口");

        NativePoint point;
        if (target is not null)
            point = new NativePoint { X = target.X, Y = target.Y };
        else if (!GetCursorPos(out point))
            throw NativeError("读取当前鼠标位置", Marshal.GetLastPInvokeError());
        WindowTarget receiver = EnsureWindowCanReceive(WindowFromPoint(point), currentIntegrity, hasUiAccess, "目标位置的窗口");
        return foreground == IntPtr.Zero ? default : receiver;
    }

    // 2026/12/23 修改：向预检和只读测试返回窗口身份，仅接收窗口的访问拒绝可进入等待。
    internal static WindowTarget EnsureWindowCanReceive(IntPtr window, uint currentIntegrity, bool hasUiAccess, string description)
    {
        if (window == IntPtr.Zero) return default;
        if (GetWindowThreadProcessId(window, out uint processId) == 0)
            throw NativeError($"读取{description}所属进程", Marshal.GetLastPInvokeError());
        uint receivingIntegrity;
        try
        {
            receivingIntegrity = ReadProcessIntegrity(processId);
        }
        catch (Win32Exception error) when (error.NativeErrorCode == 5)
        {
            throw new WindowDenied(description, processId);
        }
        EnsureIntegrityAllowsInput(currentIntegrity, receivingIntegrity, hasUiAccess, description);
        return new WindowTarget(window, processId);
    }

    // 2026/11/16 新增：数值零仍是有效的完整性级别；只有当前 UIAccess 可豁免向更高完整性窗口的限制。
    internal static void EnsureIntegrityAllowsInput(uint currentIntegrity, uint receivingIntegrity,
        bool hasUiAccess, string description)
    {
        if (!hasUiAccess && receivingIntegrity > currentIntegrity)
            throw new InvalidOperationException(
                $"{description}的权限高于连点器，Windows 可能阻止鼠标输入。" +
                "请先退出连点器，再右键选择“以管理员身份运行”；或将目标程序改为普通权限后重新启动。");
    }

    // 2026/11/16 新增：每次重新打开指定进程并读取主令牌，避免缓存 PID 后因退出重用而误判权限。
    internal static uint ReadProcessIntegrity(uint processId)
    {
        using SafeAccessTokenHandle token = OpenQueryToken(processId);
        return ReadIntegrity(token);
    }

    // 2026/11/16 新增：仅申请进程有限查询和 TOKEN_QUERY，SafeHandle 在成功与失败路径均负责释放内核句柄。
    private static SafeAccessTokenHandle OpenQueryToken(uint processId)
    {
        using SafeProcessHandle process = OpenProcess(ProcessQueryLimitedInformation, false, processId);
        if (process.IsInvalid)
            throw NativeError($"打开进程 {processId} 的权限查询句柄", Marshal.GetLastPInvokeError());
        if (!OpenProcessToken(process, TokenQuery, out SafeAccessTokenHandle token))
        {
            int error = Marshal.GetLastPInvokeError();
            token.Dispose();
            throw NativeError($"读取进程 {processId} 的访问令牌", error);
        }
        return token;
    }

    // 2026/11/16 新增：按系统返回长度分配完整性标签缓冲区，校验 SID 后读取最后一个子授权 RID，最后始终释放缓冲区。
    private static uint ReadIntegrity(SafeAccessTokenHandle token)
    {
        bool sized = GetTokenInformation(token, TokenIntegrityLevel, IntPtr.Zero, 0, out int length);
        int error = Marshal.GetLastPInvokeError();
        if (!sized && error != ErrorInsufficientBuffer)
            throw NativeError("查询进程完整性标签长度", error);
        if (length < Marshal.SizeOf<TokenMandatoryLabel>())
            throw new InvalidDataException("进程完整性标签长度无效，已停止发送鼠标输入。");

        IntPtr buffer = Marshal.AllocHGlobal(length);
        try
        {
            if (!GetTokenInformation(token, TokenIntegrityLevel, buffer, length, out int returned))
                throw NativeError("读取进程完整性标签", Marshal.GetLastPInvokeError());
            if (returned < Marshal.SizeOf<TokenMandatoryLabel>())
                throw new InvalidDataException("进程完整性标签不完整，已停止发送鼠标输入。");
            TokenMandatoryLabel label = Marshal.PtrToStructure<TokenMandatoryLabel>(buffer);
            if (label.Sid == IntPtr.Zero || !IsValidSid(label.Sid))
                throw new InvalidDataException("进程完整性 SID 无效，已停止发送鼠标输入。");
            byte count = Marshal.ReadByte(GetSidSubAuthorityCount(label.Sid));
            if (count == 0)
                throw new InvalidDataException("进程完整性 SID 缺少级别，已停止发送鼠标输入。");
            return unchecked((uint)Marshal.ReadInt32(GetSidSubAuthority(label.Sid, (uint)count - 1)));
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    // 2026/11/16 新增：UIAccess 来自当前进程令牌中的 DWORD，读取失败不能当作默认权限继续执行。
    private static bool ReadUiAccess(SafeAccessTokenHandle token)
    {
        if (!GetTokenInformationValue(token, TokenUiAccess, out uint value, sizeof(uint), out int returned))
            throw NativeError("读取连点器 UIAccess 权限", Marshal.GetLastPInvokeError());
        if (returned != sizeof(uint))
            throw new InvalidDataException("连点器 UIAccess 权限长度无效，已停止发送鼠标输入。");
        return value != 0;
    }

    // 2026/11/16 新增：保留 Win32 错误码与实际系统说明，让调用方显示查询失败的具体原因。
    private static Win32Exception NativeError(string operation, int error) => new(error,
        $"无法{operation}（Windows 错误 {error}：{new Win32Exception(error).Message}），已停止发送鼠标输入。");

    // 2026/11/16 新增：TOKEN_MANDATORY_LABEL 首字段为 SID_AND_ATTRIBUTES，顺序布局保持原生指针对齐。
    [StructLayout(LayoutKind.Sequential)]
    private struct TokenMandatoryLabel
    {
        public IntPtr Sid;
        public uint Attributes;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    // 2026/11/16 新增：只导入公开的窗口定位和令牌查询接口，不导入输入注入或权限修改接口。
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern SafeProcessHandle OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, uint processId);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool OpenProcessToken(SafeProcessHandle process, uint access, out SafeAccessTokenHandle token);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetTokenInformation(SafeAccessTokenHandle token, int informationClass,
        IntPtr information, int length, out int returned);

    [DllImport("advapi32.dll", EntryPoint = "GetTokenInformation", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetTokenInformationValue(SafeAccessTokenHandle token, int informationClass,
        out uint information, int length, out int returned);

    [DllImport("advapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsValidSid(IntPtr sid);

    [DllImport("advapi32.dll")]
    private static extern IntPtr GetSidSubAuthorityCount(IntPtr sid);

    [DllImport("advapi32.dll")]
    private static extern IntPtr GetSidSubAuthority(IntPtr sid, uint index);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(NativePoint point);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out NativePoint point);
}
