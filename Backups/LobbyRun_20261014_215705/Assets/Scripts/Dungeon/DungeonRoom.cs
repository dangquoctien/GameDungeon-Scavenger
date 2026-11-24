using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Enemies;
using DungeonCleaner.Combat;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Dungeon
{
    public class DungeonRoom : MonoBehaviour
    {
        [Header("Room Configuration")]
        public int roomIndex = 0;
        public bool isBossRoom = false;
        public bool isCleared = false;
        public bool isPlayerInside = false;

        [Header("Spawn Waves")]
        public int totalWaves = 2;
        public int currentWave = 0;
        public int enemiesPerWave = 4;
        public List<DoorController> doors = new List<DoorController>();

        [Header("Prefabs / Spawn points")]
        public Transform[] enemySpawnPoints;
        public GameObject slimePrefab;
        public GameObject dronePrefab;
        public GameObject houndPrefab;
        public GameObject kolPrefab;
        public GameObject bossPrefab;

        private List<EnemyBase> activeEnemies = new List<EnemyBase>();

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isCleared || isPlayerInside) return;

            if (other.CompareTag("Player") || other.GetComponent<Player.PlayerController>() != null)
            {
                EnterRoom();
            }
        }

        public void EnterRoom()
        {
            isPlayerInside = true;
            CloseDoors();
            StartCoroutine(StartWaveRoutine());
        }

        public void CloseDoors()
        {
            foreach (var door in doors)
            {
                if (door != null) door.SetDoorState(false);
            }
        }

        public void OpenDoors()
        {
            foreach (var door in doors)
            {
                if (door != null) door.SetDoorState(true);
            }
        }

        private IEnumerator StartWaveRoutine()
        {
            yield return new WaitForSeconds(0.5f);

            while (currentWave < totalWaves)
            {
                currentWave++;
                FloatingText.Create(transform.position, isBossRoom ? "!!! WARNING: CMS COMPILER DETECTED !!!" : $"WAVE {currentWave}/{totalWaves}", Color.red, 1.2f);

                SpawnEnemiesForWave();

                // Wait until all enemies are defeated
                while (activeEnemies.Count > 0)
                {
                    activeEnemies.RemoveAll(e => e == null || e.IsDead);
                    yield return new WaitForSeconds(0.5f);
                }

                yield return new WaitForSeconds(1f);
            }

            RoomCleared();
        }

        private void SpawnEnemiesForWave()
        {
            if (isBossRoom)
            {
                // Spawn CMS Boss
                Vector3 bossPos = transform.position + Vector3.up * 1f;
                if (bossPrefab != null)
                {
                    GameObject bossInstance = Instantiate(bossPrefab, bossPos, Quaternion.identity);
                    CMSBoss bossComp = bossInstance.GetComponent<CMSBoss>();
                    if (bossComp != null) activeEnemies.Add(bossComp);
                    return;
                }

                GameObject bossObj = new GameObject("CMS_Boss");
                bossObj.transform.position = bossPos;
                var sr = bossObj.AddComponent<SpriteRenderer>();
                sr.color = Color.magenta;
                sr.sortingOrder = 20;
                bossObj.transform.localScale = Vector3.one * 2.2f;
                bossObj.AddComponent<CircleCollider2D>().radius = 0.6f;
                CMSBoss fallbackBoss = bossObj.AddComponent<CMSBoss>();
                activeEnemies.Add(fallbackBoss);
                return;
            }

            // Normal wave
            int count = enemiesPerWave + currentWave;
            for (int i = 0; i < count; i++)
            {
                Vector3 spawnPos = transform.position + (Vector3)Random.insideUnitCircle * 3.5f;
                int roll = Random.Range(0, 4);
                GameObject prefabToSpawn = null;
                switch (roll)
                {
                    case 0: prefabToSpawn = slimePrefab; break;
                    case 1: prefabToSpawn = dronePrefab; break;
                    case 2: prefabToSpawn = houndPrefab; break;
                    case 3: prefabToSpawn = kolPrefab; break;
                }

                if (prefabToSpawn != null)
                {
                    GameObject inst = Instantiate(prefabToSpawn, spawnPos, Quaternion.identity);
                    EnemyBase eBase = inst.GetComponent<EnemyBase>();
                    if (eBase != null) activeEnemies.Add(eBase);
                    continue;
                }

                // Fallback procedural generation if prefabs are unassigned
                GameObject enemyObj = new GameObject("Enemy_" + i);
                enemyObj.transform.position = spawnPos;
                var sr = enemyObj.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 10;
                var col = enemyObj.AddComponent<CircleCollider2D>();
                col.radius = 0.4f;

                EnemyBase e = null;
                switch (roll)
                {
                    case 0:
                        sr.color = Color.green;
                        e = enemyObj.AddComponent<BioSlime>();
                        break;
                    case 1:
                        sr.color = Color.cyan;
                        e = enemyObj.AddComponent<CameraDrone>();
                        break;
                    case 2:
                        sr.color = new Color(1f, 0.5f, 0f); // Orange
                        e = enemyObj.AddComponent<MutantHound>();
                        break;
                    case 3:
                        sr.color = Color.yellow;
                        e = enemyObj.AddComponent<KOLTankAI>();
                        break;
                }

                if (e != null) activeEnemies.Add(e);
            }
        }

        private void RoomCleared()
        {
            isCleared = true;
            OpenDoors();
            FloatingText.Create(transform.position, "ROOM SANITIZED!", Color.green, 1.4f);
            SoundManager.Instance?.PlaySound(SoundType.UpgradeSelect);

            // Trigger upgrade popup after clearing room
            if (!isBossRoom && GameManager.Instance != null && GameManager.Instance.upgradeUI != null)
            {
                GameManager.Instance.upgradeUI.ShowUpgradeSelection();
            }
        }
    }
}