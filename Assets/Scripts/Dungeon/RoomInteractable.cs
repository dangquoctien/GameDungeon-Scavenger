using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Dungeon
{
    public abstract class RoomInteractable : MonoBehaviour
    {
        public static readonly List<RoomInteractable> Active = new List<RoomInteractable>();

        public DungeonRoom room;
        public float interactionRadius = 2f;

        protected virtual void OnEnable()
        {
            if (!Active.Contains(this)) Active.Add(this);
        }

        protected virtual void OnDisable()
        {
            Active.Remove(this);
        }

        protected bool CanInteract(PlayerStats player)
        {
            return player != null && room != null && room.isCleared && !room.BonusEncounterActive &&
                (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing) &&
                Vector2.Distance(player.transform.position, transform.position) <= interactionRadius;
        }

        public abstract string Prompt(PlayerStats player);
        public abstract bool TryInteract(PlayerStats player);
    }
}
