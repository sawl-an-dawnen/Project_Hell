using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    internal sealed class RunHud
    {
        public const float BottomHeight = 176f;
        private const float Margin = 12f;
        private static readonly Color Panel = new Color(0.055f, 0.074f, 0.10f, 0.95f);
        private static readonly Color Track = new Color(0.19f, 0.22f, 0.26f);
        private static readonly Color Text = new Color(0.95f, 0.97f, 1f);
        private static readonly Color Secondary = new Color(0.72f, 0.78f, 0.84f);
        private static readonly Color LowHealth = new Color(1f, 0.38f, 0.37f);
        private static readonly Color ExperienceColor = new Color(0.43f, 0.78f, 1f);
        private GUIStyle heading;
        private GUIStyle caption;
        private GUIStyle comparisonDetails;

        internal void DrawWeaponComparison(PlayerController player, WeaponLoadout.Entry ground, Vector3 screen,
            bool secondPlayerOnSameDrop, string purchasePrompt = null)
        {
            heading ??= MakeLabel(17, FontStyle.Bold, Text);
            caption ??= MakeLabel(12, FontStyle.Normal, Secondary);
            float width = Mathf.Min(670f, Screen.width - 20f);
            float columnWidth = (width - 12f) / 3f;
            string left = WeaponDetails(player.EquippedEntry(0), player);
            string middle = WeaponDetails(ground, player);
            string right = WeaponDetails(player.EquippedEntry(1), player);
            float rowWidth = columnWidth - 16f;
            var details = comparisonDetails ??= new GUIStyle(caption) { wordWrap = true };
            float height = 44f + Mathf.Max(details.CalcHeight(new GUIContent(left), rowWidth),
                details.CalcHeight(new GUIContent(middle), rowWidth), details.CalcHeight(new GUIContent(right), rowWidth));
            float x = Mathf.Clamp(screen.x - width * 0.5f, 10f, Screen.width - width - 10f);
            float y = Mathf.Clamp(Screen.height - screen.y - height - 16f, 8f, Mathf.Max(8f, Screen.height - height - 8f));
            if (secondPlayerOnSameDrop)
                y = Mathf.Min(y + height + 8f, Screen.height - height - 8f);
            string playerLabel = purchasePrompt ?? player.name + " · Ground";
            string leftLabel = purchasePrompt != null ? "Left hand" : player.UsesKeyboard ? "Left hand · Q" : "Left hand · LB";
            string rightLabel = purchasePrompt != null ? "Right hand" : player.UsesKeyboard ? "Right hand · E" : "Right hand · RB";
            DrawComparisonCard(new Rect(x, y, columnWidth, height), leftLabel,
                left, details, player.PlayerColor);
            DrawComparisonCard(new Rect(x + columnWidth + 6f, y, columnWidth, height), playerLabel, middle, details,
                ground.RarityColor);
            DrawComparisonCard(new Rect(x + (columnWidth + 6f) * 2f, y, columnWidth, height),
                rightLabel, right, details, player.PlayerColor);
        }

        private void DrawComparisonCard(Rect rect, string title, string stats, GUIStyle details, Color accent)
        {
            Fill(rect, Panel);
            Fill(new Rect(rect.x, rect.y, rect.width, 2f), accent);
            GUI.Label(new Rect(rect.x + 8f, rect.y + 4f, rect.width - 16f, 24f), title, heading);
            GUI.Label(new Rect(rect.x + 8f, rect.y + 28f, rect.width - 16f, rect.height - 32f), stats, details);
        }

        private static string WeaponDetails(WeaponLoadout.Entry entry, PlayerController player)
        {
            if (entry == null)
                return "Empty";
            IWeapon weapon = entry.Weapon;
            var text = new System.Text.StringBuilder().AppendLine(weapon.DisplayName)
                .AppendLine($"{entry.RarityName} · Level {entry.Level}")
                .AppendLine($"Fire interval: {weapon.Cooldown * player.WeaponCooldownScale:0.##} s");
            text.AppendLine($"Roll points: {entry.Spent}/{entry.Allowance}");
            if (weapon is IRangedWeapon ranged)
                text.AppendLine($"{(weapon is SeekingWeapon ? "Camera range" : "Range")}: {ranged.Range:0.##}");
            foreach (StatLine stat in entry.Profile.ReadStats())
                text.AppendLine($"{stat.Label}: {stat.Value}");
            if (weapon is IWeaponStats stats)
                foreach (StatLine stat in stats.ReadStats(player.DamageBonus))
                    text.AppendLine($"{stat.Label}: {stat.Value}");
            return text.ToString().TrimEnd();
        }

        public void Draw(IReadOnlyList<PlayerController> players, TeamProgression progression)
        {
            if (players.Count == 0)
                return;

            heading ??= MakeLabel(17, FontStyle.Bold, Text);
            caption ??= MakeLabel(12, FontStyle.Normal, Secondary);
            float bottom = Screen.height - Margin;
            if (players.Count == 1 && Screen.width >= 600)
            {
                PlayerController player = players[0];
                const float handWidth = 166f;
                const float healthWidth = 248f;
                DrawHand(new Rect(Margin, bottom - 54f, handWidth, 54f), player, 0);
                DrawHand(new Rect(Screen.width - Margin - handWidth, bottom - 54f, handWidth, 54f), player, 1);
                DrawHealth(new Rect((Screen.width - healthWidth) * 0.5f, bottom - 114f, healthWidth, 114f), player, progression);
                return;
            }

            float half = (Screen.width - Margin * (players.Count + 1)) / players.Count;
            float width = Mathf.Min(420f, half);
            for (int i = 0; i < players.Count; i++)
            {
                float x = Margin + i * (half + Margin);
                if (players.Count > 1 && i == players.Count - 1)
                    x += half - width;
                DrawHealth(new Rect(x, bottom - 174f, width, 114f), players[i], progression);
                float handWidth = (width - 6f) * 0.5f;
                DrawHand(new Rect(x, bottom - 54f, handWidth, 54f), players[i], 0);
                DrawHand(new Rect(x + handWidth + 6f, bottom - 54f, handWidth, 54f), players[i], 1);
            }
        }

        private void DrawHealth(Rect rect, PlayerController player, TeamProgression progression)
        {
            Fill(rect, Panel);
            Fill(new Rect(rect.x, rect.y, 3f, rect.height), player.PlayerColor);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 4f, rect.width - 20f, 22f),
                $"{player.name}  |  HP {player.Health}/{player.MaxHealth}", heading);
            var track = new Rect(rect.x + 10f, rect.y + 30f, rect.width - 20f, 10f);
            Fill(track, Track);
            float fraction = Mathf.Clamp01((float)player.Health / Mathf.Max(1, player.MaxHealth));
            track.width *= fraction;
            if (track.width > 0f)
                Fill(track, fraction <= 0.25f ? LowHealth : player.PlayerColor);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 43f, rect.width - 20f, 17f), player.Condition, caption);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 60f, rect.width - 20f, 17f), player.AimStatus, caption);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 78f, rect.width - 20f, 18f),
                $"Lv. {progression.Level}  |  XP {progression.Experience}/{progression.NextLevelAt}  |  $ {player.Money}", caption);
            var experienceTrack = new Rect(rect.x + 10f, rect.y + 101f, rect.width - 20f, 6f);
            Fill(experienceTrack, Track);
            experienceTrack.width *= Mathf.Clamp01((float)progression.Experience / progression.NextLevelAt);
            if (experienceTrack.width > 0f)
                Fill(experienceTrack, ExperienceColor);
        }

        public bool DrawObjectiveArrow(Camera camera, ObjectiveMarker? target, float inset)
        {
            if (!target.HasValue)
                return false;

            ObjectiveMarker marker = target.Value;
            Vector3 viewport = camera.WorldToViewportPoint(marker.Position);
            if (viewport.x >= 0f && viewport.x <= 1f && viewport.y >= 0f && viewport.y <= 1f)
                return false;

            var safe = Rect.MinMaxRect(54f, 108f, Screen.width - 54f, Screen.height - BottomHeight - 25f);
            if (safe.width <= 0f || safe.height <= 0f)
                return false;

            Vector2 screen = new Vector2(viewport.x * Screen.width, (1f - viewport.y) * Screen.height);
            Vector2 direction = (screen - safe.center).normalized;
            float horizontal = Mathf.Abs(direction.x) > 0.0001f ? safe.width * 0.5f / Mathf.Abs(direction.x) : float.PositiveInfinity;
            float vertical = Mathf.Abs(direction.y) > 0.0001f ? safe.height * 0.5f / Mathf.Abs(direction.y) : float.PositiveInfinity;
            Vector2 anchor = safe.center + direction * Mathf.Max(0f, Mathf.Min(horizontal, vertical) - inset);
            Fill(new Rect(anchor.x - 46f, anchor.y - 24f, 92f, 48f), Panel);
            Vector2 tip = anchor + new Vector2(0f, -8f) + direction * 10f;
            Vector2 basePoint = tip - direction * 17f;
            Vector2 side = Vector2.Perpendicular(direction) * 8f;
            DrawArrowLine(tip, basePoint + side, marker.Color);
            DrawArrowLine(tip, basePoint - side, marker.Color);
            GUI.Label(new Rect(anchor.x - 40f, anchor.y + 6f, 80f, 17f), marker.Label, caption);
            return true;
        }

        private static void DrawArrowLine(Vector2 start, Vector2 end, Color color)
        {
            Vector2 line = end - start;
            Matrix4x4 matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg, start);
            Fill(new Rect(start.x, start.y - 2f, line.magnitude, 4f), color);
            GUI.matrix = matrix;
        }

        private void DrawHand(Rect rect, PlayerController player, int hand)
        {
            Fill(rect, Panel);
            WeaponLoadout.Entry entry = player.EquippedEntry(hand);
            Fill(new Rect(rect.x, rect.y, rect.width, 2f), entry?.RarityColor ?? player.PlayerColor);
            IWeapon weapon = entry?.Weapon;
            string control = weapon is ISustainedWeapon { Passive: true } ? "Passive" :
                player.UsesKeyboard ? (hand == 0 ? "RMB" : "LMB") : (hand == 0 ? "LT" : "RT");
            GUI.Label(new Rect(rect.x + 8f, rect.y + 6f, rect.width - 16f, 16f),
                $"{(hand == 0 ? "Left" : "Right")} · {control}{(entry == null ? "" : $" · {entry.FireState.Status}")}", caption);
            GUI.Label(new Rect(rect.x + 8f, rect.y + 24f, rect.width - 16f, 22f),
                weapon?.DisplayName ?? "Empty", heading);
        }

        private static GUIStyle MakeLabel(int size, FontStyle font, Color color)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                fontStyle = font,
                clipping = TextClipping.Clip,
                padding = new RectOffset()
            };
            style.normal.textColor = color;
            return style;
        }

        private static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
