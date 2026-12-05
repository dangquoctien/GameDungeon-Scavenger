#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using DungeonCleaner.Combat;
using DungeonCleaner.Dungeon;
using DungeonCleaner.Enemies;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;
using DungeonCleaner.UI;

namespace DungeonCleaner.DebugTools
{
    /// <summary>
    /// Bài chạy thử tự động các cơ chế lén lút trong scene Game.
    /// Chỉ tồn tại trong Editor: mở scene, bấm Play, driver tự giả lập phím và ghi kết quả
    /// ra Logs/scavenger_playtest.txt rồi thoát Play mode.
    /// </summary>
    public class ScavengerPlayTestDriver : MonoBehaviour
    {
        public static string ReportPath =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "scavenger_playtest.txt"));

        readonly StringBuilder log = new StringBuilder();
        readonly HashSet<KeyCode> heldKeys = new HashSet<KeyCode>();
        readonly HashSet<KeyCode> downKeys = new HashSet<KeyCode>();
        float axisX;
        float axisY;
        int failures;
        int passes;
        bool finished;
        float startedAt;

        void Start()
        {
            DontDestroyOnLoad(gameObject);
            UnityEditor.EditorApplication.isPaused = false;
            startedAt = Time.realtimeSinceStartup;
            StartCoroutine(RunGuarded());
        }

        void Update()
        {
            if (finished) return;
            if (UnityEditor.EditorApplication.isPaused) UnityEditor.EditorApplication.isPaused = false;
            if (Time.realtimeSinceStartup - startedAt < 180f) return;
            Fail("Bài chạy thử quá 180 giây, dừng lại");
            Finish();
        }

        IEnumerator RunGuarded()
        {
            var inner = Run();
            while (true)
            {
                object current;
                try
                {
                    if (!inner.MoveNext()) break;
                    current = inner.Current;
                }
                catch (Exception exception)
                {
                    Fail("Ngoại lệ khi chạy thử: " + exception);
                    break;
                }
                yield return current;
            }
            Finish();
        }

        IEnumerator Run()
        {
            ScavengerInput.HeldOverride = key => heldKeys.Contains(key);
            ScavengerInput.DownOverride = key => downKeys.Contains(key);
            ScavengerInput.AxisOverride = axis =>
                axis == "Horizontal" ? axisX : axis == "Vertical" ? axisY : 0f;

            Line($"=== CHẠY THỬ SCENE GAME ({DateTime.Now:HH:mm:ss}) ===");

            yield return WaitUntil(
                () => GameManager.Instance != null &&
                      GameManager.Instance.CurrentState == GameState.Playing &&
                      PlayerStats.Instance != null,
                20f, "scene Game vào trạng thái chơi");

            var main = PlayerStats.Instance;
            if (main == null)
            {
                Fail("Không tìm thấy nhân vật chính");
                yield break;
            }

            var controller = main.GetComponent<PlayerController>();
            var mining = main.GetComponent<ScavengerMining>();
            var skills = main.GetComponent<ScavengerSkills>();
            var skill = main.GetComponent<CharacterSkill>();
            var weapon = main.GetComponent<SoulKnightWeapon>();
            var rigidbody = main.GetComponent<Rigidbody2D>();

            Check("Nhân vật chính là Thợ Mỏ", RunSession.Character != null && RunSession.Character.characterId == "miner");
            Check("Nhân vật chính có hình thợ mỏ", main.GetComponent<MinerAppearance>() != null);
            Check("Ví tinh thể dùng chung ngoài map", main.coins == RunSession.CrystalBank);
            Check("Lượt chiêu mộ miễn phí sẵn sàng", TreasureChestRecruitment.FreeRecruitAvailable);
            Check("Nhân vật chính có ScavengerMining", mining != null);
            Check("Nhân vật chính có ScavengerSkills", skills != null);
            Check("CharacterSkill vẫn bật (không tắt component)", skill != null && skill.enabled);
            Check("Chiêu nhân vật chính bị chặn kích hoạt", skill != null && skill.activationBlocked);
            Check("Vũ khí nhân vật chính bị tắt", weapon != null && !weapon.enabled);
            Line($"  sức bền tối đa: {mining.MaxStamina:0.0}s (hạng {RunSession.StaminaRank})");

            // --- Toolkit hai chế độ ---
            yield return WaitUntil(() => FindFirstObjectByType<ScavengerToolkitUI>() != null, 3f,
                "toolkit thợ mỏ được tạo");
            var toolkit = FindFirstObjectByType<ScavengerToolkitUI>();
            yield return new WaitForSecondsRealtime(0.45f);
            Check("Toolkit thợ mỏ có 3 ô kỹ năng", toolkit != null && toolkit.SkillSlotCount == 3);
            Check("Toolkit mặc định là giao diện thợ mỏ", toolkit != null && toolkit.MinerMode);
            Check("Nút NPC ẩn khi điều khiển thợ mỏ", toolkit != null && toolkit.NpcAlpha < 0.05f);

            bool hasMinerStamina = false;
            bool hasMinerAttack = false;
            for (int i = 0; i < UpgradeDatabase.AllUpgrades.Length; i++)
            {
                var option = UpgradeDatabase.AllUpgrades[i];
                if (!option.miner) continue;
                if (option.id == "miner_stamina") hasMinerStamina = true;
                if (option.id == "damage" || option.id == "attack" || option.id == "crit") hasMinerAttack = true;
            }
            var minerRoll = UpgradeDatabase.GetRandomThree(true);
            bool onlyMinerOptions = minerRoll.Length > 0;
            for (int i = 0; i < minerRoll.Length; i++)
                if (!minerRoll[i].miner) onlyMinerOptions = false;
            Check("Bảng nâng cấp thợ mỏ có sức bền/kỹ năng", hasMinerStamina);
            Check("Bảng nâng cấp thợ mỏ không có tấn công", !hasMinerAttack);
            Check("Lựa chọn nâng cấp thợ mỏ tách khỏi KOL", onlyMinerOptions);

            // --- Mỏ quặng ---
            EnergyCrystalNode node = null;
            yield return WaitUntil(() =>
            {
                node = NearestNode(main.transform.position);
                return EnergyCrystalNode.Active.Count > 0;
            }, 12f, "mỏ quặng sinh ra");
            Line($"  số mỏ trong scene: {EnergyCrystalNode.Active.Count}");
            Check("Mỏ quặng sinh ra trong scene", EnergyCrystalNode.Active.Count > 0);
            var oreRenderer = node != null ? node.GetComponent<SpriteRenderer>() : null;
            Check("Mỏ dùng hình đá + tinh thể mới",
                oreRenderer != null && oreRenderer.sprite != null && oreRenderer.sprite.name.StartsWith("ore_"));
            Check("Mỏ có quầng sáng", node != null && node.transform.Find("CrystalGlow") != null);

            if (node == null) node = EnergyCrystalNode.Active.Count > 0 ? EnergyCrystalNode.Active[0] : null;
            if (node == null)
            {
                Fail("Không có mỏ để đào, dừng phần đào quặng");
            }
            else
            {
                main.transform.position = node.transform.position + new Vector3(0f, -0.9f, 0f);
                if (rigidbody != null) rigidbody.linearVelocity = Vector2.zero;
                yield return new WaitForSecondsRealtime(0.3f);

                int coinsBefore = main.coins;
                heldKeys.Add(KeyCode.J);
                // Lấy mức ồn cao nhất trong lúc đào: thanh ồn tự tụt mỗi giây nên
                // một mẫu đúng lúc giữa hai nhát đào có thể đã về 0.
                float noisePeak = 0f;
                float mineWindowEnd = Time.realtimeSinceStartup + 0.8f;
                while (Time.realtimeSinceStartup < mineWindowEnd)
                {
                    noisePeak = Mathf.Max(noisePeak, NoiseMeter.Level);
                    yield return null;
                }

                Check("Giữ J thì bắt đầu đào", mining.IsMining);
                Check("Mỏ nhận sát thương", node.Progress01 > 0f || node.Depleted);
                Line($"  ồn cao nhất khi đào: {noisePeak:0.###}");
                Check("Đào làm thanh ồn tăng", noisePeak > 0.01f);

                var hud = UnityEngine.Object.FindFirstObjectByType<ScavengerHud>();
                Check("Thanh ồn hiện cạnh mỏ đang đào", hud != null && hud.NoiseVisible);
                Check("Thanh ồn chạy dọc",
                    hud != null && hud.NoiseFill != null && hud.NoiseFill.fillMethod == Image.FillMethod.Vertical);

                yield return new WaitForSecondsRealtime(0.2f);

                float deadline = Time.realtimeSinceStartup + 10f;
                while (node != null && !node.Depleted && Time.realtimeSinceStartup < deadline)
                    yield return null;

                heldKeys.Remove(KeyCode.J);
                yield return new WaitForSecondsRealtime(0.4f);

                Check("Giữ J đủ lâu thì mỏ vỡ", node.Depleted);
                Check($"Vỡ mỏ nhận {node.crystalYield} tinh thể",
                    main.coins >= coinsBefore + node.crystalYield);
                Check("Nhả J thì dừng đào", !mining.IsMining);
            }

            // --- Đi lén bằng Shift ---
            yield return new WaitForSecondsRealtime(0.5f);
            heldKeys.Add(KeyCode.LeftShift);
            axisX = 1f;
            yield return new WaitForSecondsRealtime(0.4f);

            Check("Giữ Shift thì đi chậm", controller.SpeedMultiplierOverride < 0.6f);
            float staminaBeforeSneak = mining.Stamina01;
            float noiseBeforeSneak = NoiseMeter.Level;
            yield return new WaitForSecondsRealtime(0.7f);
            Check("Đi lén không tốn sức", mining.Stamina01 >= staminaBeforeSneak - 0.01f);
            Check("Đi lén không gây thêm ồn", NoiseMeter.Level <= noiseBeforeSneak + 0.001f);

            heldKeys.Remove(KeyCode.LeftShift);
            yield return new WaitForSecondsRealtime(0.25f);
            Check("Nhả Shift thì chạy bình thường", controller.SpeedMultiplierOverride > 0.99f);

            // --- Chạy hết sức thì thở dốc ---
            // Giữ nhân vật quanh điểm xuất phát để không chạy lạc sang phòng khác giữa bài thử.
            var anchor = main.transform.position;
            float runDeadline = Time.realtimeSinceStartup + mining.MaxStamina + 3f;
            while (!mining.IsExhausted && Time.realtimeSinceStartup < runDeadline)
            {
                if (Vector2.Distance(main.transform.position, anchor) > 3f)
                    main.transform.position = anchor;
                yield return null;
            }

            Check("Chạy hết sức thì kiệt sức", mining.IsExhausted);
            Check("Kiệt sức thì khoá di chuyển", controller.MovementLocked);

            // HUD vẽ lại trong LateUpdate nên chờ thêm hai frame rồi mới đọc nhãn.
            yield return null;
            yield return null;

            var staminaHud = UnityEngine.Object.FindFirstObjectByType<ScavengerHud>();
            Check("HUD báo đang thở dốc",
                staminaHud != null && staminaHud.StaminaTitleText.Contains("EXHAUSTED"));

            axisX = 0f;
            yield return WaitUntil(() => !mining.IsExhausted, mining.MaxStamina * 3f + 8f, "hồi sức sau khi thở dốc");            Check("Hồi đủ sức thì đi lại được", !mining.IsExhausted && !controller.MovementLocked);

            // --- Ba kỹ năng ---
            var prefab = Resources.Load<GameObject>("Companions/PF_Player_Knight");
            Check("Có prefab KOL để thử", prefab != null);
            GameObject ally = null;
            PlayerStats allyStats = null;
            CompanionQuirk allyQuirk = null;
            if (prefab != null)
            {
                ally = Instantiate(prefab, main.transform.position + new Vector3(1.4f, 0f, 0f), Quaternion.identity);
                allyStats = ally.GetComponent<PlayerStats>();
                if (allyStats != null) allyStats.isCompanion = true;
                yield return null;

                // Đi đúng đường tuyển KOL của game: mở hòm sẽ gắn CompanionControlManager vào nhân vật chính.
                var manager = CompanionControlManager.Instance;
                if (manager == null) manager = main.gameObject.AddComponent<CompanionControlManager>();
                Check("Có CompanionControlManager", manager != null);
                if (manager != null) manager.RegisterCompanion(ally);
                // Tạm tắt thói xấu để các check AI cũ chạy đúng hành vi đi theo,
                // phần thói xấu được bật lại và kiểm tra riêng bên dưới.
                allyQuirk = ally.GetComponent<CompanionQuirk>();
                if (allyQuirk != null) allyQuirk.enabled = false;
            }
            yield return new WaitForSecondsRealtime(0.4f);

            var roster = CompanionRoster.Ensure();
            Check("KOL được ghi vào danh sách", roster.Entries.Count > 0);

            if (ally != null && allyStats != null)
            {
                ally.transform.position = main.transform.position + new Vector3(1.2f, 0f, 0f);
                allyStats.currentHealth = Mathf.Max(1f, allyStats.maxHealth - 3f);
                float healthBeforeHeal = allyStats.currentHealth;
                yield return PressKey(KeyCode.Alpha1);
                yield return new WaitForSecondsRealtime(0.2f);
                Check("Phím 1 hồi máu KOL chỉ định", allyStats.currentHealth > healthBeforeHeal + 0.5f);

                ally.transform.position = main.transform.position + new Vector3(5f, 0f, 0f);
                yield return PressKey(KeyCode.Alpha2);
                yield return new WaitForSecondsRealtime(0.2f);
                Check("Phím 2 kéo KOL về sát bên",
                    Vector2.Distance(ally.transform.position, main.transform.position) < 2.5f);

                yield return PressKey(KeyCode.Alpha3);
                yield return new WaitForSecondsRealtime(0.2f);
                Check("Phím 3 buff tốc chạy",
                    ally.GetComponent<TimedSpeedBuff>() != null || main.GetComponent<TimedSpeedBuff>() != null);

                // --- Menu ESC và hồi sinh KOL ---
                var allyHealth = ally.GetComponent<PlayerHealth>();
                var entry = roster != null ? roster.Find(allyStats) : null;
                Check("KOL có mục trong danh sách", entry != null);

                allyStats.currentShield = 0f;
                if (allyHealth != null) allyHealth.TakeDamage(999f, Vector2.zero);
                yield return new WaitForSecondsRealtime(0.4f);
                Check("KOL gục thì được giữ lại chờ hồi sinh",
                    entry != null && entry.downed && !ally.activeSelf);

                main.AddCoins(1000);
                if (GameManager.Instance != null) GameManager.Instance.TogglePause();
                yield return new WaitForSecondsRealtime(0.3f);

                Check("ESC mở menu tạm dừng",
                    GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused &&
                    Time.timeScale == 0f);

                yield return new WaitForSecondsRealtime(0.2f);

                var panel = UnityEngine.Object.FindFirstObjectByType<ReviveMenuPanel>(FindObjectsInactive.Include);
                Check("Menu ESC có bảng danh sách KOL", panel != null && panel.gameObject.activeInHierarchy);

                bool hasReviveButton = false;
                if (panel != null)
                {
                    var buttons = panel.GetComponentsInChildren<Button>(true);
                    for (int i = 0; i < buttons.Length; i++)
                        if (buttons[i].name == "Revive") hasReviveButton = true;
                }
                Check("KOL gục có nút hồi sinh", hasReviveButton);

                if (entry != null && roster != null)
                {
                    int coinsBeforeRevive = main.coins;
                    int price = entry.RevivePrice;
                    bool revived = roster.TryRevive(entry);
                    yield return new WaitForSecondsRealtime(0.4f);
                    Check("Trả vàng hồi sinh KOL", revived && ally.activeSelf && allyStats.currentHealth > 0f);
                    Check("Hồi sinh trừ đúng giá", main.coins == coinsBeforeRevive - price);
                }

                if (GameManager.Instance != null) GameManager.Instance.TogglePause();
                yield return new WaitForSecondsRealtime(0.2f);

                // --- AI của KOL và đổi nhân vật bằng Tab ---
                var manager = CompanionControlManager.Instance;
                var allyController = ally.GetComponent<PlayerController>();
                // Tắt quái trong bán kính để AI chắc chắn đi theo thay vì đứng bắn mục tiêu.
                var nearbyEnemies = UnityEngine.Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
                for (int e = 0; e < nearbyEnemies.Length; e++)
                    if (nearbyEnemies[e] != null) nearbyEnemies[e].gameObject.SetActive(false);
                ally.transform.position = main.transform.position + new Vector3(6f, 0f, 0f);
                yield return new WaitForSecondsRealtime(1.4f);
                Check("KOL tự chạy theo nhân vật chính (AI còn chạy)",
                    Vector2.Distance(ally.transform.position, main.transform.position) < 5.5f);

                // --- Thói xấu riêng của từng NPC ---
                var quirk = allyQuirk;
                var kKnight = CompanionQuirk.KindFor(CharacterArchetype.Knight);
                var kRogue = CompanionQuirk.KindFor(CharacterArchetype.Rogue);
                var kWitch = CompanionQuirk.KindFor(CharacterArchetype.Witch);
                var kAssassin = CompanionQuirk.KindFor(CharacterArchetype.Assassin);
                Check("KOL có thói xấu riêng", quirk != null && quirk.Kind == kKnight);
                Check("Mỗi NPC một thói xấu khác nhau",
                    kKnight != kRogue && kKnight != kWitch && kKnight != kAssassin &&
                    kRogue != kWitch && kRogue != kAssassin && kWitch != kAssassin);
                Line($"  Hiệp sĩ: {CompanionQuirk.NameFor(kKnight)} | Rogue: {CompanionQuirk.NameFor(kRogue)} | " +
                     $"Phù thủy: {CompanionQuirk.NameFor(kWitch)} | Sát thủ: {CompanionQuirk.NameFor(kAssassin)}");
                Check("Tên thói xấu khớp từng NPC",
                    CompanionQuirk.NameFor(kKnight) == "LÀM MÀU" &&
                    CompanionQuirk.NameFor(kRogue) == "TRỐN VIỆC" &&
                    CompanionQuirk.NameFor(kWitch) == "HỌP HÀNH" &&
                    CompanionQuirk.NameFor(kAssassin) == "ĐỔ LỖI");

                if (quirk != null)
                {
                    quirk.enabled = true;
                    quirk.ForceTrigger();
                    yield return null;
                    Check("Giở thói xấu thì có câu châm biếm",
                        quirk.IsBusy && !string.IsNullOrEmpty(quirk.LastLine));

                    ally.transform.position = main.transform.position + new Vector3(6f, 0f, 0f);
                    Vector2 standStart = ally.transform.position;
                    main.transform.position -= new Vector3(4f, 0f, 0f);
                    yield return new WaitForSecondsRealtime(0.7f);
                    Check("Đang làm màu thì KOL đứng yên, không đi theo",
                        Vector2.Distance(ally.transform.position, standStart) < 0.9f);

                    yield return WaitUntil(() => !quirk.IsBusy, 6f, "hết thói xấu");
                    Check("Hết thói xấu thì KOL quay lại làm việc", !quirk.IsBusy);
                    main.transform.position += new Vector3(4f, 0f, 0f);
                }

                if (manager != null && allyController != null)
                {
                    manager.SetControlledActor(allyController);
                    yield return new WaitForSecondsRealtime(0.45f);
                    Check("Đổi sang điều khiển KOL được", manager.ControlledController == allyController);
                    var mainAI = main.GetComponent<CompanionCombatAI>();
                    Check("Nhân vật chính chuyển sang chế độ tự động", mining.AutoPilotActive);
                    Check("Tự động đào tắt AI chiến đấu của thợ mỏ", mainAI != null && !mainAI.enabled);
                    Check("CharacterSkill nhân vật chính vẫn chạy khi AI điều khiển",
                        skill != null && skill.enabled);
                    Check("Toolkit đổi sang giao diện NPC",
                        toolkit != null && !toolkit.MinerMode && toolkit.NpcAlpha > 0.9f);

                    // Thợ mỏ do AI điều khiển phải tự đào mỏ gần nhất.
                    var autoNode = NearestNode(main.transform.position);
                    if (autoNode != null)
                    {
                        main.transform.position = autoNode.transform.position + new Vector3(0f, -0.9f, 0f);
                        yield return new WaitForSecondsRealtime(1.1f);
                        Check("Thợ mỏ tự đào tinh thể khi AI điều khiển",
                            mining.IsMining || autoNode.Progress01 > 0f || autoNode.Depleted);
                    }

                    // Bị quái đánh trúng thì chuyển sang chạy né, an toàn rồi mới đào tiếp.
                    var mainHealth = main.GetComponent<PlayerHealth>();
                    if (mainHealth != null)
                    {
                        mainHealth.TakeDamage(0.5f, Vector2.zero);
                        yield return null;
                        Check("Bị đánh trúng thì thợ mỏ bật né quái", mining.IsFleeing);
                        yield return new WaitForSecondsRealtime(mining.calmDuration + 0.6f);
                        Check("An toàn trở lại thì thợ mỏ đi đào tiếp", !mining.IsFleeing);
                    }

                    manager.SetControlledActor(controller);
                    yield return new WaitForSecondsRealtime(0.45f);
                    Check("Trả điều khiển về nhân vật chính", manager.ControlledController == controller);
                    Check("Toolkit trở lại giao diện thợ mỏ",
                        toolkit != null && toolkit.MinerMode && toolkit.MinerAlpha > 0.9f);
                }
            }

            // --- Trạm chiêu mộ: mở thử để chụp giao diện mới ---
            var chest = UnityEngine.Object.FindFirstObjectByType<TreasureChestRecruitment>();
            if (chest != null)
            {
                main.transform.position = chest.transform.position + Vector3.down * 1.2f;
                yield return null;
                bool opened = chest.TryInteract(main);
                yield return new WaitForSecondsRealtime(0.35f);
                Check("Mở rương chiêu mộ được", opened);
                var menuObject = GameObject.Find("KOL Companion Selection");
                if (menuObject != null) Destroy(menuObject);
                Time.timeScale = 1f;
                yield return null;
            }

            Line("--- Hết bài chạy thử ---");
        }

        IEnumerator PressKey(KeyCode key)
        {
            downKeys.Add(key);
            yield return null;
            yield return null;
            downKeys.Remove(key);
        }

        IEnumerator WaitUntil(Func<bool> condition, float timeout, string label)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < deadline)
                yield return null;
            if (!condition()) Fail($"Hết thời gian chờ: {label} [{Diag()}]");
        }

        string Diag()
        {
            var gm = GameManager.Instance;
            var state = gm != null ? gm.CurrentState.ToString() : "không có GameManager";
            var stats = PlayerStats.Instance;
            var pos = stats != null ? stats.transform.position.ToString() : "?";
            return $"trạng thái={state}, timeScale={Time.timeScale:0.##}, vị trí={pos}";
        }

        static EnergyCrystalNode NearestNode(Vector3 position)
        {
            EnergyCrystalNode best = null;
            float bestDistance = float.MaxValue;
            var nodes = EnergyCrystalNode.Active;
            for (int i = 0; i < nodes.Count; i++)
            {
                var candidate = nodes[i];
                if (candidate == null || candidate.Depleted) continue;
                float distance = Vector2.Distance(position, candidate.transform.position);
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = candidate;
            }
            return best;
        }

        void Check(string label, bool condition)
        {
            if (condition)
            {
                passes++;
                Line("[ĐẠT]  " + label);
            }
            else
            {
                failures++;
                Line("[HỎNG] " + label);
            }
        }

        void Fail(string label)
        {
            failures++;
            Line("[HỎNG] " + label);
        }

        void Line(string text)
        {
            log.AppendLine(text);
            Flush();
        }

        void Flush()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
                File.WriteAllText(ReportPath, log.ToString(), Encoding.UTF8);
            }
            catch (Exception)
            {
                // Ghi báo cáo lỗi không được làm hỏng bài chạy thử.
            }
        }

        void Finish()
        {
            if (finished) return;
            finished = true;
            ScavengerInput.ClearOverrides();
            Line($"=== TỔNG KẾT: {passes} đạt / {failures} hỏng ===");
            Debug.Log(log.ToString());
            UnityEditor.SessionState.SetBool("ScavengerPlayTest.Running", false);
            UnityEditor.EditorApplication.isPlaying = false;
        }
    }
}
#endif
