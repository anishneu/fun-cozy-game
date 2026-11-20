#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.IO;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Characters
{
    /// <summary>
    /// Dev tool: renders characters walking in every direction plus sitting/sleeping, at several
    /// moments of the stride, into PNG files (for reviewing the art in batch mode).
    /// Started by CozyGame.EditorTools.CharacterGalleryTool with "-cozyGallery &lt;folder&gt;".
    /// </summary>
    public sealed class CharacterGallery : MonoBehaviour
    {
        string _folder;
        readonly List<(Transform t, Vector3 dir, CharacterAnimator anim)> _walkers = new();

        public static void Start(string folder)
        {
            var go = new GameObject("CharacterGallery");
            var g = go.AddComponent<CharacterGallery>();
            g._folder = folder;
        }

        IEnumerator Start()
        {
            var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 1.45f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.86f, 0.68f, 0.64f);
            cam.transparencySortMode = TransparencySortMode.CustomAxis;
            cam.transparencySortAxis = Vector3.forward;
            var rot = Quaternion.Euler(22f, 0, 0);
            cam.transform.SetPositionAndRotation(new Vector3(0, 1.0f, 0.5f) - rot * Vector3.forward * 20f, rot);
            CozyLook.Apply(cam, LookPreset.LofiRoom, transform);

            var floor = new GameObject("Floor").AddComponent<SpriteRenderer>();
            floor.sprite = SpriteKit.Square;
            floor.color = new Color(0.56f, 0.38f, 0.32f);
            floor.sortingOrder = -200;
            floor.transform.rotation = Quaternion.Euler(90, 0, 0);
            floor.transform.localScale = new Vector3(20, 10, 1);

            var look = new CharacterAppearance();
            var names = new[] { "right", "left", "toward", "away", "sit", "sitside", "sleep" };
            var dirs = new[] { Vector3.right, Vector3.left, Vector3.back, Vector3.forward, Vector3.back, Vector3.right, Vector3.back };
            for (int i = 0; i < names.Length; i++)
            {
                var root = new GameObject(names[i]).transform;
                root.position = new Vector3(-3.6f + i * 1.2f, 0, 0);
                root.rotation = Quaternion.LookRotation(dirs[i]);
                var v = CharacterVisual.Create(root, look);
                var a = v.gameObject.AddComponent<CharacterAnimator>();
                a.Visual = v;
                if (i == 4 || i == 5) { a.Pose = CharacterPose.Sit; a.SeatHeight = 0.6f; }
                else if (i == 6) { a.Pose = CharacterPose.Sleep; a.SeatHeight = 0.3f; }
                else a.Speed = 2.2f;
                _walkers.Add((root, dirs[i], a));
            }

            yield return new WaitForSecondsRealtime(0.5f);
            for (int frame = 0; frame < 4; frame++)
            {
                yield return new WaitForSecondsRealtime(0.11f);
                Capture(cam, $"walk_{frame}");
            }
            // Close-ups (profile walk, front walk, sitting) to check faces and joints.
            var camPos = cam.transform.position;
            float camSize = cam.orthographicSize;
            foreach (int idx in new[] { 0, 2, 4, 5 })
            {
                var target = _walkers[idx].t.position + Vector3.up * (idx >= 4 ? 1.0f : 0.85f);
                cam.orthographicSize = 0.62f;
                cam.transform.position = target - cam.transform.forward * 20f;
                Capture(cam, "closeup_" + _walkers[idx].t.name, 1000, 700);
            }
            cam.orthographicSize = camSize;
            cam.transform.position = camPos;
            // Lineup: every style family side by side, facing the camera.
            foreach (var w in _walkers) Destroy(w.t.gameObject);
            var looks = new List<CharacterAppearance>();
            var rng = new System.Random(3);
            string[] tops = { "Jacket", "Onesie", "Sweater", "Hoodie", "Cardigan", "Tee" };
            string[] bottoms = { "Cargo", "Jeans", "Skirt", "Shorts" };
            string[] eyes = { "Round", "Almond", "Sleepy" };
            string[] mouths = { "Smile", "Grin", "Calm" };
            string[] extras = { "None", "Freckles", "Glasses" };
            var hairs = new[] { "hair_short", "hair_bob", "hair_wavy", "hair_ponytail", "hair_curly", "hair_sidepart", "hair_spiky", "hair_bun" };
            for (int i = 0; i < hairs.Length; i++)
            {
                var l = CharacterOptions.Instance.Randomize(rng);
                l.hairId = hairs[i];
                l.topStyle = tops[i % tops.Length];
                l.bottomStyle = bottoms[i % bottoms.Length];
                l.eyeStyle = eyes[i % eyes.Length];
                l.mouthStyle = mouths[(i + 1) % mouths.Length];
                l.faceExtra = extras[i % extras.Length];
                looks.Add(l);
            }
            for (int i = 0; i < looks.Count; i++)
            {
                var root = new GameObject("lineup" + i).transform;
                root.position = new Vector3(-3.4f + i * 0.97f, 0, 0);
                root.rotation = Quaternion.LookRotation(Vector3.back);
                var v = CharacterVisual.Create(root, looks[i]);
                v.gameObject.AddComponent<CharacterAnimator>().Visual = v;
                if (i == 3) v.AddHeadLayer(CharacterArt.Headband(PaperView.Front, new Color(0.22f, 0.24f, 0.36f)), CharacterArt.Headband(PaperView.Side, new Color(0.22f, 0.24f, 0.36f)), CharacterArt.Headband(PaperView.Back, new Color(0.22f, 0.24f, 0.36f)), 69);
                if (i == 5) v.AddHeadLayer(CharacterArt.Kabuto(PaperView.Front, new Color(0.78f, 0.26f, 0.24f), new Color(0.98f, 0.8f, 0.36f)), CharacterArt.Kabuto(PaperView.Side, new Color(0.78f, 0.26f, 0.24f), new Color(0.98f, 0.8f, 0.36f)), CharacterArt.Kabuto(PaperView.Back, new Color(0.78f, 0.26f, 0.24f), new Color(0.98f, 0.8f, 0.36f)), 69);
            }
            yield return new WaitForSecondsRealtime(0.4f);
            Capture(cam, "lineup");
            Capture(cam, "lineup_small", 800, 280);
            Debug.Log("[Gallery] done");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }

        void Capture(Camera cam, string name, int W = 1600, int H = 560)
        {
            cam.aspect = (float)W / H;
            var rt = new RenderTexture(W, H, 24);
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            Directory.CreateDirectory(_folder);
            File.WriteAllBytes(Path.Combine(_folder, name + ".png"), tex.EncodeToPNG());
            rt.Release();
        }
    }
}
#endif
