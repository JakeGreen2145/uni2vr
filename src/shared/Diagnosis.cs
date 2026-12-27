// How well a game runs and what does not work, as the player ticks it: in the list of the Uni2VR window and in the menu in the game. Both show the same and write to library.ini:
// <profile>.Runs=1..5 and <profile>.Issues=NoUi,StaysBlack
namespace GUVR
{
    static class Diagnosis
    {
        public const string Question = "How does the game run?";
        public static readonly string[] Runs = { "Not at all", "Poorly", "Playable", "Well", "Perfect" };   // 1 to 5
        public static readonly uint[] Colors = { 0xFFC94545, 0xFFD9752F, 0xFFC9A227, 0xFF7FA83A, 0xFF2F9E5B };
        // the ids on the left, what the player reads on the right. #1 and #2 are headings, in the left or the right column
        public static readonly string[] Known = {
            "#1|Launch", "NoInjection|No injection", "StaysBlack|VR picture stays black",
            "#1|Picture", "DesktopMirror|No or odd desktop mirror", "Clipping|Heavy clipping", "BadEffects|Disturbing effects", "PlantsMove|Vegetation moves with the view", "SkyMoves|Skybox moves with the view", "WorldMoves|Game world moves with the view", "CameraShakes|Camera trembles", "DoubleImages|Double images", "FlickerOneEye|Flickering in one eye", "FlickerWorld|Flickering objects in the world",
            "#1|Controls", "NoControls|No controls", "NoGamepad|Gamepad not recognized", "JankyMovement|Janky movement", "ClicksOnlyUi|Objects outside the HUD cannot be used",
            "#2|Performance", "LowPerformance|Poor performance",
            "#2|HUD & Menu", "NoUi|No HUD", "UiOneEye|HUD only on one eye", "UiNotTransparent|HUD not transparent", "HudStays|HUD not hidden", "BlackMenu|Black menu, game OK", "CursorGone|Mouse cursor invisible", "VrCursor|VR cursor not showing or moving", "DotOffBeam|Beam dot not on the beam", "DotReversed|Beam dot reversed in menus",
            "#2|Weapon & Arms", "WeaponLoose|Weapon not found or not in the hand", "WeaponBig|Weapon or arms too big", "ArmsShown|Arms not hidden", "BodyNotTurning|Body or arms do not turn with the view" };
        // before there were five steps, "Perfect" stood among the problems
        public const string Old = "Perfect";
        public static int Step(string runs, string issues) { int n; if (int.TryParse(runs ?? "", out n) && n > 0 && n < 6) return n; foreach (string s in (issues ?? "").Split(',')) if (s.Trim() == Old) return 5; return 0; }
    }
}
