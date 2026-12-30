using UnityEngine;

namespace GalaxyToon
{
    /// <summary>サンプルシーン用: WASD で動き、スペースで跳び、水では浮いて泳ぐ。クリックした所へ水をかけ、ホイールで水中から水の上までカメラを動かす。
    /// Humanoid ではない物で、波紋・しぶき・濡れを出す見本でもある(Humanoid のキャラなら <see cref="GalaxyWater"/> が自動で出す)。</summary>
    [AddComponentMenu("GalaxyToon/Samples/Galaxy Toon Sample Swimmer")]
    [RequireComponent(typeof(CharacterController))]
    public sealed class GalaxyToonSampleSwimmer : MonoBehaviour
    {
        public GalaxyWater water;
        [Tooltip("水に入ると濡らす。空なら濡れない。")] public GalaxyToonEffects effects;
        [Tooltip("あとを追うカメラ。進む向きは、このカメラから見た向き。")] public Transform view;
        [Tooltip("速さ(m/秒)。")] public float speed = 2.4f;
        [Tooltip("跳ぶ速さ(m/秒)。")] public float jumpSpeed = 4.2f;
        [Tooltip("浮いたときに、水に沈む割合。")] [Range(0.1f, 1f)] public float sink = 0.45f;
        [Tooltip("カメラの引き具合。0=すぐ後ろ(水に浮いているときは水中)、1=上から全体。")] [Range(0f, 1f)] public float zoom = 0.6f;

        /// <summary>進む向き(x=右、y=前)。WASD のほか、スクリプトからも入れられる。</summary>
        public Vector2 Move { get; set; }

        private static readonly KeyCode[] Keys = { KeyCode.W, KeyCode.A, KeyCode.S, KeyCode.D };
        private readonly bool[] held = new bool[4];
        private CharacterController body;
        private Vector3 velocity, follow;
        private Vector4 source; // いま水に出している、しぶきの出どころ
        private float travelled, idle, burst, jumpUntil, zoomNow, dip;
        private bool wasInWater;

        private void Awake() => body = GetComponent<CharacterController>();
        private void Start() => SnapView();

        private void OnDisable()
        {
            if (water != null) water.foamSources.Remove(source);
        }

        // 入力の設定(旧 Input / Input System)に関係なく動くように、キーとマウスは OnGUI で受ける
        private void OnGUI()
        {
            GUI.Label(new Rect(16f, 12f, 900f, 24f), "WASD : 移動 / Move    Space : ジャンプ / Jump    クリック / Click : 水をかける / Splash    ホイール / Wheel : ズーム / Zoom (寄ると水中 / closer = underwater)");
            Event e = Event.current;
            if (e.type == EventType.ScrollWheel) zoom = Mathf.Clamp01(zoom + Mathf.Sign(e.delta.y) * 0.07f);
            else if (e.type == EventType.MouseDown && e.button == 0) Splash(new Vector2(e.mousePosition.x, Screen.height - e.mousePosition.y));
            else if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Space) Jump();
            else if (e.type == EventType.KeyDown || e.type == EventType.KeyUp)
            {
                int key = System.Array.IndexOf(Keys, e.keyCode);
                if (key < 0) return;
                held[key] = e.type == EventType.KeyDown;
                ReadKeys();
            }
        }

        // ほかの窓へ移ると KeyUp が届かないので、離したことにする
        private void OnApplicationFocus(bool focus)
        {
            if (focus) return;
            System.Array.Clear(held, 0, held.Length);
            ReadKeys();
        }

        private void ReadKeys() => Move = new Vector2((held[3] ? 1f : 0f) - (held[1] ? 1f : 0f), (held[0] ? 1f : 0f) - (held[2] ? 1f : 0f));

        /// <summary>跳ぶ(地面か水面にいるとき。着く少し前に押しても跳ぶ)。</summary>
        public void Jump() => jumpUntil = Time.time + 0.15f;

        /// <summary>画面の点へ、手もとから水をかける。Humanoid のキャラに当たると、当たった部位が濡れて、しずくが落ち、やがて乾く。</summary>
        public void Splash(Vector2 screenPoint)
        {
            Camera cam = view != null ? view.GetComponent<Camera>() : null;
            if (water == null || cam == null) return;
            Ray ray = cam.ScreenPointToRay(screenPoint);
            if (!Physics.Raycast(ray, out RaycastHit hit, 40f) || hit.collider == body) return;
            Vector3 to = hit.point;
            float level = water.SurfaceHeight;
            if (to.y < level && ray.origin.y > level) to = ray.GetPoint((level - ray.origin.y) / ray.direction.y); // 水面をクリックした
            Vector3 toward = Vector3.ProjectOnPlane(to - transform.position, Vector3.up);
            if (toward.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(toward);
            water.Throw(transform.position + toward.normalized * (body.radius * transform.lossyScale.x) + Vector3.up * 0.2f, to, 1f);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            float height = body.height * transform.lossyScale.y;
            float under = water != null ? Mathf.Clamp01((water.SurfaceHeight - transform.position.y) / height + 0.5f) : 0f; // 沈んでいる割合
            bool inWater = under > 0f;

            Vector3 wish = Vector3.ClampMagnitude(new Vector3(Move.x, 0f, Move.y), 1f) * speed;
            if (view != null) wish = Quaternion.Euler(0f, view.eulerAngles.y, 0f) * wish;
            var flat = Vector3.MoveTowards(new Vector3(velocity.x, 0f, velocity.z), wish, (inWater ? 5f : 12f) * dt);
            float up = velocity.y + Physics.gravity.y * (1f - under / sink) * dt; // 沈んだぶんだけ浮く
            up *= Mathf.Exp(-4f * under * dt);
            if (body.isGrounded && up < 0f) up = -1f;
            if (Time.time < jumpUntil && (body.isGrounded || under > sink * 0.5f))
            {
                jumpUntil = 0f;
                up = jumpSpeed;
            }
            velocity = new Vector3(flat.x, up, flat.z);
            body.Move(velocity * dt);
            if (wish.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(wish), 1f - Mathf.Exp(-8f * dt));

            if (water != null) Stir(inWater, flat, height, dt);
            if (effects != null && inWater) effects.wet = Mathf.MoveTowards(effects.wet, 1f, 2f * dt); // 乾くのは effects の「乾く速さ」
            dip = Mathf.MoveTowards(dip, inWater ? 1f : 0f, 1.5f * dt);
        }

        /// <summary>水面を動かす: 飛び込むと大きく、進むと航跡、止まっていても息で小さな輪。</summary>
        private void Stir(bool inWater, Vector3 flat, float height, float dt)
        {
            Vector3 at = transform.position;
            float pace = flat.magnitude;
            burst = Mathf.Max(0f, burst - dt * 4f);
            if (inWater && !wasInWater)
            {
                burst = Mathf.Clamp01(-velocity.y * 0.3f);
                water.Disturb(at, height * 0.5f, -0.02f - 0.05f * burst, 0.2f + 0.4f * burst);
            }
            wasInWater = inWater;

            water.foamSources.Remove(source);
            if (!inWater) return;
            float splash = Mathf.Max(burst, pace / speed * 0.12f);
            if (splash > 0.05f)
            {
                source = new Vector4(at.x, at.z, height * 0.4f, splash);
                water.foamSources.Add(source);
            }

            // フレームの速さで波の大きさが変わらないように、進んだ距離ごとに 1 回たたく
            travelled += pace * dt;
            if (travelled > 0.12f)
            {
                travelled = 0f;
                water.Disturb(at + flat.normalized * (height * 0.3f), height * 0.35f, -0.012f, 0.05f);
            }
            idle += dt;
            if (idle > 1.1f)
            {
                idle = 0f;
                water.Disturb(at, height * 0.5f, -0.004f);
            }
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            follow = Vector3.Lerp(follow, transform.position, 1f - Mathf.Exp(-6f * dt));
            zoomNow = Mathf.Lerp(zoomNow, zoom, 1f - Mathf.Exp(-6f * dt));
            PlaceView();
        }

        /// <summary>カメラを、いまの zoom の位置へすぐに置く。</summary>
        public void SnapView()
        {
            follow = transform.position;
            zoomNow = zoom;
            dip = water != null && transform.position.y < water.SurfaceHeight + 0.3f ? 1f : 0f;
            PlaceView();
        }

        private void PlaceView()
        {
            if (view == null) return;
            // いちばん寄った所は、水に浮いていれば水面の下、陸なら地面の上
            var near = new Vector3(0f, Mathf.Lerp(0.35f, -0.3f, dip), -1.35f);
            Vector3 offset = Vector3.Lerp(near, new Vector3(0f, 3f, -6.4f), zoomNow);
            float distance = offset.magnitude;
            Vector3 direction = offset / distance;
            // 岩や地面の中へ入らない(自分の当たり判定の中から始めるので、自分には当たらない)
            if (Physics.SphereCast(follow, 0.12f, direction, out RaycastHit hit, distance) && hit.transform != transform) distance = hit.distance;
            view.position = follow + direction * distance;
            view.rotation = Quaternion.LookRotation(follow + Vector3.up * (0.6f * zoomNow) - view.position);
        }
    }
}
