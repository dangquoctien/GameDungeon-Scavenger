using UnityEngine;
using DungeonCleaner.Player;
using DungeonCleaner.Combat;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Dungeon
{
    public enum ShopItemType
    {
        Health,
        Shield,
        Energy,
        Damage
    }

    public class DungeonShopStation : RoomInteractable
    {
        public ShopItemType item;
        public int price = 12;
        private static Sprite markerSprite;

        public override string Prompt(PlayerStats player)
        {
            string offer = item switch
            {
                ShopItemType.Health => "+2 HP",
                ShopItemType.Shield => "+2 Armor",
                ShopItemType.Energy => "+40 Energy",
                _ => "+10% Damage this run"
            };
            return $"F • Vending Machine: {offer} • {price} coins";
        }

        public override bool TryInteract(PlayerStats player)
        {
            if (!CanInteract(player)) return false;
            if (player.coins < price)
            {
                FloatingText.Create(transform.position, "NOT ENOUGH COINS", Color.yellow);
                return false;
            }

            switch (item)
            {
                case ShopItemType.Health:
                    if (player.currentHealth >= player.maxHealth) return false;
                    player.Heal(2f);
                    break;
                case ShopItemType.Shield:
                    if (player.currentShield >= player.maxShield) return false;
                    player.RestoreShield(2f);
                    break;
                case ShopItemType.Energy:
                    if (player.currentEnergy >= player.maxEnergy) return false;
                    player.RestoreEnergy(40f);
                    break;
                case ShopItemType.Damage:
                    player.damageMultiplier *= 1.1f;
                    break;
            }

            player.AddCoins(-price);
            SoundManager.Instance?.PlaySound(SoundType.PickupCrystal);
            FloatingText.Create(transform.position, "PURCHASED • -" + price + " COINS", Color.cyan);
            return true;
        }

        public void SetUp(DungeonRoom owner, ShopItemType offer, int cost)
        {
            room = owner;
            item = offer;
            price = cost;
            interactionRadius = 1.5f;

            var renderer = gameObject.AddComponent<SpriteRenderer>();
            if (markerSprite == null)
            {
                markerSprite = Resources.Load<Sprite>("Props/CyberCanal/cyber_terminal_holo");
            }
            if (markerSprite == null)
            {
                var texture = Texture2D.whiteTexture;
                markerSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
                renderer.color = new Color(0.1f, 0.85f, 0.75f);
                transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            }
            else
            {
                renderer.color = Color.white;
                transform.localScale = new Vector3(0.62f, 0.62f, 1f);
            }
            renderer.sprite = markerSprite;
            renderer.sortingOrder = 5;

            var labelObject = new GameObject("OfferLabel");
            labelObject.transform.SetParent(transform, false);
            labelObject.transform.localPosition = Vector3.up * 1.35f;
            var label = labelObject.AddComponent<TextMesh>();
            label.anchor = TextAnchor.LowerCenter;
            label.alignment = TextAlignment.Center;
            label.characterSize = 0.08f;
            label.fontSize = 64;
            label.color = Color.white;
            label.text = offer switch
            {
                ShopItemType.Health => "MED",
                ShopItemType.Shield => "ARM",
                ShopItemType.Energy => "ENG",
                _ => "DMG"
            };
            label.GetComponent<MeshRenderer>().sortingOrder = 9;
        }
    }
}
