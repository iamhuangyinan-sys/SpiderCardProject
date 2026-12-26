using UnityEditor;
using SpiderCard.Table;

namespace SpiderCard.Editor.Study
{
    // Editor-only A/B switch. Player builds use the new presentation by default.
    internal static class StudyGameplay
    {
        private const string Path = "Tools/SpiderCard/实战牌面试用";
        private const string Key = "SpiderCard.Study.Live";

        [InitializeOnLoadMethod]
        private static void Restore() => TablePresentation.Enabled = SessionState.GetBool(Key,true);

        [MenuItem(Path, true)]
        private static bool Validate()
        {
            Menu.SetChecked(Path,TablePresentation.Enabled);
            return true;
        }

        [MenuItem(Path)]
        private static void Toggle()
        {
            TablePresentation.Enabled = !TablePresentation.Enabled;
            SessionState.SetBool(Key,TablePresentation.Enabled);
        }
    }
}
