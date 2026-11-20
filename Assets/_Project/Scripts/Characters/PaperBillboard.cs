using UnityEngine;

namespace CozyGame.Characters
{
    public enum PaperView { Front, Side, Back }

    /// <summary>
    /// Keeps a 2D "paper cutout" upright and facing the camera (yaw only), mirrors it so it
    /// faces the direction its owner is moving on screen, and reports whether we see the
    /// front, side or back. Works in the 2.5D lobby and in the 3D mini-games.
    /// </summary>
    public sealed class PaperBillboard : MonoBehaviour
    {
        public Transform Owner;
        /// <summary>When non-zero, overrides the mirroring (+1 right, -1 left).</summary>
        public int ForceFacing;

        public int Facing { get; private set; } = 1;
        public PaperView View { get; private set; } = PaperView.Front;
        public Vector3 CameraRight { get; private set; } = Vector3.right;

        public void Refresh()
        {
            var cam = Camera.main;
            if (cam == null || Owner == null) return;

            var camFwd = cam.transform.forward;
            var flat = new Vector3(camFwd.x, 0f, camFwd.z);
            if (flat.sqrMagnitude < 0.0001f) flat = Vector3.ProjectOnPlane(cam.transform.up, Vector3.up);
            flat.Normalize();
            transform.rotation = Quaternion.LookRotation(flat, Vector3.up);
            CameraRight = Vector3.Cross(Vector3.up, flat);

            var f = Owner.forward;
            f.y = 0f;
            if (f.sqrMagnitude > 0.0001f)
            {
                f.Normalize();
                float side = Vector3.Dot(f, CameraRight);
                float toward = Vector3.Dot(f, -flat);
                if (Mathf.Abs(side) > 0.2f) Facing = side > 0f ? 1 : -1;
                View = toward > 0.62f ? PaperView.Front : toward < -0.62f ? PaperView.Back : PaperView.Side;
            }
            int face = ForceFacing != 0 ? ForceFacing : Facing;
            var s = transform.localScale;
            transform.localScale = new Vector3(Mathf.Abs(s.x) * face, s.y, s.z);
        }

        void LateUpdate() => Refresh();
    }
}
