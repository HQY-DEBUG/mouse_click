// 文件：InputAccessGuardTests.cs
// 描述：验证只读完整性查询、权限阻止规则及无目标窗口路径，不发送桌面输入。
// 版本：v1.1
// 日期：2026/12/23
// 历史：
// v1.1 2026/12/23 验证受限弹窗等待、窗口身份、取消和不安全恢复边界。
// v1.0 2026/11/16 新增完整性级别零值、同级、更高权限和 UIAccess 例外回归。

using MouseClick.App.Interop;
using MouseClick.Core;

namespace MouseClick.WindowsTests;

// 2026/11/16 新增：只调用真实令牌查询及权限比较，隐藏窗口仅用于定位本进程，不依赖任何游戏窗口。
internal static class InputAccessGuardTests
{
    internal static int Run()
    {
        (string Name, Action Check)[] cases =
        [
            ("中等权限拒绝较高权限窗口并提示处理办法", CheckHigherIntegrity),
            ("零级别不能误作缺少权限信息", CheckZeroIntegrity),
            ("同级与更低级别允许继续预检", CheckEqualOrLowerIntegrity),
            ("UIAccess 允许跨完整性级别预检", CheckUiAccess),
            ("真实本进程窗口权限查询不发送输入", CheckCurrentProcess),
            ("没有接收窗口时不查询未知进程", CheckNoWindow),
            // 2026/12/23 新增：模拟只读窗口探测，覆盖运行中暂时拒绝访问的处理。
            ("恢复必须匹配原窗口和进程，等待不计数也不补点", CheckRecovery),
            ("等待期间可取消且不再探测", CheckCancel),
            ("首次、跟随、双击第二下和重新启动不得延后点击", CheckUnsafeRetry),
            ("其他错误及更高权限不会被当作弹窗重试", CheckOtherFailures)
        ];
        int failures = 0;
        foreach (var item in cases)
        {
            try
            {
                item.Check();
                Console.WriteLine("通过：" + item.Name + "（只读查询，无输入注入）。");
            }
            catch (Exception exception)
            {
                failures++;
                Console.Error.WriteLine($"失败：{item.Name} — {exception.GetType().Name}: {exception.Message}");
            }
        }
        Console.WriteLine($"输入权限预检回归：{cases.Length - failures}/{cases.Length} 项通过。");
        return failures;
    }

    // 2026/11/16 新增：独立指定中等与高完整性 RID，捕获高权限分支未阻止和缺少可执行处理说明。
    private static void CheckHigherIntegrity()
    {
        InvalidOperationException exception = ExpectBlocked(8192, 12288, false);
        Check(exception.Message.Contains("以管理员身份运行", StringComparison.Ordinal) &&
            exception.Message.Contains("普通权限", StringComparison.Ordinal) &&
            exception.Message.Contains("退出连点器", StringComparison.Ordinal),
            "权限冲突应说明先退出后手动以管理员身份运行，或将目标改为普通权限。");
    }

    // 2026/11/16 新增：RID 为零是实际低完整性值，不能绕过更高权限比较或被当作未知直接拒绝同级。
    private static void CheckZeroIntegrity()
    {
        ExpectBlocked(0, 8192, false);
        InputAccessGuard.EnsureIntegrityAllowsInput(0, 0, false, "测试窗口");
        InputAccessGuard.EnsureIntegrityAllowsInput(8192, 0, false, "测试窗口");
    }

    // 2026/11/16 新增：同级和较低级别不应触发越权阻止，避免预检使普通桌面目标不可用。
    private static void CheckEqualOrLowerIntegrity()
    {
        InputAccessGuard.EnsureIntegrityAllowsInput(8192, 8192, false, "测试窗口");
        InputAccessGuard.EnsureIntegrityAllowsInput(12288, 8192, false, "测试窗口");
        InputAccessGuard.EnsureIntegrityAllowsInput(12288, 12288, false, "测试窗口");
    }

    // 2026/11/16 新增：UIAccess 是当前进程的明确例外，防止仅比较 RID 后错误拦截辅助输入进程。
    private static void CheckUiAccess()
    {
        InputAccessGuard.EnsureIntegrityAllowsInput(8192, 12288, true, "测试窗口");
        InputAccessGuard.EnsureIntegrityAllowsInput(0, 12288, true, "测试窗口");
    }

    // 2026/11/16 新增：读取真实主令牌并沿窗口 PID 查询同一进程，窗口不显示、不注册热键也不注入鼠标。
    private static void CheckCurrentProcess()
    {
        uint currentIntegrity = InputAccessGuard.ReadProcessIntegrity((uint)Environment.ProcessId);
        using var window = new Form { ShowInTaskbar = false };
        // 2026/12/23 修改：检查原生窗口身份确实来自当前窗口及其所属进程。
        var target = InputAccessGuard.EnsureWindowCanReceive(window.Handle, currentIntegrity, false, "本进程隐藏窗口");
        Check(target == new InputAccessGuard.WindowTarget(window.Handle, (uint)Environment.ProcessId), "窗口身份不正确。");
        Check(!window.Visible, "只读权限回归不得显示窗口。");
    }

    // 2026/11/16 新增：窗口句柄为空时没有接收进程，预检应正常返回，不能尝试打开 PID 0。
    private static void CheckNoWindow() =>
        InputAccessGuard.EnsureWindowCanReceive(IntPtr.Zero, 8192, false, "无目标窗口");

    // 2026/11/16 新增：必须观察到真实权限分支抛出异常，不以替身或复制的比较表达式作为判断结果。
    private static InvalidOperationException ExpectBlocked(uint current, uint receiving, bool hasUiAccess)
    {
        try
        {
            InputAccessGuard.EnsureIntegrityAllowsInput(current, receiving, hasUiAccess, "测试窗口");
        }
        catch (InvalidOperationException exception)
        {
            return exception;
        }
        throw new InvalidOperationException($"完整性级别 {current} → {receiving} 未阻止发送。");
    }

    // 2026/12/23 新增：真实执行器配合只读预检，依次模拟弹窗、无窗口、同进程其他窗口和句柄复用。
    private sealed class ProbeOutput(InputAccessGuard guard) : IClickOutput
    {
        internal int Sent { get; private set; }
        public void Click(MouseClick.Core.MouseButton button, ClickKind kind, ClickPoint? point) =>
            throw new InvalidOperationException("测试必须传入可取消令牌。");

        public void Click(MouseClick.Core.MouseButton button, ClickKind kind, ClickPoint? point, CancellationToken token)
        {
            guard.BeforePress(point, false, token);
            Sent++;
        }
    }

    private static void CheckRecovery()
    {
        int calls = 0;
        var original = new InputAccessGuard.WindowTarget(100, 10);
        var guard = new InputAccessGuard(_ => ++calls switch
        {
            1 or 7 => original,
            2 or 3 => throw new InputAccessGuard.WindowDenied("前台窗口", 1944),
            4 => default,
            5 => new(101, 10),
            6 => new(100, 11),
            _ => throw new InvalidOperationException("发生多余预检。")
        });
        var output = new ProbeOutput(guard);
        var engine = new ClickEngine(output);
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        var settings = new ClickSettings { Mode = TargetMode.Fixed, RepeatCount = 2,
            StartDelayMilliseconds = 0, IntervalMilliseconds = 1 };
        var run = Task.Run(() => engine.RunAsync(settings, limit.Token));
        Check(SpinWait.SpinUntil(() => guard.Waiting is not null, 3000), "没有进入等待。");
        Check(engine.IsRunning && engine.CompletedClicks == 1 && engine.CompletedRounds == 1 &&
            output.Sent == 1 && guard.Waiting!.Contains("1944"), "等待时错误输出或计数。");
        run.GetAwaiter().GetResult();
        Check(calls == 7 && guard.Waiting is null && output.Sent == 2 &&
            engine.CompletedClicks == 2 && engine.CompletedRounds == 2, "错误恢复或重复计数。");
    }

    // 2026/12/23 新增：模拟取消恰好发生在权限拒绝时，取消不得转为普通运行错误。
    private static void CheckCancel()
    {
        using var stop = new CancellationTokenSource();
        var point = new ClickPoint(10, 20);
        int calls = 0;
        var guard = new InputAccessGuard(_ =>
        {
            if (++calls == 1) return new(100, 10);
            stop.Cancel();
            throw new InputAccessGuard.WindowDenied("目标位置的窗口", 1944);
        });
        guard.BeforePress(point, false, stop.Token);
        try { guard.BeforePress(point, false, stop.Token); }
        catch (OperationCanceledException error) when (error.CancellationToken == stop.Token)
        {
            Check(calls == 2 && guard.Waiting is null, "取消后仍有探测或等待状态。");
            return;
        }
        throw new InvalidOperationException("等待取消后仍允许发送。");
    }

    // 2026/12/23 新增：未知目标、其他坐标和已发送一半的双击均须直接停止。
    private static void CheckUnsafeRetry()
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        var point = new ClickPoint(10, 20);
        bool denied = false;
        var guard = new InputAccessGuard(_ => denied
            ? throw new InputAccessGuard.WindowDenied("前台窗口", 1944) : new(100, 10));
        guard.BeforePress(point, false, limit.Token);
        denied = true;
        void ExpectDenied(ClickPoint? target, bool second)
        {
            try { guard.BeforePress(target, second, limit.Token); }
            catch (InputAccessGuard.WindowDenied error) when (error.NativeErrorCode == 5 &&
                error.Message.Contains("前台窗口") && error.Message.Contains("1944")) { return; }
            throw new InvalidOperationException("无法确认目标时仍允许发送。");
        }
        ExpectDenied(null, false);
        ExpectDenied(new(20, 10), false);
        ExpectDenied(point, true);
        guard.Reset();
        ExpectDenied(point, false);
    }

    // 2026/12/23 新增：等待仅适用于接收窗口拒绝查询，不扩大到本进程、权限冲突等其他失败。
    private static void CheckOtherFailures()
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        var point = new ClickPoint(10, 20);
        Exception? failure = null;
        var guard = new InputAccessGuard(_ => failure is null ? new(100, 10) : throw failure);
        guard.BeforePress(point, false, limit.Token);
        foreach (var error in new Exception[] { new System.ComponentModel.Win32Exception(5),
            new System.ComponentModel.Win32Exception(87), ExpectBlocked(8192, 12288, false) })
        {
            failure = error;
            try { guard.BeforePress(point, false, limit.Token); }
            catch (Exception actual) when (ReferenceEquals(error, actual)) { continue; }
            throw new InvalidOperationException("权限检查异常未原样传播。");
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
