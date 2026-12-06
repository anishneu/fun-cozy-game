#if UNITY_EDITOR || DEBUG
using System.Collections.Generic;
using System.IO;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Characters
{
    /// <summary>
    /// Dev tool: renders the rigged (code-drawn) fighters to PNGs without entering play mode: a
    /// turnaround of the four looks, the walk and run in each view, and every move from the side,
    /// back and front. Started by CozyGame.EditorTools.RigGalleryTool with "-cozyRigGallery &lt;folder&gt;".
    /// </summary>
    public static class RigGallery
    {
        static readonly Color Ninja = new(0.45f, 0.55f, 0.95f), Samurai = new(0.95f, 0.4f, 0.35f);
        const float CellW = 1.35f, CellH = 2.75f, PxPerM = 190f;

        public static void Render(string folder)
        {
            Directory.CreateDirectory(folder);
            var looks = new[]
            {
                Look(false, RigOutfit.Ninja, new Color(0.3f, 0.21f, 0.17f), new Color(0.93f, 0.76f, 0.64f), new Color(0.4f, 0.27f, 0.2f)),
                Look(true, RigOutfit.Ninja, new Color(0.42f, 0.3f, 0.24f), new Color(0.95f, 0.8f, 0.7f), new Color(0.45f, 0.3f, 0.22f)),
                Look(false, RigOutfit.Samurai, new Color(0.12f, 0.11f, 0.13f), new Color(0.78f, 0.58f, 0.44f), new Color(0.25f, 0.2f, 0.16f)),
                Look(true, RigOutfit.Samurai, new Color(0.85f, 0.7f, 0.42f), new Color(0.98f, 0.86f, 0.78f), new Color(0.3f, 0.55f, 0.75f)),
            };
            DumpParts(looks[0], Path.Combine(folder, "parts_ninjaM"));
            DumpParts(looks[3], Path.Combine(folder, "parts_samuraiF"));
            var cam = MakeCamera();
            // 1. turnaround: side (right), front, back, side (left) for each look
            var cells = new List<Cell>();
            for (int r = 0; r < looks.Length; r++)
            {
                cells.Add(new Cell(r, 0, looks[r], PaperView.Side, 1, RigClips.Idle(0.6f)));
                cells.Add(new Cell(r, 1, looks[r], PaperView.Front, 1, RigClips.Idle(0.6f)));
                cells.Add(new Cell(r, 2, looks[r], PaperView.Back, 1, RigClips.Idle(0.6f)));
                cells.Add(new Cell(r, 3, looks[r], PaperView.Side, -1, RigClips.Idle(0.6f)));
                cells.Add(new Cell(r, 4, looks[r], PaperView.Front, -1, RigClips.Walk(0.25f, 0f)));
                cells.Add(new Cell(r, 5, looks[r], PaperView.Side, 1, RigClips.Attack(0, 0.42f)));
            }
            Shoot(cam, cells, 6, looks.Length, Path.Combine(folder, "turnaround.png"));

            // 2. walk and run, eight frames, per view (male ninja, female samurai)
            foreach (var (li, tag) in new[] { (0, "ninjaM"), (3, "samuraiF"), (1, "ninjaF"), (2, "samuraiM") })
            {
                cells.Clear();
                int row = 0;
                foreach (var v in new[] { PaperView.Side, PaperView.Front, PaperView.Back })
                    foreach (float run in new[] { 0f, 1f })
                    {
                        for (int i = 0; i < 8; i++) cells.Add(new Cell(row, i, looks[li], v, 1, RigClips.Walk(i / 8f, run)));
                        row++;
                    }
                Shoot(cam, cells, 8, row, Path.Combine(folder, $"walk_{tag}.png"));
            }

            // 3. moves, sampled through each one-shot, per view
            float[] ts = { 0f, 0.12f, 0.22f, 0.32f, 0.42f, 0.55f, 0.7f, 0.9f };
            var moves = new (string name, System.Func<float, RigPose> clip)[]
            {
                ("cut", t => RigClips.Attack(0, t)), ("backcut", t => RigClips.Attack(1, t)), ("finisher", t => RigClips.Attack(2, t)),
                ("throw", RigClips.Throw), ("block", RigClips.Block), ("cheer", RigClips.Cheer),
                ("charge", t => RigClips.Charge(t, t * 0.6f)), ("stunned", t => RigClips.Stunned(t * 2f)), ("carry", t => RigClips.Carry(t, 0.5f)),
            };
            foreach (var (li, tag) in new[] { (0, "ninjaM"), (3, "samuraiF") })
                foreach (var v in new[] { PaperView.Side, PaperView.Back, PaperView.Front })
                {
                    cells.Clear();
                    for (int m = 0; m < moves.Length; m++)
                        for (int i = 0; i < ts.Length; i++) cells.Add(new Cell(m, i, looks[li], v, 1, moves[m].clip(ts[i])));
                    for (int i = 0; i < 2; i++) cells.Add(new Cell(moves.Length, i * 3, looks[li], v, i == 0 ? 1 : -1, RigClips.Down(), 2));
                    Shoot(cam, cells, ts.Length, moves.Length + 1, Path.Combine(folder, $"moves_{tag}_{v}.png"));
                }
            Object.DestroyImmediate(cam.gameObject);
        }

        // ---------------- painted fighters (CharacterVisual + bones) ----------------

        /// <summary>
        /// The painted fighters (male / female ninja, male samurai) in every view: the idle frame,
        /// then each boned move (guard, war cry, dazed, carry, charge, knocked out), and the male
        /// samurai's painted cuts and throw (his lacquered mask on every frame).
        /// </summary>
        public static void RenderPainted(string folder)
        {
            Directory.CreateDirectory(folder);
            RenderLineup(folder);
            RenderPortraits(folder);
            var cam = MakeCamera();
            cam.tag = "MainCamera";
            var looks = new[]
            {
                (Painted(false, "Ninja", new Color(0.88f, 0.72f, 0.4f), new Color(0.93f, 0.76f, 0.64f)), "ninjaM", false),
                (Painted(true, "Ninja", new Color(0.88f, 0.72f, 0.4f), new Color(0.95f, 0.8f, 0.7f)), "ninjaF", false),
                (Painted(false, "Ninja/Samurai", new Color(0.12f, 0.11f, 0.13f), new Color(0.78f, 0.58f, 0.44f)), "samuraiM", true),
            };
            WarmUp(cam, looks[0].Item1);
            foreach (var (look, tag, katana) in looks)
            {
                var cells = new List<PCell>();
                int row = 0;
                foreach (var v in new[] { PaperView.Side, PaperView.Front, PaperView.Back })
                {
                    cells.Add(new PCell(row, 0, v, null, default));
                    cells.Add(new PCell(row, 1, v, "block", PuppetClips.Block(v, 0.5f)));
                    cells.Add(new PCell(row, 2, v, "cheer", PuppetClips.Cheer(v, 0.5f, 0f)));
                    cells.Add(new PCell(row, 3, v, "stunned", PuppetClips.Stunned(v, 0.3f)));
                    cells.Add(new PCell(row, 4, v, "carry", PuppetClips.Carry(v, 0f)));
                    cells.Add(new PCell(row, 5, v, "charge", PuppetClips.Charge(v, 0.5f)));
                    cells.Add(new PCell(row, 6, v, "down", default, span: 2));
                    row++;
                }
                // painted moves (three-quarter view)
                string[] moves = { "attack1", "attack2", "attack3", "throw" };
                int col = 0;
                foreach (var m in moves)
                    for (int i = 0; i < 4; i++)
                    {
                        if (col == 8) { col = 0; row++; }
                        cells.Add(new PCell(row, col++, PaperView.Side, m, default, frame: i));
                    }
                row++;
                // the walks, every frame (three rows of eight each): straight toward the camera, diagonally
                // toward it, across, away
                foreach (var (wv, wd) in new[] { (PaperView.Front, WalkDir.Toward), (PaperView.Side, WalkDir.TowardSide), (PaperView.Side, WalkDir.Side), (PaperView.Back, WalkDir.Away) })
                    for (int half = 0; half < 3; half++)
                    {
                        for (int i = 0; i < 8; i++) cells.Add(new PCell(row, i, wv, "walk" + (int)wd, default, frame: half * 8 + i));
                        row++;
                    }
                ShootPainted(cam, look, katana, cells, 8, row, Path.Combine(folder, $"painted_{tag}.png"));
            }
            Object.DestroyImmediate(cam.gameObject);
        }

        /// <summary>The four dojo fighters side by side at one scale (male / female ninja, male samurai
        /// painted; female samurai rigged): idle in each view, walking, a cut and a throw.</summary>
        public static void RenderLineup(string folder)
        {
            Directory.CreateDirectory(folder);
            var cam = MakeCamera();
            cam.tag = "MainCamera";
            var hair = new Color(0.3f, 0.21f, 0.17f);
            var skin = new Color(0.93f, 0.76f, 0.64f);
            var painted = new[] { Painted(false, "Ninja", hair, skin), Painted(true, "Ninja", hair, skin), Painted(false, "Ninja/Samurai", hair, skin) };
            var rigLook = new RigLook { Female = true, Outfit = RigOutfit.Samurai, Hair = hair, Skin = skin, Eye = new Color(0.4f, 0.27f, 0.2f), Team = Samurai };
            int cw = Mathf.RoundToInt(CellW * PxPerM), ch = Mathf.RoundToInt(CellH * PxPerM);
            string[] rows = { "idle", "front", "back", "walk", "cut", "throw" };
            var tex = new Texture2D(4 * cw, rows.Length * ch, TextureFormat.RGB24, false);
            var bg = new Color[tex.width * tex.height];
            for (int i = 0; i < bg.Length; i++) bg[i] = cam.backgroundColor;
            tex.SetPixels(bg);
            cam.orthographicSize = ch * 0.5f / PxPerM;
            cam.transform.position = new Vector3(0f, CellH * 0.42f, -20f);
            cam.aspect = (float)cw / ch;
            var lineMat = new Material(Shader.Find("Sprites/Default")) { color = new Color(0.55f, 0.62f, 0.58f) };
            WarmUp(cam, painted[0]);
            for (int r = 0; r < rows.Length; r++)
                for (int c = 0; c < 4; c++)
                {
                    var root = new GameObject("Lineup").transform;
                    var view = rows[r] == "front" ? PaperView.Front : rows[r] == "back" ? PaperView.Back : PaperView.Side;
                    if (c < 3)
                    {
                        var v = CharacterVisual.Create(root, painted[c]);
                        var blade = Gear.Blade(c == 2);
                        v.AttachSprite(v.HandR, blade, Vector2.zero, blade.bounds.size, Color.white, 77);
                        v.Billboard.ForceView = view;
                        v.Billboard.ForceFacing = 1;
                        v.Billboard.Refresh();
                        if (c == 2) Gear.WearHelmet(v);
                        var p = v.People;
                        PeopleArt.Frame[] fr = rows[r] switch
                        {
                            "walk" => p.Get("walk").For(view),
                            "cut" => p.Get("attack1").For(view),
                            "throw" => p.Get("throw").For(view),
                            _ => p.Get("idle").For(view),
                        };
                        int k = rows[r] == "walk" ? fr.Length / 4 : rows[r] == "idle" || rows[r] == "front" || rows[r] == "back" ? 0 : fr.Length - 1;
                        v.Show(fr[Mathf.Clamp(k, 0, fr.Length - 1)], false, false);
                    }
                    else
                    {
                        var b = RigBody.Create(root, rigLook);
                        b.ForceView = view;
                        b.Apply(rows[r] switch
                        {
                            "walk" => RigClips.Walk(0.25f, 0f),
                            "cut" => RigClips.Attack(0, 0.42f),
                            "throw" => RigClips.Throw(0.6f),
                            _ => RigClips.Idle(0.6f),
                        });
                    }
                    // ground, and guide lines every half meter
                    for (int g = 0; g <= 4; g++)
                    {
                        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                        q.transform.SetParent(root, false);
                        q.transform.position = new Vector3(0f, g * 0.5f, 0.4f);
                        q.transform.localScale = new Vector3(CellW, g == 0 ? 0.014f : 0.005f, 1f);
                        q.GetComponent<MeshRenderer>().sharedMaterial = lineMat;
                    }
                    UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();
                    var rt = RenderTexture.GetTemporary(cw, ch, 24);
                    cam.targetTexture = rt;
                    cam.Render();
                    cam.targetTexture = null;
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, cw, ch), c * cw, (rows.Length - 1 - r) * ch);
                    RenderTexture.active = null;
                    RenderTexture.ReleaseTemporary(rt);
                    Object.DestroyImmediate(root.gameObject);
                }
            tex.Apply();
            var path = Path.Combine(folder, "lineup.png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(lineMat);
            Object.DestroyImmediate(cam.gameObject);
            Debug.Log($"[RigGallery] {path}");
        }

        /// <summary>The round UI portraits (male ninja, then the male samurai in his kabuto with two hair
        /// colors), rendered through a camera canvas one at a time.</summary>
        static void RenderPortraits(string folder)
        {
            var looks = new[]
            {
                Painted(false, "Ninja", new Color(0.88f, 0.72f, 0.4f), new Color(0.93f, 0.76f, 0.64f)),
                Painted(false, "Ninja/Samurai", new Color(0.12f, 0.11f, 0.13f), new Color(0.78f, 0.58f, 0.44f)),
                Painted(false, "Ninja/Samurai", new Color(0.42f, 0.28f, 0.2f), new Color(0.93f, 0.76f, 0.64f)),
                Everyday(true, 0xC9C3BC, 0xEDC0A0, 0x4E8A5A),
                Everyday(true, 0xE58FB1, 0xF6D7C3, 0x4C78B8),
                Everyday(false, 0xC9C3BC, 0xD9A07A, 0x4E8A5A),
                Painted(true, "Ninja", new Color(0.79f, 0.76f, 0.74f), new Color(0.93f, 0.75f, 0.63f)),
                Painted(true, "Ninja", new Color(0.17f, 0.11f, 0.09f), new Color(0.72f, 0.5f, 0.36f)),
            };
            const int cell = 256;
            var cam = MakeCamera();
            cam.orthographicSize = 5f;
            var tex = new Texture2D(cell * looks.Length, cell, TextureFormat.RGBA32, false);
            for (int i = 0; i < looks.Length; i++)
            {
                var canvasGo = new GameObject("PortraitCanvas", typeof(RectTransform), typeof(Canvas));
                var canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 5f;
                var rt = RenderTexture.GetTemporary(cell, cell, 24);
                cam.targetTexture = rt;
                var p = CharacterPortrait.Create(canvasGo.transform, looks[i], 220f, new Color(0.86f, 0.9f, 0.95f));
                p.anchorMin = p.anchorMax = new Vector2(0.5f, 0.5f);
                p.anchoredPosition = Vector2.zero;
                Canvas.ForceUpdateCanvases();
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, cell, cell), i * cell, 0);
                RenderTexture.active = null;
                cam.targetTexture = null;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(canvasGo);
            }
            tex.Apply();
            var path = Path.Combine(folder, "portraits.png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(cam.gameObject);
            Debug.Log($"[RigGallery] {path}");
        }

        /// <summary>One throwaway render: the first edit-mode render can draw a figure's sprites with the
        /// wrong texture.</summary>
        static void WarmUp(Camera cam, CharacterAppearance look)
        {
            var root = new GameObject("WarmUp").transform;
            var v = CharacterVisual.Create(root, look);
            var blade = Gear.Blade(false);
            v.AttachSprite(v.HandR, blade, Vector2.zero, blade.bounds.size, Color.white, 77);
            var rt = RenderTexture.GetTemporary(64, 64, 24);
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(root.gameObject);
        }

        static CharacterAppearance Everyday(bool female, int hair, int skin, int eye) => new()
        {
            gender = female ? "Female" : "Male", hairColor = CharacterOptions.Hex(hair),
            skinTone = CharacterOptions.Hex(skin), eyeColor = CharacterOptions.Hex(eye),
        };

        static CharacterAppearance Painted(bool female, string outfit, Color hair, Color skin)
        {
            var a = new CharacterAppearance { hairColor = hair, skinTone = skin, outfit = outfit };
            a.clothesTop = new Color(0.2f, 0.2f, 0.25f);
            a.clothesBottom = new Color(0.15f, 0.15f, 0.19f);
            a.gender = female ? "Female" : "Male";
            return a;
        }

        readonly struct PCell
        {
            public readonly int Row, Col, Span, Frame;
            public readonly PaperView View;
            public readonly string Move;
            public readonly PuppetPose Pose;
            public PCell(int row, int col, PaperView view, string move, PuppetPose pose, int span = 1, int frame = 0)
            { Row = row; Col = col; View = view; Move = move; Pose = pose; Span = span; Frame = frame; }
        }

        static void ShootPainted(Camera cam, CharacterAppearance look, bool katana, List<PCell> cells, int cols, int rows, string path)
        {
            int cw = Mathf.RoundToInt(CellW * PxPerM), ch = Mathf.RoundToInt(CellH * PxPerM);
            var tex = new Texture2D(cols * cw, rows * ch, TextureFormat.RGB24, false);
            var bg = new Color[tex.width * tex.height];
            for (int i = 0; i < bg.Length; i++) bg[i] = cam.backgroundColor;
            tex.SetPixels(bg);
            cam.orthographicSize = ch * 0.5f / PxPerM;
            cam.transform.position = new Vector3(0f, CellH * 0.42f, -20f);
            foreach (var c in cells)
            {
                var root = new GameObject("PaintedGallery").transform;
                var v = CharacterVisual.Create(root, look);
                var blade = Gear.Blade(katana);
                v.AttachSprite(v.HandR, blade, Vector2.zero, blade.bounds.size, Color.white, 77);
                v.Billboard.ForceView = c.View;
                v.Billboard.ForceFacing = 1;
                v.Billboard.Refresh();
                if (katana) Gear.WearHelmet(v);
                var p = v.People;
                if (c.Move == null) v.Show(p.Get("idle").For(c.View)[0], false, false);
                else if (c.Move == "down") { var pp = p.PuppetFor(c.View); v.ShowPuppet(pp, PuppetClips.Down(c.View, pp.BackReach)); }
                else if (p.HasAnim(c.Move) && c.Move.StartsWith("attack") || c.Move == "throw" || c.Move.StartsWith("walk"))
                {
                    var fr = c.Move.StartsWith("walk") ? p.Get("walk").For(c.View, (WalkDir)(c.Move[4] - '0')) : p.Get(c.Move).For(c.View);
                    v.Show(fr[Mathf.Min(c.Frame, fr.Length - 1)], false, false);
                }
                else v.ShowPuppet(p.PuppetFor(c.View), c.Pose);
                UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();
                int span = Mathf.Max(1, c.Span), w = cw * span;
                if (c.Move == "down") root.position = new Vector3(0.95f, 0f, 0f);
                var rt = RenderTexture.GetTemporary(w, ch, 24);
                cam.aspect = (float)w / ch;
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = null;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, ch), c.Col * cw, (rows - 1 - c.Row) * ch);
                RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(root.gameObject);
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Debug.Log($"[RigGallery] {path} ({cells.Count} figures)");
        }

        static void DumpParts(RigLook look, string dir)
        {
            Directory.CreateDirectory(dir);
            var p = RigArt.Get(look);
            void W(Sprite s, string n)
            {
                if (s == null) return;
                var src = s.texture;
                var rt = RenderTexture.GetTemporary(src.width, src.height, 0);
                Graphics.Blit(src, rt);
                var t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
                RenderTexture.active = rt;
                t.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
                RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(rt);
                File.WriteAllBytes(Path.Combine(dir, n + ".png"), t.EncodeToPNG());
                Object.DestroyImmediate(t);
            }
            for (int i = 0; i < 3; i++)
            {
                W(p.Head[i], "head" + i); W(p.Torso[i], "torso" + i); W(p.Shin[i], "shin" + i); W(p.Band[i], "band" + i); W(p.Pony[i], "pony" + i);
            }
            W(p.UpperArm, "upperarm"); W(p.Forearm, "forearm"); W(p.Thigh, "thigh");
        }

        static RigLook Look(bool female, RigOutfit outfit, Color hair, Color skin, Color eye) =>
            new() { Female = female, Outfit = outfit, Hair = hair, Skin = skin, Eye = eye, Team = outfit == RigOutfit.Ninja ? Ninja : Samurai };

        readonly struct Cell
        {
            /// <summary>Span: cells wide (a figure lying down needs more than one).</summary>
            public readonly int Row, Col, Facing, Span;
            public readonly RigLook Look;
            public readonly PaperView View;
            public readonly RigPose Pose;
            public Cell(int row, int col, RigLook look, PaperView view, int facing, RigPose pose, int span = 1) { Row = row; Col = col; Look = look; View = view; Facing = facing; Pose = pose; Span = span; }
        }

        static Camera MakeCamera()
        {
            var cam = new GameObject("RigGalleryCam").AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.84f, 0.9f, 0.86f);
            cam.transparencySortMode = TransparencySortMode.CustomAxis;
            cam.transparencySortAxis = Vector3.forward;
            cam.transform.rotation = Quaternion.identity;
            return cam;
        }

        // One figure per render, pasted into its cell: a manual edit-mode render (no player loop)
        // can draw a batch of sorting-grouped sprites from different textures all with one of them.
        // Each figure is a single atlas, so alone it always draws right. (Play mode is unaffected.)
        static void Shoot(Camera cam, List<Cell> cells, int cols, int rows, string path)
        {
            int cw = Mathf.RoundToInt(CellW * PxPerM), ch = Mathf.RoundToInt(CellH * PxPerM);
            var tex = new Texture2D(cols * cw, rows * ch, TextureFormat.RGB24, false);
            var bg = new Color[tex.width * tex.height];
            for (int i = 0; i < bg.Length; i++) bg[i] = cam.backgroundColor;
            tex.SetPixels(bg);
            cam.orthographicSize = ch * 0.5f / PxPerM;
            cam.transform.position = new Vector3(0f, CellH * 0.42f, -20f);
            var lineMat = new Material(Shader.Find("Sprites/Default")) { color = new Color(0.55f, 0.62f, 0.58f) };
            foreach (var c in cells)
            {
                var root = new GameObject("RigGallery").transform;
                var b = RigBody.Create(root, c.Look);
                b.ForceView = c.View;
                b.Paper.localScale = new Vector3(c.Facing, 1f, 1f);
                b.Apply(c.Pose);
                // a ground line under the figure
                var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
                g.transform.SetParent(root, false);
                g.transform.position = new Vector3(0f, -0.01f, 0.4f);
                g.transform.localScale = new Vector3(CellW * 0.8f, 0.012f, 1f);
                g.GetComponent<MeshRenderer>().sharedMaterial = lineMat;
                UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();
                int span = Mathf.Max(1, c.Span), w = cw * span;
                g.transform.localScale = new Vector3(CellW * (span - 0.2f), 0.012f, 1f);
                var rt = RenderTexture.GetTemporary(w, ch, 24);
                cam.aspect = (float)w / ch;
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = null;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, ch), c.Col * cw, (rows - 1 - c.Row) * ch);
                RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(root.gameObject);
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(lineMat);
            Debug.Log($"[RigGallery] {path} ({cells.Count} figures)");
        }
    }
}
#endif
