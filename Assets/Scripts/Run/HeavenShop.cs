using UnityEngine;

namespace ProjectHell
{
    internal sealed class HeavenShop
    {
        private static readonly Vector2 MerchantPosition = new Vector2(0f, 3f);
        private static readonly Vector2 ExitPosition = new Vector2(0f, -4f);
        private static readonly string[] Names = { $"Heal +{DamageRules.ShopHeal} HP", "Level left", "Level right", "Weapon Lottery" };
        private readonly Transform root;
        private readonly LevelConductor conductor;
        private const int FeaturedCount = 3;
        private readonly WeaponLoadout.Entry[] featured;
        private readonly SpriteRenderer[] featuredVisuals = new SpriteRenderer[FeaturedCount];
        private string feedback;
        private float feedbackUntil;
        private int rolls;

        internal HeavenShop(Transform parent, LevelConductor conductor)
        {
            this.conductor = conductor;
            root = new GameObject("Heaven Merchant Shop").transform;
            root.SetParent(parent, false);
            featured = conductor.RollFeaturedStock(FeaturedCount);
            SquareVisual.Create(root, "Merchant Counter", MerchantPosition, new Vector2(2.8f, 0.45f),
                new Color(0.55f, 0.36f, 0.23f), 1);
            SquareVisual.Create(root, "Merchant", MerchantPosition + Vector2.up * 0.55f, new Vector2(0.64f, 0.78f),
                new Color(1f, 0.83f, 0.45f), 2);
            for (int i = 0; i < Names.Length; i++)
            {
                SquareVisual.Create(root, Names[i], Stand(i), new Vector2(1f, 0.62f),
                    i == 0 ? new Color(0.35f, 0.82f, 0.58f) : new Color(0.56f, 0.65f, 0.95f), 1);
                if (i == 0)
                {
                    SquareVisual.Create(root, "Health", Stand(i), new Vector2(0.38f, 0.12f), Color.white, 2);
                    SquareVisual.Create(root, "Health", Stand(i), new Vector2(0.12f, 0.38f), Color.white, 2);
                }
                else
                {
                    SpriteRenderer item = SquareVisual.Create(root, "Merchandise", Stand(i),
                        i <= 2 ? Vector2.one * 0.26f : new Vector2(0.52f, 0.18f), Color.white, 2);
                    if (i <= 2)
                        item.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                }
            }
            for (int i = 0; i < featured.Length; i++)
            {
                WeaponLoadout.Entry offer = featured[i];
                SquareVisual.Create(root, "Featured Weapon Stand", FeaturedStand(i), new Vector2(1.18f, 0.7f),
                    offer?.RarityColor ?? Color.gray, 1);
                if (offer == null)
                    continue;
                Sprite sprite = WeaponSpriteLibrary.Get(offer.Weapon);
                SpriteRenderer visual = SquareVisual.Create(root, "Featured " + offer.Weapon.DisplayName,
                    FeaturedStand(i), Vector2.one, Color.white, 2);
                visual.sprite = sprite;
                float longestEdge = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
                visual.transform.localScale = Vector3.one * (0.75f / Mathf.Max(0.001f, longestEdge));
                featuredVisuals[i] = visual;
            }
            SpriteRenderer exit = SquareVisual.Create(root, "Next Arena Portal", ExitPosition, Vector2.one * 1.25f,
                new Color(0.62f, 0.42f, 1f), 1);
            exit.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        internal bool ReachedExit(PlayerController player) =>
            ((Vector2)player.transform.position - ExitPosition).sqrMagnitude <= 0.8f * 0.8f;

        internal void BuyNearby(PlayerController player)
        {
            int stand = NearbyStand(player);
            if (stand < 0)
                return;
            if (stand >= Names.Length)
            {
                int index = stand - Names.Length;
                WeaponLoadout.Entry offer = featured[index];
                int price = conductor.FeaturedPrice(index);
                if (offer != null && player.Money >= price)
                {
                    player.AddMoney(-price);
                    featured[index] = null;
                    featuredVisuals[index].enabled = false;
                    conductor.LeaveWeapon(offer, FeaturedStand(index) + Vector2.up * 0.65f);
                    feedback = $"{player.name} bought {offer.Weapon.DisplayName}";
                }
                else
                    feedback = offer == null ? "Stand sold out" : $"{player.name} needs {price} money";
            }
            else if (stand == 3)
            {
                Vector2 center = Stand(stand) + new Vector2(0.65f, -1.15f);
                float angle = rolls * 137.5f * Mathf.Deg2Rad;
                float radius = 0.3f + (rolls % 5) * 0.2f;
                Vector2 position = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                WeaponLoadout.Entry drop = conductor.BuyWeaponRoll(player, position, rolls);
                if (drop != null)
                    rolls++;
                feedback = drop == null ? $"{player.name} · Roll unavailable" :
                    $"{player.name} rolled {drop.Weapon.DisplayName} · {drop.RarityName}";
            }
            else
            {
                bool purchased = stand == 0 ? player.BuyHealing() : conductor.BuyWeaponLevel(player, stand - 1);
                feedback = purchased ? $"{player.name} · {Names[stand]} purchased" : $"{player.name} · Purchase unavailable";
            }
            feedbackUntil = Time.unscaledTime + 2f;
        }

        internal void Draw(Camera camera, RunHud hud, System.Collections.Generic.IReadOnlyList<PlayerController> players)
        {
            Label(camera, MerchantPosition + Vector2.up * 0.75f, "Heaven Merchant");
            Label(camera, ExitPosition, "Next Arena");
            for (int i = 0; i < Names.Length; i++)
                Label(camera, Stand(i), $"{Names[i]} · {(i == 0 ? DamageRules.ShopHealCost.ToString() : i <= 2 ? "Lv × 5" : conductor.LotteryPrice(rolls).ToString())}");
            for (int i = 0; i < featured.Length; i++)
            {
                WeaponLoadout.Entry offer = featured[i];
                Label(camera, FeaturedStand(i), offer == null ? "Sold out" :
                    $"{offer.Weapon.DisplayName} · {conductor.FeaturedPrice(i)}");
            }
            for (int slot = 0; slot < players.Count; slot++)
            {
                PlayerController player = players[slot];
                int stand = player.CanFight ? NearbyStand(player) : -1;
                if (stand < 0)
                    continue;
                if (stand >= Names.Length)
                {
                    int index = stand - Names.Length;
                    WeaponLoadout.Entry offer = featured[index];
                    if (offer != null)
                    {
                        string action = $"{(player.UsesKeyboard ? "G" : "A")} to buy · {conductor.FeaturedPrice(index)}";
                        hud.DrawWeaponComparison(player, offer, camera.WorldToScreenPoint(FeaturedStand(index)),
                            slot > 0 && NearbyStand(players[0]) == stand, action);
                    }
                    continue;
                }
                var entry = stand == 1 || stand == 2 ? player.EquippedEntry(stand - 1) : null;
                string price = stand == 0 ? DamageRules.ShopHealCost.ToString() : stand == 3 ? conductor.LotteryPrice(rolls).ToString() : entry != null ? $"{entry.Level * 5}" : "Unavailable";
                GUI.Box(new Rect((Screen.width - 296f) * 0.5f, 92f + slot * 29f, 296f, 27f),
                    $"{player.name} · {Names[stand]} · {price} · {(player.UsesKeyboard ? "G" : "A")} to {(stand == 3 ? "roll" : "buy")}");
            }
            if (Time.unscaledTime < feedbackUntil)
                GUI.Box(new Rect((Screen.width - 296f) * 0.5f, 151f, 296f, 25f), feedback);
        }

        internal void Remove()
        {
            foreach (WeaponLoadout.Entry offer in featured)
                if (offer?.Weapon is MonoBehaviour weapon)
                    Object.Destroy(weapon);
            root.gameObject.SetActive(false);
            Object.Destroy(root.gameObject);
        }

        private static Vector2 Stand(int index) => new Vector2((index - 1.5f) * 2.65f, 1.6f);
        private static Vector2 FeaturedStand(int index) => new Vector2((index - 1) * 3.5f, -2.55f);

        private static int NearbyStand(PlayerController player)
        {
            Vector2 position = player.transform.position;
            for (int i = 0; i < Names.Length; i++)
                if ((position - Stand(i)).sqrMagnitude <= 1.15f * 1.15f)
                    return i;
            for (int i = 0; i < FeaturedCount; i++)
                if ((position - FeaturedStand(i)).sqrMagnitude <= 1.15f * 1.15f)
                    return Names.Length + i;
            return -1;
        }

        private static void Label(Camera camera, Vector2 position, string label)
        {
            Vector3 screen = camera.WorldToScreenPoint(position);
            GUI.Box(new Rect(screen.x - 61f, Screen.height - screen.y - 37f, 122f, 24f), label);
        }
    }
}
