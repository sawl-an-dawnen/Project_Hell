#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ProjectHell
{
    public static class AimAssistRegressionChecks
    {
        [MenuItem("Project Hell/Combat/Run auto aim regression checks")]
        public static void Run()
        {
            CheckPolicy();
            CheckCardinalPolicy();
            CheckHandTargeting();
            Debug.Log("Auto aim regression checks passed: shared mouse/controller policy, input-defined 15/30/60/180 headings and five-pattern cycle, shared forward convergence, cardinal turret roles and input, upgrade scaling, nearest visible independent/shared targets, both sides of cones, range, inactive targets and walls.");
        }

        private static void CheckPolicy()
        {
            // No device or pattern exceptions: all active hands use this shared policy.
            if (!ProjectileAim.ShouldAutoAim(true, true) ||
                ProjectileAim.ShouldAutoAim(false, true) ||
                ProjectileAim.ShouldAutoAim(true, false) ||
                ProjectileAim.ShouldAutoAim(false, false))
                throw new InvalidOperationException("Shared auto aim toggle/held-hand policy mismatch.");

            Vector2 facing = Vector2.right;
            var cycle = new[] { FirePattern.Forward, FirePattern.Split15, FirePattern.Split30, FirePattern.Split60, FirePattern.FrontBack };
            for (int i = 0; i < cycle.Length; i++)
                if (ProjectileAim.NextPattern(cycle[i]) != cycle[(i + 1) % cycle.Length])
                    throw new InvalidOperationException("Five-pattern cycle mismatch.");
            foreach (var pattern in cycle)
            {
                bool split = pattern == FirePattern.Split15 || pattern == FirePattern.Split30 || pattern == FirePattern.Split60;
                if (ProjectileAim.IsSplit(pattern) != split)
                    throw new InvalidOperationException("Split classification mismatch.");
                float angle = pattern == FirePattern.Split15 ? 15f : pattern == FirePattern.Split30 ? 30f : pattern == FirePattern.Split60 ? 60f : 0f;
                Near(ProjectileAim.PatternHeading(facing, true, pattern),
                    pattern == FirePattern.FrontBack ? -facing : (Vector2)(Quaternion.Euler(0f, 0f, angle) * facing), "Left nominal " + pattern);
                Near(ProjectileAim.PatternHeading(facing, false, pattern),
                    pattern == FirePattern.FrontBack ? facing : (Vector2)(Quaternion.Euler(0f, 0f, -angle) * facing), "Right nominal " + pattern);
            }

            Vector2 position = new Vector2(2f, 3f);
            Vector2 stick = new Vector2(0.3f, 0.4f);
            Vector2 cursorNear = position + stick * 2f;
            Vector2 cursorFar = position + stick * 30f;
            Vector2 stickFacing = ProjectileAim.ResolveFacing(stick, Vector2.right);
            Vector2 mouseNear = ProjectileAim.ResolveFacing(cursorNear - position, Vector2.right);
            Vector2 mouseFar = ProjectileAim.ResolveFacing(cursorFar - position, Vector2.right);
            Near(mouseNear, stickFacing, "Mouse near / stick facing parity");
            Near(mouseFar, stickFacing, "Mouse far / stick facing parity");
            Near(ProjectileAim.ResolveFacing(Vector2.zero, stickFacing), stickFacing, "Neutral input retains facing");
            Near(ProjectileAim.ForwardAimPoint(position, mouseNear, 8f),
                ProjectileAim.ForwardAimPoint(position, stickFacing, 8f), "Forward convergence parity");
            Near(ProjectileAim.ForwardAimPoint(position, mouseFar, 8f),
                position + stickFacing * 8f, "Forward convergence independent of cursor distance");
            foreach (var pattern in cycle)
                for (int hand = 0; hand < 2; hand++)
                {
                    Near(ProjectileAim.PatternHeading(mouseNear, hand == 0, pattern),
                        ProjectileAim.PatternHeading(stickFacing, hand == 0, pattern), "Near cursor parity " + pattern);
                    Near(ProjectileAim.PatternHeading(mouseFar, hand == 0, pattern),
                        ProjectileAim.PatternHeading(stickFacing, hand == 0, pattern), "Far cursor parity " + pattern);
                }

            for (int rank = 0; rank <= 5; rank++)
                if (ProjectileAim.EffectiveAutoAimAngle(8f, rank) != 8f + rank)
                    throw new InvalidOperationException("Permanent aim assistance upgrade scaling mismatch.");
            if (ProjectileAim.EffectiveAutoAimAngle(14f, 5) != 15f ||
                ProjectileAim.EffectiveAutoAimAngle(8f, -1) != 8f ||
                ProjectileAim.EffectiveAutoAimAngle(8f, 99) != 13f)
                throw new InvalidOperationException("Aim assistance upgrade bounds mismatch.");
        }

        private static void CheckCardinalPolicy()
        {
            Near(ProjectileAim.CardinalHeading(CardinalAim.North), Vector2.up, "W");
            Near(ProjectileAim.CardinalHeading(CardinalAim.West), Vector2.left, "A");
            Near(ProjectileAim.CardinalHeading(CardinalAim.South), Vector2.down, "S");
            Near(ProjectileAim.CardinalHeading(CardinalAim.East), Vector2.right, "D");
            if (ProjectileAim.NearestCardinal(new Vector2(-0.2f, -1f)) != CardinalAim.South ||
                ProjectileAim.SelectCardinal(CardinalAim.North, CardinalAim.East, CardinalAim.North | CardinalAim.East) != CardinalAim.East ||
                ProjectileAim.SelectCardinal(CardinalAim.East, CardinalAim.None, CardinalAim.North | CardinalAim.East) != CardinalAim.East ||
                ProjectileAim.SelectCardinal(CardinalAim.East, CardinalAim.None, CardinalAim.North) != CardinalAim.North ||
                ProjectileAim.SelectCardinal(CardinalAim.East, CardinalAim.None, CardinalAim.None) != CardinalAim.East ||
                ProjectileAim.SelectCardinal(CardinalAim.East, CardinalAim.North | CardinalAim.West, CardinalAim.None) != CardinalAim.North)
                throw new InvalidOperationException("Cardinal input selection mismatch.");
            if (!ProjectileAim.IsCardinalTurretHand(false, true) ||
                ProjectileAim.IsCardinalTurretHand(false, false) ||
                ProjectileAim.IsCardinalTurretHand(true, true) ||
                !ProjectileAim.IsCardinalTurretHand(true, false))
                throw new InvalidOperationException("Turret hand swap mismatch.");
            if (ProjectileAim.EffectiveCardinalAutoAimAngle(45f, 0) != 45f ||
                ProjectileAim.EffectiveCardinalAutoAimAngle(45f, 5) != 50f ||
                ProjectileAim.EffectiveCardinalAutoAimAngle(59f, 5) != 60f)
                throw new InvalidOperationException("Cardinal cone upgrade mismatch.");
        }

        private static void CheckHandTargeting()
        {
            var root = new GameObject("Aim assistance regression checks");
            try
            {
                var map = root.AddComponent<MapGenerationController>();
                var combat = root.AddComponent<WeaponCombat>();
                var conductor = root.AddComponent<LevelConductor>();
                map.GenerateHeavenShop(); // Open room bounded by walls; does not require a run.
                combat.Initialize(map, conductor);
                var enemies = (List<EnemyController>)conductor.Enemies;
                EnemyController Spawn(Vector2 position)
                {
                    var go = new GameObject("Test target");
                    go.transform.SetParent(root.transform, false);
                    go.transform.position = position;
                    var enemy = go.AddComponent<EnemyController>();
                    enemies.Add(enemy);
                    combat.RegisterEnemy(enemy);
                    return enemy;
                }

                Near(combat.AutoAim(Vector2.zero, Vector2.right, 3f, 8f), Vector2.right, "Empty arena");
                var upper = Spawn(new Vector2(4f, 0.2f));
                var lower = Spawn(new Vector2(4f, -0.2f));
                Vector2 left = new Vector2(0f, 0.19f), right = new Vector2(0f, -0.19f);
                Vector2 point = Vector2.right * 8f;
                Vector2 leftHeading = (point - left).normalized, rightHeading = (point - right).normalized;
                Vector2 leftExpected = ((Vector2)upper.transform.position - left).normalized;
                Vector2 rightExpected = ((Vector2)lower.transform.position - right).normalized;
                Near(combat.AutoAim(left, leftHeading, 3f, 8f), leftExpected, "Independent left target");
                Near(combat.AutoAim(right, rightHeading, 3f, 8f), rightExpected, "Independent right target");
                Near(combat.AutoAim(left, leftHeading, 0f, 8f), leftHeading, "Zero angle");
                Near(combat.AutoAim(left, leftHeading, 3f, 0f), leftHeading, "Zero range");
                Near(combat.AutoAim(left, leftHeading, 3f, 2f), leftHeading, "Out of range");
                Near(combat.AutoAim(left, Vector2.up, 3f, 8f), Vector2.up, "Outside cone");

                upper.gameObject.SetActive(false);
                lower.gameObject.SetActive(false);
                Near(combat.AutoAim(left, leftHeading, 3f, 8f), leftHeading, "Inactive targets");

                var single = Spawn(new Vector2(4f, 0f));
                Near(combat.AutoAim(left, leftHeading, 3f, 8f),
                    ((Vector2)single.transform.position - left).normalized, "Shared target left");
                Near(combat.AutoAim(right, rightHeading, 3f, 8f),
                    ((Vector2)single.transform.position - right).normalized, "Shared target right");
                // A nearer off-center target wins over a farther centered target, and is aimed at exactly.
                var nearer = Spawn(new Vector2(2f, 0.2f));
                Near(combat.AutoAim(Vector2.zero, Vector2.right, 8f, 8f),
                    ((Vector2)nearer.transform.position).normalized, "Nearest rather than closest angle");
                nearer.gameObject.SetActive(false);
                single.gameObject.SetActive(false);

                // Both sides of the nominal 180 arm direction are valid, without moving body facing.
                var outward = Spawn(new Vector2(-4f, 0.3f));
                Vector2 backward = ProjectileAim.PatternHeading(Vector2.right, true, FirePattern.FrontBack);
                Near(combat.AutoAim(Vector2.zero, backward, 8f, 8f),
                    ((Vector2)outward.transform.position).normalized, "180 cone side A");
                outward.transform.position = new Vector2(-4f, -0.3f);
                combat.UpdateEnemyPosition(outward);
                Near(combat.AutoAim(Vector2.zero, backward, 8f, 8f),
                    ((Vector2)outward.transform.position).normalized, "180 cone side B");
                outward.gameObject.SetActive(false);

                // All split patterns search independent cones on either side of input facing.
                foreach (var pattern in new[] { FirePattern.Split15, FirePattern.Split30, FirePattern.Split60 })
                {
                    float angle = pattern == FirePattern.Split15 ? 15f : pattern == FirePattern.Split30 ? 30f : 60f;
                    Vector2 splitLeft = ProjectileAim.PatternHeading(Vector2.right, true, pattern);
                    Vector2 splitRight = ProjectileAim.PatternHeading(Vector2.right, false, pattern);
                    var splitUpper = Spawn(Quaternion.Euler(0f, 0f, angle + 6f) * Vector2.right * 4f);
                    var splitLower = Spawn(Quaternion.Euler(0f, 0f, -angle - 6f) * Vector2.right * 4f);
                    Near(combat.AutoAim(Vector2.zero, splitLeft, 8f, 8f),
                        ((Vector2)splitUpper.transform.position).normalized, pattern + " left outward");
                    Near(combat.AutoAim(Vector2.zero, splitRight, 8f, 8f),
                        ((Vector2)splitLower.transform.position).normalized, pattern + " right outward");
                    splitUpper.transform.position = Quaternion.Euler(0f, 0f, angle - 6f) * Vector2.right * 4f;
                    splitLower.transform.position = Quaternion.Euler(0f, 0f, -angle + 6f) * Vector2.right * 4f;
                    combat.UpdateEnemyPosition(splitUpper);
                    combat.UpdateEnemyPosition(splitLower);
                    Near(combat.AutoAim(Vector2.zero, splitLeft, 8f, 8f),
                        ((Vector2)splitUpper.transform.position).normalized, pattern + " left inward");
                    Near(combat.AutoAim(Vector2.zero, splitRight, 8f, 8f),
                        ((Vector2)splitLower.transform.position).normalized, pattern + " right inward");
                    splitUpper.gameObject.SetActive(false);
                    splitLower.gameObject.SetActive(false);
                    Near(combat.AutoAim(Vector2.zero, splitLeft, 8f, 8f), splitLeft, "No target " + pattern);
                }

                var cardinalTarget = Spawn(new Vector2(4f, 2f));
                Near(combat.AutoAim(Vector2.zero, Vector2.right, 8f, 8f), Vector2.right, "Normal cone misses cardinal target");
                Near(combat.AutoAim(Vector2.zero, Vector2.right, 45f, 12f),
                    ((Vector2)cardinalTarget.transform.position).normalized, "Wider WASD cone reaches target");
                Vector2 farOrigin = new Vector2(-6f, 0f);
                Near(combat.AutoAim(farOrigin, Vector2.right, 45f, 8f), Vector2.right, "Normal distance misses cardinal target");
                Near(combat.AutoAim(farOrigin, Vector2.right, 45f, 12f),
                    ((Vector2)cardinalTarget.transform.position - farOrigin).normalized, "Extended WASD range reaches target");
                cardinalTarget.gameObject.SetActive(false);
                Spawn(new Vector2(8f, 0.2f)); // Target behind the room's right boundary.
                Vector2 wallOrigin = new Vector2(6f, 0f);
                Near(combat.AutoAim(wallOrigin, Vector2.right, 10f, 4f), Vector2.right, "Wall blocks assist");
                Near(combat.AutoAim(wallOrigin, Vector2.right, 45f, 12f), Vector2.right, "Wall blocks extended cardinal assist");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void Near(Vector2 actual, Vector2 expected, string label)
        {
            if ((actual - expected).sqrMagnitude > 0.000001f)
                throw new InvalidOperationException($"{label}: expected {expected}, got {actual}.");
        }
    }
}
#endif
