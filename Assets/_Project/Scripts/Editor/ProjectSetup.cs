using System;
using System.Collections.Generic;
using System.IO;
using CozyGame.Characters;
using CozyGame.Core;
using CozyGame.Kart;
using CozyGame.Lobby;
using CozyGame.NinjaSamurai;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CozyGame.EditorTools
{
    /// <summary>
    /// One-click project setup. Safe to re-run: it never overwrites existing data assets, and it
    /// only rebuilds a scene that doesn't have its entry component yet.
    ///   - folders, the five scenes and Build Settings order
    ///   - each scene gets its entry object (creator / lobby / race / dojo)
    ///   - default ScriptableObject data under Resources/Data (edit these in the Inspector)
    ///   - shared materials under Resources/Materials
    /// </summary>
    public static class ProjectSetup
    {
        const string Root = "Assets/_Project";
        const string Res = Root + "/Resources";

        static readonly string[] Folders =
        {
            "Art/Characters", "Art/Environments", "Art/Materials", "Art/VFX", "Art/UI", "Audio",
            "Data/Friends", "Data/Skills", "Data/Items",
            "Resources/Data/Kart", "Resources/Data/NinjaSamurai", "Resources/Materials",
            "Prefabs", "Scenes", "Settings",
        };

        static readonly (SceneId id, Type entry)[] Entries =
        {
            (SceneId.CharacterCreator, typeof(CharacterCreatorScreen)),
            (SceneId.Lobby, typeof(LobbyDirector)),
            (SceneId.Kart, typeof(RaceManager)),
            (SceneId.NinjaSamurai, typeof(NinjaSamuraiMatch)),
        };

        [MenuItem("Cozy Central/Setup/Run Full Setup")]
        public static void RunFullSetup()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            foreach (var f in Folders) Directory.CreateDirectory(Path.Combine(Root, f));
            Directory.CreateDirectory("Assets/ThirdParty");
            AssetDatabase.Refresh();

            CreateMaterials();
            CreateDataAssets();
            MigrateFriends();
            AssetDatabase.SaveAssets();

            var buildScenes = new List<EditorBuildSettingsScene>();
            foreach (SceneId id in Enum.GetValues(typeof(SceneId)))
            {
                var path = ScenePath(id);
                if (!File.Exists(path)) CreateEmptyScene(id, path);
                buildScenes.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = buildScenes.ToArray();

            foreach (var (id, entry) in Entries) EnsureEntry(id, entry);

            EditorSceneManager.OpenScene(ScenePath(SceneId.Bootstrap));
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Full setup done. Open Bootstrap and press Play.");
        }

        [MenuItem("Cozy Central/Setup/Run Phase 0 Setup")]
        public static void RunPhase0() => RunFullSetup();

        static string ScenePath(SceneId id) => $"{Root}/Scenes/{id}.unity";

        static void CreateEmptyScene(SceneId id, string path)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (id == SceneId.Bootstrap)
            {
                var cam = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                new GameObject("BootstrapEntry", typeof(BootstrapEntry));
            }
            EditorSceneManager.SaveScene(scene, path);
        }

        static void EnsureEntry(SceneId id, Type entry)
        {
            var scene = EditorSceneManager.OpenScene(ScenePath(id), OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponent(entry) != null) return;

            // Scenes are built in code at runtime, so the file only needs the entry object.
            foreach (var root in scene.GetRootGameObjects()) UnityEngine.Object.DestroyImmediate(root);
            new GameObject(entry.Name, entry);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Setup] {id}: added {entry.Name}");
        }

        static void CreateMaterials()
        {
            Make($"{Res}/Materials/CozyOpaque.mat", () => MaterialKit.CreateBase("CozyOpaque"));
            Make($"{Res}/Materials/CozyGlass.mat", () => { var m = MaterialKit.CreateBase("CozyGlass"); MaterialKit.MakeTransparent(m); return m; });
            Make($"{Res}/Materials/CozyEmissive.mat", () => { var m = MaterialKit.CreateBase("CozyEmissive"); MaterialKit.MakeEmissive(m); return m; });
        }

        static void CreateDataAssets()
        {
            Make($"{Res}/Data/CharacterOptions.asset", CharacterOptions.CreateDefault);
            Make($"{Res}/Data/LobbyConfig.asset", ScriptableObject.CreateInstance<LobbyConfig>);

            if (!File.Exists($"{Res}/Data/FriendRoster.asset"))
            {
                var roster = ScriptableObject.CreateInstance<FriendRoster>();
                foreach (var f in FriendRoster.CreateDefaultFriends())
                    roster.friends.Add(Make($"{Root}/Data/Friends/{f.displayName}.asset", () => f));
                AssetDatabase.CreateAsset(roster, $"{Res}/Data/FriendRoster.asset");
            }

            Make($"{Res}/Data/Kart/RaceConfig.asset", ScriptableObject.CreateInstance<KartRaceConfig>);
            if (!File.Exists($"{Res}/Data/Kart/ItemSet.asset"))
            {
                var defaults = KartItemSet.CreateDefault();
                var set = ScriptableObject.CreateInstance<KartItemSet>();
                foreach (var item in defaults.items)
                    set.items.Add(Make($"{Root}/Data/Items/{item.displayName}.asset", () => item));
                AssetDatabase.CreateAsset(set, $"{Res}/Data/Kart/ItemSet.asset");
            }

            foreach (var team in new[] { Team.Ninja, Team.Samurai })
            {
                var path = $"{Res}/Data/NinjaSamurai/{team}Loadout.asset";
                if (File.Exists(path)) continue;
                var loadout = TeamLoadout.CreateDefault(team);
                for (int i = 0; i < loadout.skills.Count; i++)
                {
                    var skill = loadout.skills[i];
                    loadout.skills[i] = Make($"{Root}/Data/Skills/{team}_{skill.displayName.Replace(" ", "")}.asset", () => skill);
                }
                loadout.name = $"{team}Loadout";
                AssetDatabase.CreateAsset(loadout, path);
            }
        }

        /// <summary>True when friend assets were made before the current art style (they need new looks).</summary>
        public static bool NeedsFriendMigration()
        {
            var roster = AssetDatabase.LoadAssetAtPath<FriendRoster>($"{Res}/Data/FriendRoster.asset");
            return roster != null && roster.friends.Exists(f => f != null && f.styleVersion < FriendRoster.StyleVersion);
        }

        static void MigrateFriends()
        {
            var roster = AssetDatabase.LoadAssetAtPath<FriendRoster>($"{Res}/Data/FriendRoster.asset");
            if (roster == null) return;
            foreach (var f in roster.friends)
            {
                if (f == null || f.styleVersion >= FriendRoster.StyleVersion) continue;
                FriendRoster.ApplyStyle(f);
                f.styleVersion = FriendRoster.StyleVersion;
                EditorUtility.SetDirty(f);
                Debug.Log($"[Setup] Upgraded {f.displayName}'s look.");
            }
            AssetDatabase.SaveAssets();
        }

        static T Make<T>(string path, Func<T> create) where T : UnityEngine.Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var asset = create();
            asset.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        [MenuItem("Cozy Central/Debug/Open Save Folder")]
        static void OpenSaveFolder() =>
            EditorUtility.RevealInFinder(Path.Combine(Application.persistentDataPath, "saves"));
    }

    /// <summary>
    /// Automated play-through for command-line runs:
    ///   Unity.exe -batchmode -projectPath . -executeMethod CozyGame.EditorTools.SmokeTest.Run -cozySmoke -logFile smoke.log
    /// SmokeRunner (runtime) drives the scenes and exits with 0 (pass) or 1 (fail).
    /// </summary>
    public static class SmokeTest
    {
        public static void Run()
        {
            ProjectSetup.RunFullSetup();
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap.unity");
            EditorApplication.EnterPlaymode();
        }
    }
}
