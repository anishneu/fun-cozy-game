using UnityEngine;

namespace CozyGame.Characters
{
    public enum PaperView { Front, Side, Back }

    /// <summary>Which way a walker is heading, seen from the camera (left and right are the same,
    /// mirrored): straight toward it, diagonally toward it, across, diagonally away, straight away.</summary>
    public enum WalkDir { Toward, TowardSide, Side, AwaySide, Away }

    /// <summary>
    /// Keeps a 2D sprite character facing the camera, mirrors it so it
    /// faces the direction its owner is moving on screen, and reports whether we see the
    /// front, side or back. Works in the 2.5D lobby and in the 3D mini-games.
    /// </summary>
    public sealed class PaperBillboard : MonoBehaviour
    {
        public Transform Owner;
        /// <summary>When non-zero, overrides the mirroring (+1 right, -1 left).</summary>
        public int ForceFacing;
        /// <summary>When set, always shows this view (a kart driver is always seen from behind).</summary>
        public PaperView? ForceView;

        public int Facing { get; private set; } = 1;
        public PaperView View { get; private set; } = PaperView.Front;
        /// <summary>The heading in eight directions (with the mirroring), for walks drawn that way.</summary>
        public WalkDir Walk { get; private set; } = WalkDir.Toward;
        /// <summary>When set, overrides <see cref="Walk"/> (galleries).</summary>
        public WalkDir? ForceWalk;
        public Vector3 CameraRight { get; private set; } = Vector3.right;

        public void Refresh()
        {
            var cam = Camera.main;
            if (cam == null || Owner == null) return;

            var camFwd = cam.transform.forward;
            var flat = new Vector3(camFwd.x, 0f, camFwd.z);
            if (flat.sqrMagnitude < 0.0001f) flat = Vector3.ProjectOnPlane(cam.transform.up, Vector3.up);
            flat.Normalize();
            // Orthographic (the pixel lobby): face the camera exactly so sprite pixels map 1:1 to
            // screen pixels. Perspective (the 3D games): stay upright, turning only around Y.
            transform.rotation = cam.orthographic ? cam.transform.rotation : Quaternion.LookRotation(flat, Vector3.up);
            CameraRight = Vector3.Cross(Vector3.up, flat);

            var f = Owner.forward;
            f.y = 0f;
            if (f.sqrMagnitude > 0.0001f)
            {
                f.Normalize();
                float side = Vector3.Dot(f, CameraRight);
                float toward = Vector3.Dot(f, -flat);
                if (Mathf.Abs(side) > 0.2f) Facing = side > 0f ? 1 : -1;
                // Some slack between views, so walking on a diagonal doesn't flicker between them.
                float enter = 0.66f, leave = 0.52f;
                View = View switch
                {
                    PaperView.Front => toward > leave ? PaperView.Front : toward < -enter ? PaperView.Back : PaperView.Side,
                    PaperView.Back => toward < -leave ? PaperView.Back : toward > enter ? PaperView.Front : PaperView.Side,
                    _ => toward > enter ? PaperView.Front : toward < -enter ? PaperView.Back : PaperView.Side,
                };
                Walk = Heading(Walk, Mathf.Acos(Mathf.Clamp(toward, -1f, 1f)) * Mathf.Rad2Deg);
            }
            if (ForceView.HasValue) View = ForceView.Value;
            if (ForceWalk.HasValue) Walk = ForceWalk.Value;
            int face = ForceFacing != 0 ? ForceFacing : Facing;
            var s = transform.localScale;
            transform.localScale = new Vector3(Mathf.Abs(s.x) * face, s.y, s.z);
        }

        /// <summary>The eight-way heading for an angle from "toward the camera" (0) to "away" (180):
        /// 45 degree sectors, kept a few degrees past their edges so a diagonal doesn't flicker.</summary>
        static WalkDir Heading(WalkDir now, float deg)
        {
            const float slack = 6f;
            float lo = (int)now * 45f - 22.5f, hi = (int)now * 45f + 22.5f;
            if (deg >= lo - slack && deg <= hi + slack) return now;
            return (WalkDir)Mathf.Clamp(Mathf.RoundToInt(deg / 45f), 0, 4);
        }

        void LateUpdate() => Refresh();

        // Also face the camera right before any camera renders, so a render made earlier in the
        // frame (screenshots, extra cameras) never catches a sprite still turned by its owner.
        void OnEnable() => UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        void OnDisable() => UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
        void OnBeginCamera(UnityEngine.Rendering.ScriptableRenderContext ctx, Camera cam) { if (cam == Camera.main) Refresh(); }
    }
}
