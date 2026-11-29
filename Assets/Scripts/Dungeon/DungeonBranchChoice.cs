using UnityEngine;
using DungeonCleaner.Player;
using DungeonCleaner.Combat;

namespace DungeonCleaner.Dungeon
{
    public enum DungeonRouteType
    {
        Shop,
        Treasure,
        Challenge
    }

    public class DungeonBranchChoice : RoomInteractable
    {
        public DungeonRouteType route;
        private static Sprite markerSprite;

        public override string Prompt(PlayerStats player)
        {
            switch (route)
            {
                case DungeonRouteType.Shop: return "F • MERCHANT Route — buy supplies with coins";
                case DungeonRouteType.Treasure: return "F • TREASURE Route — claim 20 coins";
                default: return "F • CHALLENGE Route — 2-enemy ambush, +18 coins";
            }
        }

        public override bool TryInteract(PlayerStats player)
        {
            if (!CanInteract(player)) return false;
            return room.TryChooseBranch(route, player);
        }

        public void SetUp(DungeonRoom owner, DungeonRouteType type)
        {
            room = owner;
            route = type;
            interactionRadius = 1.35f;

            var renderer = gameObject.AddComponent<SpriteRenderer>();
            string spritePath = type switch
            {
                DungeonRouteType.Shop => "Props/CyberCanal/cyber_terminal_holo",
                DungeonRouteType.Treasure => "Props/CyberCanal/cyber_hatch_metal",
                _ => "Props/CyberCanal/cyber_beacon_laser"
            };
            Sprite branchSprite = Resources.Load<Sprite>(spritePath);
            if (branchSprite == null)
            {
                if (markerSprite == null)
                {
                    var texture = Texture2D.whiteTexture;
                    markerSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
                }
                branchSprite = markerSprite;
                renderer.color = type == DungeonRouteType.Shop ? new Color(0.15f, 0.75f, 0.95f) :
                    type == DungeonRouteType.Treasure ? new Color(1f, 0.75f, 0.18f) : new Color(0.95f, 0.25f, 0.2f);
                transform.localScale = new Vector3(0.7f, 0.7f, 1f);
            }
            else
            {
                renderer.color = Color.white;
                transform.localScale = new Vector3(0.65f, 0.65f, 1f);
            }
            renderer.sprite = branchSprite;
            renderer.sortingOrder = 6;

            var labelObject = new GameObject("RouteLabel");
            labelObject.transform.SetParent(transform, false);
            labelObject.transform.localPosition = Vector3.up * 1.35f;
            var label = labelObject.AddComponent<TextMesh>();
            label.anchor = TextAnchor.LowerCenter;
            label.alignment = TextAlignment.Center;
            label.characterSize = 0.08f;
            label.fontSize = 64;
            label.color = Color.white;
            label.text = type == DungeonRouteType.Shop ? "SHOP" :
                type == DungeonRouteType.Treasure ? "LOOT" : "RISK";
            label.GetComponent<MeshRenderer>().sortingOrder = 9;
        }
    }
}
