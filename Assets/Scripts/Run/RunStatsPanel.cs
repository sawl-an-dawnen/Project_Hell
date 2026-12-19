using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectHell
{
    internal sealed class RunStatsPanel
    {
        private const float RowHeight = 23f;
        private readonly List<(string Name, List<(string Label, string Value, bool Heading)> Rows)> pages =
            new List<(string, List<(string, string, bool)>)>();
        private int page;
        private float scroll;
        private string summary;

        internal void Capture(IReadOnlyList<PlayerController> players, LevelConductor conductor, int seed)
        {
            pages.Clear();
            page = 0;
            scroll = 0f;
            int seconds = Mathf.FloorToInt(conductor.Elapsed);
            summary = $"Waves {conductor.WavesCleared}/{conductor.MaxWaves}   |   Enemies defeated {conductor.EnemiesDefeated}\n" +
                $"Team Lv. {conductor.Progression.Level}   |   XP {conductor.Progression.Experience}/{conductor.Progression.NextLevelAt}" +
                $"   |   {seconds / 60}:{seconds % 60:00}   |   Seed {seed}";

            foreach (PlayerController player in players)
            {
                var rows = new List<(string Label, string Value, bool Heading)>();
                rows.Add(("Player stats", "", true));
                foreach (StatLine stat in player.ReadStats())
                    rows.Add((stat.Label, stat.Value, false));

                rows.Add(("Level upgrades", "", true));
                int firstUpgrade = rows.Count;
                foreach (StatLine stat in player.ReadUpgrades())
                    rows.Add((stat.Label, stat.Value, false));
                if (rows.Count == firstUpgrade)
                    rows.Add(("None earned", "", false));

                rows.Add(("Weapons", "", true));
                foreach (WeaponLoadout.Entry entry in player.OwnedWeapons)
                {
                    IWeapon weapon = entry.Weapon;
                    string slot = player.EquippedWeapon(0) == weapon ? "Equipped left" :
                        player.EquippedWeapon(1) == weapon ? "Equipped right" :
                        entry.Hand == 0 ? "Left reserve" : entry.Hand == 1 ? "Right reserve" : "Stowed";
                    rows.Add((weapon.DisplayName, slot, true));
                    float interval = weapon.Cooldown * player.WeaponCooldownScale;
                    rows.Add(("Fire interval", $"{interval:0.##} s", false));
                    rows.Add(("Power rating", $"{weapon.Power}", false));
                    if (weapon is IRangedWeapon ranged)
                        rows.Add((weapon is SeekingWeapon ? "Camera range rating" : "Range", $"{ranged.Range:0.##} units", false));
                    if (weapon is IWeaponStats stats)
                        foreach (StatLine stat in stats.ReadStats(player.DamageBonus))
                            rows.Add((stat.Label, stat.Value, false));
                    if (weapon is IUpgradeableWeapon upgradeable)
                    {
                        string prefix = weapon.DisplayName + ": ";
                        foreach (IUpgrade upgrade in upgradeable.Upgrades)
                            if (upgrade is RankedUpgrade ranked && ranked.Rank > 0)
                            {
                                string label = ranked.Label.StartsWith(prefix, StringComparison.Ordinal)
                                    ? ranked.Label.Substring(prefix.Length)
                                    : ranked.Label;
                                rows.Add((label, $"Rank {ranked.Rank}/{ranked.MaxRank}", false));
                            }
                    }
                }
                pages.Add((player.name, rows));
            }
        }

        internal void ReadInput(Rect panel)
        {
            if (pages.Count == 0)
                return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard?.tabKey.wasPressedThisFrame == true)
                ChangePage(1);
            if (keyboard?.pageDownKey.wasPressedThisFrame == true)
                scroll += 180f;
            if (keyboard?.pageUpKey.wasPressedThisFrame == true)
                scroll -= 180f;

            foreach (Gamepad pad in Gamepad.all)
            {
                if (pad.leftShoulder.wasPressedThisFrame)
                    ChangePage(-1);
                if (pad.rightShoulder.wasPressedThisFrame)
                    ChangePage(1);
                scroll -= pad.rightStick.ReadValue().y * 480f * Time.unscaledDeltaTime;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 pointer = LoadoutMenu.ScreenPointer(mouse);
                if (mouse.leftButton.wasPressedThisFrame)
                    for (int index = 0; index < pages.Count; index++)
                        if (Tab(panel, index).Contains(pointer))
                        {
                            page = index;
                            scroll = 0f;
                            break;
                        }

                if (panel.Contains(pointer))
                    scroll -= Mathf.Clamp(mouse.scroll.ReadValue().y, -120f, 120f) * 0.8f;
            }

            scroll = Mathf.Clamp(scroll, 0f, Mathf.Max(0f, pages[page].Rows.Count * RowHeight - Body(panel).height));
        }

        internal void Draw(Rect panel)
        {
            if (pages.Count == 0)
                return;

            GUI.Box(panel, GUIContent.none);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 8f, panel.width - 24f, 42f), summary);
            for (int index = 0; index < pages.Count; index++)
                GUI.Box(Tab(panel, index), (index == page ? "> " : "") + pages[index].Name);

            Rect body = Body(panel);
            if (body.height > 0f)
            {
                GUI.BeginGroup(body);
                List<(string Label, string Value, bool Heading)> rows = pages[page].Rows;
                for (int i = 0; i < rows.Count; i++)
                {
                    float y = i * RowHeight - scroll;
                    if (y < -RowHeight || y >= body.height)
                        continue;

                    var row = rows[i];
                    float labelWidth = body.width * 0.49f;
                    if (row.Heading)
                    {
                        GUI.Box(new Rect(0f, y, body.width, RowHeight), "");
                        if (string.IsNullOrEmpty(row.Value))
                            labelWidth = body.width;
                    }
                    GUI.Label(new Rect(6f, y, labelWidth - 6f, RowHeight), row.Label);
                    if (!string.IsNullOrEmpty(row.Value))
                        GUI.Label(new Rect(labelWidth, y, body.width - labelWidth, RowHeight), row.Value);
                }
                GUI.EndGroup();

                float contents = pages[page].Rows.Count * RowHeight;
                if (contents > body.height)
                {
                    float thumb = Mathf.Max(12f, body.height * body.height / contents);
                    float top = (body.height - thumb) * scroll / (contents - body.height);
                    GUI.Box(new Rect(body.xMax + 2f, body.y + top, 5f, thumb), "");
                }
            }

            GUI.Label(new Rect(panel.x + 12f, panel.yMax - 24f, panel.width - 24f, 20f),
                "Scroll: wheel / PgUp / PgDn / right stick   |   Players: Tab / LB / RB");
        }

        private void ChangePage(int direction)
        {
            if (pages.Count <= 1)
                return;
            page = (page + direction + pages.Count) % pages.Count;
            scroll = 0f;
        }

        private static Rect Tab(Rect panel, int index) =>
            new Rect(panel.x + 12f + index * 102f, panel.y + 55f, 96f, 25f);

        private static Rect Body(Rect panel) =>
            new Rect(panel.x + 10f, panel.y + 88f, panel.width - 24f, Mathf.Max(0f, panel.height - 118f));
    }
}
