using System;
using Godot;
using HeroTD.Core.Content;

namespace HeroTD.Game.Bootstrap;

/// <summary>Root of the Boot scene: loads content, then reports the result (smoke-test line or on-screen label).</summary>
public partial class Boot : Node
{
    private const string ReportLabelPath = "ReportLabel";

    public override void _Ready()
    {
        var report = SmokeReport.Capture(LoadContent());

        if (SmokeTest.IsRequested(OS.GetCmdlineUserArgs()))
        {
            GD.Print(report.ToSingleLine());
            GetTree().Quit(SmokeTest.ExitCodeFor(report));
            return;
        }

        GetNode<Label>(ReportLabelPath).Text = report.ToMultiLine();
        foreach (var error in report.Errors)
        {
            GD.PushError(error);
        }
    }

    // An exception escaping _Ready leaves the game running, which would hang the smoke test,
    // so unexpected failures are reported as load errors instead.
    private static ContentLoadResult LoadContent()
    {
        try
        {
            return ContentLoader.Load(new GodotContentSource());
        }
        catch (Exception ex)
        {
            return new ContentLoadResult(null, [], [$"content load failed: {ex.GetType().Name}: {ex.Message}"]);
        }
    }
}
