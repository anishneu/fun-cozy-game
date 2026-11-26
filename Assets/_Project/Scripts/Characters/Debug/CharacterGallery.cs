#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.IO;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Characters
{
    /// <summary>
    /// Dev tool: renders the illustrated people (and gear) into PNG files for
    /// reviewing the art in batch mode: walking in every direction across the stride, the seated,
    /// sipping and napping poses, the gestures and mini-game moves, and a lineup of style variety.
    /// Started by CozyGame.EditorTools.CharacterGalleryTool with "-cozyGallery &lt;folder&gt;".
    /// </summary>
    public sealed class CharacterGallery : MonoBehaviour
    {
        string _folder;
        readonly List<Transform> _roots = new();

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
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.84f, 0.9f, 0.86f);
            cam.transparencySortMode = TransparencySortMode.CustomAxis;
            cam.transparencySortAxis = Vector3.forward;
            var rot = Quaternion.Euler(22f, 0, 0);
            cam.transform.rotation = rot;

            var look = new CharacterAppearance();
            // Row 1: walking / running in every direction, idle, then seated / lying poses.
            var row1 = new[] { "right", "left", "toward", "away", "idle", "sit", "sitside", "sip", "sipside", "nap" };
            var dirs = new[] { Vector3.right, Vector3.left, Vector3.back, Vector3.forward, Vector3.back, Vector3.back, Vector3.right, Vector3.back, Vector3.right, Vector3.back };
            for (int i = 0; i < row1.Length; i++)
            {
                var a = Spawn(row1[i], look, new Vector3(-4.5f + i * 0.9f + (i == 9 ? 0.3f : 0f), 0, 0), dirs[i]);
                switch (row1[i])
                {
                    case "idle": a.Talk(999f); break;
                    case "sit": case "sitside": a.Pose = CharacterPose.Sit; a.SeatHeight = 0.3f; break;
                    case "sip": case "sipside": a.Pose = CharacterPose.Drink; a.SeatHeight = 0.3f; break;
                    case "nap": a.Pose = CharacterPose.Sleep; a.SeatHeight = 0.3f; break;
                    default: a.Speed = row1[i] == "left" ? 4f : 2.2f; break;
                }
            }
            yield return new WaitForSecondsRealtime(0.5f);
            for (int f = 0; f < 4; f++)
            {
                yield return new WaitForSecondsRealtime(0.09f);
                Capture(cam, new Vector3(0, 0.75f, 0), 4, $"poses_{f}", 1600, 400);
            }
            // Sip cycle, all stages.
            for (int f = 0; f < 6; f++)
            {
                Capture(cam, new Vector3(2.25f, 0.8f, 0), 8, $"sip_{f}", 960, 520);
                yield return new WaitForSecondsRealtime(0.7f);
            }
            Clear();

            // Row 2: gestures and mini-game moves.
            var row2 = new[] { (CharacterPose.Wave, Vector3.back), (CharacterPose.Cheer, Vector3.back), (CharacterPose.Dance, Vector3.back), (CharacterPose.Attack, Vector3.right),
                (CharacterPose.Throw, Vector3.right), (CharacterPose.Block, Vector3.right), (CharacterPose.Stunned, Vector3.back), (CharacterPose.Carry, Vector3.back), (CharacterPose.Drive, Vector3.right), (CharacterPose.Down, Vector3.back) };
            var anims = new List<CharacterAnimator>();
            for (int i = 0; i < row2.Length; i++)
            {
                var a = Spawn(row2[i].Item1.ToString(), look, new Vector3(-4.5f + i * 0.9f, 0, 0), row2[i].Item2);
                a.Pose = row2[i].Item1;
                a.SeatHeight = row2[i].Item1 == CharacterPose.Drive ? 0.25f : 0.05f;
                if (i == 3) { a.Visual.AddHeadLayer(Gear.Kabuto(PaperView.Front, Red, Gold), Gear.Kabuto(PaperView.Side, Red, Gold), Gear.Kabuto(PaperView.Back, Red, Gold), 60); Sword(a.Visual, true); }
                if (i == 4 || i == 5) { a.Visual.AddHeadLayer(Gear.Headband(PaperView.Front, Navy), Gear.Headband(PaperView.Side, Navy), Gear.Headband(PaperView.Back, Navy), 60); Sword(a.Visual, false); }
                anims.Add(a);
            }
            for (int f = 0; f < 3; f++)
            {
                foreach (var a in anims) if (a.Pose is CharacterPose.Attack or CharacterPose.Throw) a.PlayOneShot(a.Pose, 1f);
                yield return new WaitForSecondsRealtime(0.1f + f * 0.33f);
                Capture(cam, new Vector3(0, 0.75f, 0), 4, $"moves_{f}", 1600, 400);
            }
            Clear();

            // Walk cycle strips (every frame), three-quarter and front.
            var female = look.Clone(); female.gender = "Female";
            foreach (var (who, gtag) in new[] { (look, ""), (female, "f_") })
            foreach (var (dir, tag) in new[] { (Vector3.right, "side"), (Vector3.back, "front"), (Vector3.forward, "back") })
            {
                var strip = new List<CharacterVisual>();
                for (int i = 0; i < 8; i++)
                {
                    var root = new GameObject("walk" + i).transform;
                    root.position = new Vector3(-3.5f + i * 0.9f, 0, 0);
                    root.rotation = Quaternion.LookRotation(dir);
                    _roots.Add(root);
                    strip.Add(CharacterVisual.Create(root, who));
                }
                yield return null;
                for (int i = 0; i < 8; i++) { var fr = strip[i].People.Get("walk").For(strip[i].View); strip[i].Show(fr[i % fr.Length], false, false); }
                yield return null;
                Capture(cam, new Vector3(-0.35f, 0.7f, 0), 4, "walk_" + gtag + tag, 1600, 400);
                Clear();
            }

            // Lineup: style variety facing the camera, plus every view of one look.
            var rng = new System.Random(3);
            for (int i = 0; i < 8; i++)
            {
                var l = CharacterOptions.Instance.Randomize(rng);
                l.gender = i is 0 or 4 or 6 ? "Male" : "Female";
                Spawn("lineup" + i, l, new Vector3(-3.5f + i * 0.85f, 0, 0), Vector3.back);
            }
            yield return new WaitForSecondsRealtime(0.3f);
            Capture(cam, new Vector3(-0.5f, 0.75f, 0), 4, "lineup", 1600, 400);
            Capture(cam, new Vector3(-0.5f, 0.75f, 0), 2, "lineup_small", 800, 200);
            Clear();

            // Male / female pairs: the same look switched with the creator's gender toggle.
            for (int i = 0; i < 4; i++)
            {
                var l = CharacterOptions.Instance.Randomize(new System.Random(40 + i));
                CharacterOptions.Instance.SetGender(l, Gender.Male);
                var f = l.Clone();
                CharacterOptions.Instance.SetGender(f, Gender.Female);
                Spawn("m" + i, l, new Vector3(-3.2f + i * 1.9f, 0, 0), Vector3.back);
                Spawn("f" + i, f, new Vector3(-2.5f + i * 1.9f, 0, 0), i % 2 == 0 ? Vector3.back : Vector3.right);
            }
            yield return new WaitForSecondsRealtime(0.3f);
            Capture(cam, new Vector3(-0.2f, 0.75f, 0), 4, "gender", 1600, 400);
            Capture(cam, new Vector3(-2.85f, 0.75f, 0), 8, "gender_zoom", 800, 400);
            Clear();
            int k = 0;
            foreach (var hair in new[] { "a", "b", "c", "d", "e", "f", "g", "h" })
            {
                var l = CharacterOptions.Instance.Randomize(new System.Random(k + 11));
                foreach (var d in new[] { Vector3.back, Vector3.right, Vector3.forward })
                    Spawn(hair, l, new Vector3(-5.3f + (k % 4) * 2.6f + (d == Vector3.back ? 0 : d == Vector3.right ? 0.7f : 1.4f), 0, k < 4 ? 0 : -6f), d);
                k++;
            }
            yield return new WaitForSecondsRealtime(0.3f);
            Capture(cam, new Vector3(-1.3f, 0.75f, 0), 4, "hair_a", 1600, 400);
            Capture(cam, new Vector3(-1.3f, 0.75f, -6f), 4, "hair_b", 1600, 400);
            Debug.Log("[Gallery] done");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }

        static readonly Color Red = new(0.78f, 0.26f, 0.24f), Gold = new(0.98f, 0.8f, 0.36f), Navy = new(0.22f, 0.24f, 0.36f);

        static void Sword(CharacterVisual v, bool katana)
        {
            var blade = Gear.Blade(katana);
            v.AttachSprite(v.HandR, blade, Vector2.zero, blade.bounds.size, Color.white, 77);
        }

        CharacterAnimator Spawn(string name, CharacterAppearance look, Vector3 pos, Vector3 dir)
        {
            var root = new GameObject(name).transform;
            root.position = pos;
            root.rotation = Quaternion.LookRotation(dir);
            var v = CharacterVisual.Create(root, look);
            var a = v.gameObject.AddComponent<CharacterAnimator>();
            a.Visual = v;
            _roots.Add(root);
            return a;
        }

        void Clear()
        {
            foreach (var r in _roots) if (r != null) Destroy(r.gameObject);
            _roots.Clear();
        }

        /// <summary>Render at a whole-number magnification of the 40 px/m art so pixels stay square.</summary>
        void Capture(Camera cam, Vector3 focus, int scale, string name, int W, int H)
        {
            cam.orthographicSize = H * 0.5f / (40f * scale);
            cam.transform.position = focus - cam.transform.forward * 20f;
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
