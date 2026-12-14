using UnityEngine.UI;

namespace NebulaPatcher;

internal static class LocalizedText
{
    internal static void Bind(Text text, string key)
    {
        var localizer = text.GetComponent<Localizer>();
        if (localizer == null)
        {
            localizer = text.gameObject.AddComponent<Localizer>();
        }
        localizer.enabled = false;
        localizer.stringKey = key;
        // The cloned control keeps Nebula's layout when the game language changes.
        localizer.xParamKey = localizer.yParamKey = localizer.wParamKey = localizer.hParamKey = string.Empty;
        localizer.wAutoFit = localizer.hAutoFit = false;
        text.text = key.Translate();
        localizer.enabled = true;
    }
}
