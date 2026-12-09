#region

using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NebulaScenarios.Contracts;
using UnityEngine;

#endregion

namespace NebulaScenarios.Agent;

// The mecha editor: open it, change a color, apply, close, as a player does.
public static class Appearance
{
    // Of the appearance's saved form, to compare what peers hold.
    public static string Hash(MechaAppearance appearance)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true))
        {
            appearance.Export(writer);
        }
        using var md5 = MD5.Create();
        return string.Concat(md5.ComputeHash(stream.ToArray()).Take(4).Select(b => b.ToString("x2")));
    }

    // The first main color, set from the color; different for each name.
    public static ActionResult Apply(string name)
    {
        DSPGame.PauseGameToMechaEditor();
        var editor = UIRoot.instance.uiMechaEditor;
        if (!editor.active)
        {
            return ActionResult.Of(Outcome.Rejected, "the mecha editor did not open");
        }
        var mecha = GameMain.mainPlayer.mecha;
        var sum = name.Sum(c => c);
        mecha.diyAppearance.mainColors[0] = new Color32((byte)(sum * 7), (byte)(sum * 13), (byte)(sum * 29), 255);
        // As the color picker does, which sets the part colors from the main color.
        mecha.diyAppearance.NormalizePartColors();
        editor.ApplyMechaAppearance();
        DSPGame.ResumeGameFromMechaEditor();
        return ActionResult.Of(Outcome.Done);
    }
}
