using AAEmu.Game.Core.Packets.C2G;
using NLog;
using NLog.Config;
using NLog.Targets;

namespace AAEmu.UnitTests.Game.Core.Packets.C2G;

/// <summary>
/// Tests for CSListCharacterPacket waiting on a pending leave-world task
/// </summary>
public class CSListCharacterPacketTests
{
    private const string FailedLeaveLogText = "Pending leave-world task failed";
    private const string LogCaptureKey = "CSListCharacterPacketLogCapture";

    /// <summary>
    /// Runs WaitForPendingLeave and returns the Error lines the packet logger wrote meanwhile
    /// </summary>
    private static (bool Result, IList<string> ErrorLogs) WaitAndCaptureErrorLogs(Task pendingLeave)
    {
        var targetName = $"leave-log-{Guid.NewGuid():N}";
        var memoryTarget = new MemoryTarget(targetName) { Layout = "${message} ${exception:format=message,innerMessage}" };
        var config = LogManager.Configuration ?? new LoggingConfiguration();
        // Packets log through PacketMarshaler's class logger
        config.AddRule(LogLevel.Error, LogLevel.Fatal, memoryTarget, "AAEmu.Commons.Network.PacketMarshaler");
        LogManager.Configuration = config;
        try
        {
            var result = CSListCharacterPacket.WaitForPendingLeave(pendingLeave, TimeSpan.FromSeconds(5));
            LogManager.Flush();
            return (result, memoryTarget.Logs.ToList());
        }
        finally
        {
            config.RemoveTarget(targetName);
            LogManager.Configuration = config;
        }
    }
    [Test]
    public async Task WaitForPendingLeave_NoPendingLeave_ReturnsTrue()
    {
        // Act
        var result = CSListCharacterPacket.WaitForPendingLeave(null, TimeSpan.FromSeconds(5));

        // Assert
        await Assert.That(result).IsTrue();
    }

    [Test]
    public async Task WaitForPendingLeave_LeaveCompletes_WaitsForCompletionAndReturnsTrue()
    {
        // Arrange
        var saved = false;
        var pendingLeave = Task.Run(async () =>
        {
            await Task.Delay(100);
            saved = true;
        });

        // Act
        var result = CSListCharacterPacket.WaitForPendingLeave(pendingLeave, TimeSpan.FromSeconds(5));

        // Assert
        await Assert.That(result).IsTrue();
        await Assert.That(saved).IsTrue();
        await Assert.That(pendingLeave.IsCompletedSuccessfully).IsTrue();
    }

    [Test]
    [NotInParallel(LogCaptureKey)] // the captured log is global, keep these two apart
    public async Task WaitForPendingLeave_LeaveCancelled_ReturnsTrueWithoutThrowing()
    {
        // Arrange - same shape as EnterWorldManager.Leave, cancelled like CSCancelLeaveWorldPacket
        using var cancelTokenSource = new CancellationTokenSource();
        var token = cancelTokenSource.Token;
        var pendingLeave = Task.Run(async () => { await Task.Delay(10000, token); }, token);
        await cancelTokenSource.CancelAsync();

        // Act
        var (result, errorLogs) = WaitAndCaptureErrorLogs(pendingLeave);

        // Assert
        await Assert.That(result).IsTrue();
        await Assert.That(pendingLeave.IsCanceled).IsTrue();
        await Assert.That(errorLogs.Any(l => l.Contains(FailedLeaveLogText))).IsFalse();
    }

    [Test]
    [NotInParallel(LogCaptureKey)] // the captured log is global, keep these two apart
    public async Task WaitForPendingLeave_LeaveFails_ReturnsTrueWithoutThrowing()
    {
        // Arrange
        var pendingLeave = Task.Run(() => throw new InvalidOperationException("leave failed"));

        // Act
        var (result, errorLogs) = WaitAndCaptureErrorLogs(pendingLeave);

        // Assert
        await Assert.That(result).IsTrue();
        await Assert.That(pendingLeave.IsFaulted).IsTrue();
        await Assert.That(errorLogs.Any(l => l.Contains(FailedLeaveLogText) && l.Contains("leave failed"))).IsTrue();
    }

    [Test]
    public async Task WaitForPendingLeave_LeaveStillRunning_ReturnsFalseAfterTimeout()
    {
        // Arrange
        var neverFinishes = new TaskCompletionSource();

        // Act
        var result = CSListCharacterPacket.WaitForPendingLeave(neverFinishes.Task, TimeSpan.FromMilliseconds(50));

        // Assert
        await Assert.That(result).IsFalse();
        await Assert.That(neverFinishes.Task.IsCompleted).IsFalse();
    }
}
