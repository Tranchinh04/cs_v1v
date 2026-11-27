#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using FightingGame3D.Combat;
using FightingGame3D.Core;
using FightingGame3D.Data;
using FightingGame3D.Fighter;

namespace FightingGame3D.EditorTools
{
    /// <summary>
    /// Bộ công cụ 1-Click trong menu "Tools/Fighting Game 3D/" giúp Solo Dev:
    /// 1. Tạo sẵn BaseFighter Animator Controller đầy đủ 10 State chuẩn.
    /// 2. Tạo sẵn 4 Nhân Vật Mẫu (12 MoveDataSO đã cân bằng Frame Data & Cooldown) + 4 AnimatorOverrideController.
    /// 3. Dựng nhanh 1 Scene Greybox 1v1 hoàn chỉnh, bấm Play là đánh được ngay!
    /// </summary>
    public static class FightingGameSetupWizard
    {
        private const string BaseAnimPath = "Assets/_Project/Art/Animations";
        private const string BaseControllerAssetPath = BaseAnimPath + "/BaseFighter.controller";
        private const string MovesFolder = "Assets/_Project/Data/Moves";
        private const string CharactersFolder = "Assets/_Project/Data/Characters";

        [MenuItem("Tools/Fighting Game 3D/1. Tạo BaseFighter Animator Controller")]
        public static AnimatorController CreateBaseAnimatorController()
        {
            EnsureFolderExists(BaseAnimPath);

            AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(BaseControllerAssetPath);
            if (existing != null)
            {
                Debug.Log($"[FightingGame3D] Đã có sẵn {BaseControllerAssetPath}");
                return existing;
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(BaseControllerAssetPath);
            controller.AddParameter("MoveDir", AnimatorControllerParameterType.Float);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            string[] states =
            {
                "Idle", "Move", "Jump", "Block", "Hit",
                "Knockdown", "KO", "Skill1", "Skill2", "Skill3"
            };

            for (int i = 0; i < states.Length; i++)
            {
                AnimatorState st = sm.AddState(states[i], new Vector3(260 * (i % 4), 70 * (i / 4), 0));
                if (states[i] == "Idle")
                {
                    sm.defaultState = st;
                }
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log($"[FightingGame3D] Đã tạo thành công {BaseControllerAssetPath} với 10 State chuẩn!");
            return controller;
        }

        [MenuItem("Tools/Fighting Game 3D/2. Tạo 4 Nhân Vật Mẫu (12 MoveDataSO)")]
        public static void CreateSampleRoster()
        {
            AnimatorController baseController = CreateBaseAnimatorController();
            EnsureFolderExists(MovesFolder);
            EnsureFolderExists(CharactersFolder);

            // 1. Chiến Binh (Balanced / All-rounder)
            CreateCharacterBundle(
                filePrefix: "Warrior",
                displayName: "Chiến Binh",
                description: "Cân bằng công thủ, dễ combo nối Chiêu 1 sang Chiêu 2 & 3.",
                maxHealth: 100, forwardSpeed: 6.2f, backSpeed: 4.6f, jumpForce: 13.5f,
                baseController: baseController,
                s1: CreateMove("Warrior_S1_Jab", "Đấm Nhanh", MoveSlot.Skill1_Light, "Skill1",
                    startup: 6, active: 4, recovery: 10, dmg: 8, chip: 1, breaksGuard: false, knockdown: false,
                    hitstun: 16, blockstun: 10, hitstop: 4, kbHit: new Vector2(3.5f, 0f), kbBlock: new Vector2(2f, 0f),
                    lunge: 2.5f, cooldown: 0f, canCancel: true, hbOffset: new Vector3(0.95f, 1.15f, 0f), hbSize: new Vector3(1.05f, 0.7f, 0.8f)),
                s2: CreateMove("Warrior_S2_SpinKick", "Đá Xoay Phá Đỡ", MoveSlot.Skill2_Heavy, "Skill2",
                    startup: 14, active: 5, recovery: 16, dmg: 18, chip: 4, breaksGuard: true, knockdown: false,
                    hitstun: 22, blockstun: 14, hitstop: 8, kbHit: new Vector2(6.5f, 2.5f), kbBlock: new Vector2(4f, 0f),
                    lunge: 4f, cooldown: 0f, canCancel: false, hbOffset: new Vector3(1.1f, 1.1f, 0f), hbSize: new Vector3(1.3f, 0.85f, 0.8f)),
                s3: CreateMove("Warrior_S3_FlameFist", "Hỏa Quyền Lao Tới", MoveSlot.Skill3_Special, "Skill3",
                    startup: 11, active: 6, recovery: 18, dmg: 28, chip: 6, breaksGuard: false, knockdown: true,
                    hitstun: 26, blockstun: 16, hitstop: 12, kbHit: new Vector2(9f, 5f), kbBlock: new Vector2(5f, 0f),
                    lunge: 11f, cooldown: 6.0f, canCancel: false, hbOffset: new Vector3(1.15f, 1.2f, 0f), hbSize: new Vector3(1.4f, 1.0f, 0.9f))
            );

            // 2. Kiếm Sĩ (Tầm đánh xa / Spacing)
            CreateCharacterBundle(
                filePrefix: "Blademaster",
                displayName: "Kiếm Sĩ",
                description: "Tầm chém xa, khống chế khoảng cách tốt bằng kiếm khí.",
                maxHealth: 95, forwardSpeed: 5.8f, backSpeed: 4.8f, jumpForce: 13.0f,
                baseController: baseController,
                s1: CreateMove("Blade_S1_Slash", "Chém Ngang", MoveSlot.Skill1_Light, "Skill1",
                    startup: 7, active: 4, recovery: 11, dmg: 9, chip: 2, breaksGuard: false, knockdown: false,
                    hitstun: 16, blockstun: 11, hitstop: 5, kbHit: new Vector2(4.2f, 0f), kbBlock: new Vector2(2.6f, 0f),
                    lunge: 2f, cooldown: 0f, canCancel: true, hbOffset: new Vector3(1.35f, 1.1f, 0f), hbSize: new Vector3(1.6f, 0.7f, 0.8f)),
                s2: CreateMove("Blade_S2_Overhead", "Bổ Kiếm Phá Giáp", MoveSlot.Skill2_Heavy, "Skill2",
                    startup: 16, active: 5, recovery: 18, dmg: 20, chip: 5, breaksGuard: true, knockdown: false,
                    hitstun: 22, blockstun: 14, hitstop: 9, kbHit: new Vector2(6f, 1.5f), kbBlock: new Vector2(4f, 0f),
                    lunge: 3.5f, cooldown: 0f, canCancel: false, hbOffset: new Vector3(1.4f, 1.25f, 0f), hbSize: new Vector3(1.7f, 1.15f, 0.8f)),
                s3: CreateMove("Blade_S3_SwordWave", "Kiếm Khí Xuyên Không", MoveSlot.Skill3_Special, "Skill3",
                    startup: 13, active: 6, recovery: 18, dmg: 24, chip: 5, breaksGuard: false, knockdown: true,
                    hitstun: 24, blockstun: 15, hitstop: 10, kbHit: new Vector2(8f, 3.5f), kbBlock: new Vector2(4.5f, 0f),
                    lunge: 1f, cooldown: 5.5f, canCancel: false, hbOffset: new Vector3(1.7f, 1.1f, 0f), hbSize: new Vector3(2.2f, 1.0f, 0.9f))
            );

            // 3. Sát Thủ (Tốc độ cao / Rushdown)
            CreateCharacterBundle(
                filePrefix: "Assassin",
                displayName: "Sát Thủ",
                description: "Cơ động cực cao, tốc độ ra đòn nhanh nhất nhưng máu mỏng.",
                maxHealth: 85, forwardSpeed: 7.4f, backSpeed: 5.5f, jumpForce: 14.5f,
                baseController: baseController,
                s1: CreateMove("Assassin_S1_QuickKick", "Liên Hoàn Cước", MoveSlot.Skill1_Light, "Skill1",
                    startup: 5, active: 3, recovery: 8, dmg: 7, chip: 1, breaksGuard: false, knockdown: false,
                    hitstun: 16, blockstun: 10, hitstop: 3, kbHit: new Vector2(2.8f, 0f), kbBlock: new Vector2(1.8f, 0f),
                    lunge: 4f, cooldown: 0f, canCancel: true, hbOffset: new Vector3(0.9f, 1.0f, 0f), hbSize: new Vector3(1.0f, 0.7f, 0.8f)),
                s2: CreateMove("Assassin_S2_RisingKick", "Đá Móc Hất Tung", MoveSlot.Skill2_Heavy, "Skill2",
                    startup: 12, active: 5, recovery: 15, dmg: 16, chip: 3, breaksGuard: true, knockdown: false,
                    hitstun: 22, blockstun: 13, hitstop: 7, kbHit: new Vector2(4.5f, 5.5f), kbBlock: new Vector2(3f, 0f),
                    lunge: 5f, cooldown: 0f, canCancel: false, hbOffset: new Vector3(1.0f, 1.2f, 0f), hbSize: new Vector3(1.15f, 1.1f, 0.8f)),
                s3: CreateMove("Assassin_S3_ShadowStrike", "Ảnh Sát Xuyên Phá", MoveSlot.Skill3_Special, "Skill3",
                    startup: 9, active: 6, recovery: 17, dmg: 26, chip: 5, breaksGuard: false, knockdown: true,
                    hitstun: 26, blockstun: 14, hitstop: 11, kbHit: new Vector2(8.5f, 4f), kbBlock: new Vector2(4f, 0f),
                    lunge: 14f, cooldown: 5.0f, canCancel: false, hbOffset: new Vector3(1.1f, 1.1f, 0f), hbSize: new Vector3(1.3f, 0.9f, 0.9f))
            );

            // 4. Khổng Lồ (Máu trâu / Sát thương khủng)
            CreateCharacterBundle(
                filePrefix: "Titan",
                displayName: "Khổng Lồ",
                description: "Máu cao nhất, đòn đánh nặng tay và phá đỡ cực mạnh, di chuyển chậm.",
                maxHealth: 125, forwardSpeed: 4.8f, backSpeed: 3.6f, jumpForce: 11.8f,
                baseController: baseController,
                s1: CreateMove("Titan_S1_HeavyPalm", "Chưởng Đẩy Lùi", MoveSlot.Skill1_Light, "Skill1",
                    startup: 8, active: 5, recovery: 12, dmg: 11, chip: 2, breaksGuard: false, knockdown: false,
                    hitstun: 18, blockstun: 12, hitstop: 6, kbHit: new Vector2(5.5f, 0f), kbBlock: new Vector2(3.5f, 0f),
                    lunge: 2f, cooldown: 0f, canCancel: true, hbOffset: new Vector3(1.1f, 1.2f, 0f), hbSize: new Vector3(1.25f, 0.9f, 0.9f)),
                s2: CreateMove("Titan_S2_GroundSlam", "Đập Đất Chấn Động", MoveSlot.Skill2_Heavy, "Skill2",
                    startup: 18, active: 6, recovery: 20, dmg: 24, chip: 6, breaksGuard: true, knockdown: true,
                    hitstun: 26, blockstun: 16, hitstop: 11, kbHit: new Vector2(7.5f, 4f), kbBlock: new Vector2(5f, 0f),
                    lunge: 3f, cooldown: 0f, canCancel: false, hbOffset: new Vector3(1.2f, 0.7f, 0f), hbSize: new Vector3(1.9f, 1.1f, 1.0f)),
                s3: CreateMove("Titan_S3_Crusher", "Động Đất Hủy Diệt", MoveSlot.Skill3_Special, "Skill3",
                    startup: 15, active: 7, recovery: 22, dmg: 35, chip: 8, breaksGuard: true, knockdown: true,
                    hitstun: 30, blockstun: 18, hitstop: 14, kbHit: new Vector2(10.5f, 6.5f), kbBlock: new Vector2(6f, 0f),
                    lunge: 8f, cooldown: 7.5f, canCancel: false, hbOffset: new Vector3(1.3f, 1.1f, 0f), hbSize: new Vector3(1.8f, 1.2f, 1.0f))
            );

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[FightingGame3D] Đã tạo xong 4 Nhân Vật Mẫu + 12 MoveDataSO + 4 AnimatorOverrideController trong Assets/_Project/Data/!");
        }

        [MenuItem("Tools/Fighting Game 3D/3. Dựng Nhanh Scene Greybox 1v1 (Chơi Ngay)")]
        public static void BuildGreyboxBattleScene()
        {
            // 1. Chỉnh Fixed Timestep = 60Hz chuẩn game đối kháng
            Time.fixedDeltaTime = 1f / 60f;

            // 2. Tạo Layer Hurtbox nếu chưa có
            int hurtboxLayer = EnsureLayerExists("Hurtbox");

            // 3. Đảm bảo đã có dữ liệu 4 nhân vật mẫu
            CharacterDataSO warrior = AssetDatabase.LoadAssetAtPath<CharacterDataSO>($"{CharactersFolder}/Char_Warrior.asset");
            CharacterDataSO blade = AssetDatabase.LoadAssetAtPath<CharacterDataSO>($"{CharactersFolder}/Char_Blademaster.asset");
            if (warrior == null || blade == null)
            {
                CreateSampleRoster();
                warrior = AssetDatabase.LoadAssetAtPath<CharacterDataSO>($"{CharactersFolder}/Char_Warrior.asset");
                blade = AssetDatabase.LoadAssetAtPath<CharacterDataSO>($"{CharactersFolder}/Char_Blademaster.asset");
            }

            // 4. Tạo Sàn đấu 3D
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Stage_Floor";
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(20f, 1f, 6f);

            // 5. Tạo Spawn Points
            GameObject p1Spawn = new GameObject("Spawn_P1");
            p1Spawn.transform.position = new Vector3(-3f, 0f, 0f);
            GameObject p2Spawn = new GameObject("Spawn_P2");
            p2Spawn.transform.position = new Vector3(3f, 0f, 0f);

            // 6. Tạo Player 1 & Player 2 (Greybox Capsule)
            FighterController p1 = CreateGreyboxFighter("Player1", p1Spawn.transform.position, PlayerSlot.Player1, warrior, new Color(0.2f, 0.55f, 1f), hurtboxLayer);
            FighterController p2 = CreateGreyboxFighter("Player2", p2Spawn.transform.position, PlayerSlot.Player2, blade, new Color(1f, 0.3f, 0.25f), hurtboxLayer);

            // 7. Tạo GameManagers (Hitstop + MatchManager)
            GameObject managers = new GameObject("GameManagers");
            managers.AddComponent<HitstopManager>();
            MatchManager mm = managers.AddComponent<MatchManager>();

            SerializedObject mmSo = new SerializedObject(mm);
            mmSo.FindProperty("player1").objectReferenceValue = p1;
            mmSo.FindProperty("player2").objectReferenceValue = p2;
            mmSo.FindProperty("p1SpawnPoint").objectReferenceValue = p1Spawn.transform;
            mmSo.FindProperty("p2SpawnPoint").objectReferenceValue = p2Spawn.transform;
            mmSo.ApplyModifiedPropertiesWithoutUndo();

            // 8. Gắn Camera25DFollow lên Main Camera
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            Camera25DFollow follow = cam.GetComponent<Camera25DFollow>() ?? cam.gameObject.AddComponent<Camera25DFollow>();
            SerializedObject camSo = new SerializedObject(follow);
            camSo.FindProperty("target1").objectReferenceValue = p1.transform;
            camSo.FindProperty("target2").objectReferenceValue = p2.transform;
            camSo.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log("[FightingGame3D] Dựng xong Scene Greybox 1v1! Bấm PLAY ngay (P1: WASD+FGH | P2: Arrows+JKL). Bật Gizmos trong Scene View để thấy Hitbox đỏ!");
        }

        private static FighterController CreateGreyboxFighter(
            string name, Vector3 pos, PlayerSlot slot, CharacterDataSO charData, Color bodyColor, int hurtboxLayer)
        {
            GameObject root = new GameObject(name);
            root.transform.position = pos;

            FighterInput input = root.AddComponent<FighterInput>();
            SerializedObject inputSo = new SerializedObject(input);
            inputSo.FindProperty("playerSlot").enumValueIndex = (int)slot;
            inputSo.ApplyModifiedPropertiesWithoutUndo();

            FighterController fighter = root.AddComponent<FighterController>();
            AudioSource audio = root.AddComponent<AudioSource>();

            // Visual placeholder (Capsule + khối mũi chỉ hướng mặt)
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Greybox_Body";
            body.transform.SetParent(visual.transform, false);
            body.transform.localPosition = new Vector3(0f, 1f, 0f);
            Object.DestroyImmediate(body.GetComponent<Collider>());

            GameObject visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visor.name = "Facing_Visor";
            visor.transform.SetParent(body.transform, false);
            visor.transform.localPosition = new Vector3(0f, 0.45f, 0.42f);
            visor.transform.localScale = new Vector3(0.55f, 0.22f, 0.35f);
            Object.DestroyImmediate(visor.GetComponent<Collider>());

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(litShader) { color = bodyColor };
            body.GetComponent<Renderer>().sharedMaterial = mat;

            // Hurtbox collider
            GameObject hurtboxGo = new GameObject("Hurtbox");
            hurtboxGo.layer = hurtboxLayer;
            hurtboxGo.transform.SetParent(root.transform, false);
            BoxCollider box = hurtboxGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 1f, 0f);
            box.size = new Vector3(0.95f, 1.9f, 0.95f);
            Hurtbox hb = hurtboxGo.AddComponent<Hurtbox>();
            hb.SetOwner(fighter);

            // Gán tham chiếu cho FighterController
            SerializedObject fSo = new SerializedObject(fighter);
            fSo.FindProperty("characterData").objectReferenceValue = charData;
            fSo.FindProperty("visualRoot").objectReferenceValue = visual.transform;
            fSo.FindProperty("audioSource").objectReferenceValue = audio;
            fSo.FindProperty("hurtboxLayer").intValue = 1 << hurtboxLayer;
            fSo.ApplyModifiedPropertiesWithoutUndo();

            return fighter;
        }

        private static MoveDataSO CreateMove(
            string fileName, string moveName, MoveSlot slot, string animState,
            int startup, int active, int recovery, int dmg, int chip, bool breaksGuard, bool knockdown,
            int hitstun, int blockstun, int hitstop, Vector2 kbHit, Vector2 kbBlock,
            float lunge, float cooldown, bool canCancel, Vector3 hbOffset, Vector3 hbSize)
        {
            string path = $"{MovesFolder}/{fileName}.asset";
            MoveDataSO asset = AssetDatabase.LoadAssetAtPath<MoveDataSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<MoveDataSO>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.moveName = moveName;
            asset.slot = slot;
            asset.animatorStateName = animState;
            asset.startupFrames = startup;
            asset.activeFrames = active;
            asset.recoveryFrames = recovery;
            asset.damage = dmg;
            asset.chipDamage = chip;
            asset.breaksGuard = breaksGuard;
            asset.causesKnockdown = knockdown;
            asset.hitstunFrames = hitstun;
            asset.blockstunFrames = blockstun;
            asset.hitstopFrames = hitstop;
            asset.knockbackOnHit = kbHit;
            asset.knockbackOnBlock = kbBlock;
            asset.forwardLungeSpeed = lunge;
            asset.cooldownSeconds = cooldown;
            asset.canCancelOnHit = canCancel;
            asset.hitboxOffset = hbOffset;
            asset.hitboxSize = hbSize;

            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void CreateCharacterBundle(
            string filePrefix, string displayName, string description,
            int maxHealth, float forwardSpeed, float backSpeed, float jumpForce,
            AnimatorController baseController,
            MoveDataSO s1, MoveDataSO s2, MoveDataSO s3)
        {
            string overridePath = $"{BaseAnimPath}/AOC_{filePrefix}.overrideController";
            AnimatorOverrideController aoc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(overridePath);
            if (aoc == null)
            {
                aoc = new AnimatorOverrideController(baseController);
                AssetDatabase.CreateAsset(aoc, overridePath);
            }
            EditorUtility.SetDirty(aoc);

            string charPath = $"{CharactersFolder}/Char_{filePrefix}.asset";
            CharacterDataSO charData = AssetDatabase.LoadAssetAtPath<CharacterDataSO>(charPath);
            if (charData == null)
            {
                charData = ScriptableObject.CreateInstance<CharacterDataSO>();
                AssetDatabase.CreateAsset(charData, charPath);
            }

            charData.characterName = displayName;
            charData.description = description;
            charData.maxHealth = maxHealth;
            charData.forwardWalkSpeed = forwardSpeed;
            charData.backWalkSpeed = backSpeed;
            charData.jumpForce = jumpForce;
            charData.animatorOverride = aoc;
            charData.skill1Light = s1;
            charData.skill2Heavy = s2;
            charData.skill3Special = s3;

            EditorUtility.SetDirty(charData);
        }

        private static void EnsureFolderExists(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath)) return;
            string fullPath = Path.Combine(Application.dataPath, assetFolderPath.Substring("Assets/".Length));
            Directory.CreateDirectory(fullPath);
            AssetDatabase.Refresh();
        }

        private static int EnsureLayerExists(string layerName)
        {
            int existing = LayerMask.NameToLayer(layerName);
            if (existing != -1) return existing;

            SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty sp = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(sp.stringValue))
                {
                    sp.stringValue = layerName;
                    tagManager.ApplyModifiedProperties();
                    return i;
                }
            }
            return 0;
        }
    }
}
#endif
