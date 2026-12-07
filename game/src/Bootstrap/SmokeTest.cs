using System;
using System.Collections.Generic;
using System.Linq;

namespace HeroTD.Game.Bootstrap;

/// <summary>The scripted smoke-test contract shared with the export and CI runners.</summary>
public static class SmokeTest
{
    /// <summary>User argument (after <c>--</c>) that switches Boot into smoke-test mode.</summary>
    public const string Flag = "--smoke-test";

    /// <summary>Prefix of the single report line that runners search stdout for.</summary>
    public const string Marker = "SMOKE-TEST: ";

    public const int ExitCodeSuccess = 0;
    public const int ExitCodeFailure = 1;

    public static bool IsRequested(IEnumerable<string> userArgs) =>
        userArgs.Contains(Flag, StringComparer.Ordinal);

    public static int ExitCodeFor(SmokeReport report) =>
        report.Passed ? ExitCodeSuccess : ExitCodeFailure;
}
