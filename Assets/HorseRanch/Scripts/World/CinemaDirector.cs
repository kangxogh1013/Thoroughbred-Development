using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HorseRanch
{
    /// <summary>
    /// 게임 안 그림으로 찍는 '영상' 연출: 오프닝(아버지의 사고 → 장례)과 엔딩(묘에 트로피 → 다시 달리기).
    /// 연출용 배우(말 · 기수 · 사람)를 잠깐 만들어 코루틴 대본대로 움직이고, 카메라를 직접 잡는다.
    /// 끝나거나 Esc로 건너뛰면 배우를 지우고 카메라 · 플레이어를 원래대로 돌려놓는다.
    /// </summary>
    public class CinemaDirector : MonoBehaviour
    {
        [Header("참조")]
        [SerializeField] private Camera cam;
        [SerializeField] private CameraFollow follow;
        [SerializeField] private CutsceneView cut;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private MemorialSite memorial;
        [Tooltip("연출 중 숨길 실제 플레이어 그림")]
        [SerializeField] private SpriteRenderer playerBody;
        [SerializeField] private WeatherView weather;

        [Header("말 그림 (픽셀아트 한 벌)")]
        [SerializeField] private Sprite[] gallopFrames;
        [SerializeField] private Sprite silkSprite;
        [SerializeField] private Sprite jockeySprite;
        [SerializeField] private Sprite glowSprite;

        [Header("등장인물")]
        [SerializeField] private CharacterLook fatherLook;
        [SerializeField] private CharacterLook momLook;
        [SerializeField] private CharacterLook playerLook;

        [Header("트랙 (월드 좌표)")]
        [SerializeField] private float trackStartX = 304.6f;
        [SerializeField] private float finishX = 394.5f;
        [SerializeField] private float laneTopY = 18.5f;

        [Header("연출 속도")]
        [Tooltip("말이 달리는 속도 (칸/초)")]
        [SerializeField] [Range(2f, 15f)] private float gallopSpeed = 7f;
        [Tooltip("충돌 순간 느린 화면 배율")]
        [SerializeField] [Range(0.1f, 1f)] private float slowMotion = 0.3f;
        [Tooltip("자막 하나를 보여주는 최대 시간 (E로 넘길 수 있음)")]
        [SerializeField] [Range(1f, 10f)] private float sayTime = 4.5f;

        // 털색 · 마번 색
        private static readonly Color FatherCoat = new Color(0.8f, 0.8f, 0.83f), RivalCoat = new Color(0.2f, 0.2f, 0.23f);
        private static readonly Color FatherSilk = new Color(0.95f, 0.78f, 0.25f), RivalSilk = new Color(0.32f, 0.32f, 0.36f);
        private static readonly Color[] OtherCoats = { new Color(0.55f, 0.36f, 0.2f), new Color(0.42f, 0.26f, 0.16f), new Color(0.68f, 0.5f, 0.3f), new Color(0.35f, 0.22f, 0.14f) };

        private bool playing, skip, advance;
        private readonly List<GameObject> spawned = new List<GameObject>();
        private float shake;
        private Vector3 camBase;
        private float savedOrtho;

        public bool Playing { get { return playing; } }

#if UNITY_EDITOR
        public void EditorSetup(Camera c, CameraFollow f, CutsceneView cv, AudioManager am, MemorialSite m, SpriteRenderer pb, WeatherView w,
            Sprite[] gallop, Sprite silk, Sprite jockey, Sprite glow, CharacterLook father, CharacterLook mom, CharacterLook player, float start, float finish, float laneTop)
        {
            cam = c; follow = f; cut = cv; audioManager = am; memorial = m; playerBody = pb; weather = w;
            gallopFrames = gallop; silkSprite = silk; jockeySprite = jockey; glowSprite = glow;
            fatherLook = father; momLook = mom; playerLook = player; trackStartX = start; finishX = finish; laneTopY = laneTop;
        }
#endif

        // =====================================================================
        // 배우
        // =====================================================================
        private class HorseActor
        {
            public Transform root;
            public SpriteRenderer body, silk, jockey;
            public Vector2 pos;
            public float speed, anim, angle;
            public bool left;

            public void Draw(Sprite[] frames, float dt, bool running)
            {
                if (running) anim += dt;
                body.sprite = frames[running ? ((int)(anim * 9f) & 1) : 0];
                root.position = pos;
                root.rotation = Quaternion.Euler(0f, 0f, angle);
                body.flipX = silk.flipX = jockey.flipX = left;
                int o = YSort.Order(pos.y - 0.45f);
                body.sortingOrder = o; silk.sortingOrder = o + 1; jockey.sortingOrder = o + 2;
            }
        }

        private class PersonActor
        {
            public SpriteRenderer sr;
            public Sprite[] frames;
            public Vector2 pos;
            public int dir;   // 0 아래, 1 왼쪽, 2 오른쪽, 3 위
            public float anim;

            public void Draw(float dt, bool walking)
            {
                if (walking) anim += dt;
                int f = walking ? 1 + ((int)(anim * 6f) & 1) : 0;
                sr.sprite = frames[dir * 3 + f];
                sr.transform.position = pos;
                sr.sortingOrder = YSort.Order(pos.y);
            }
        }

        private HorseActor MakeHorse(string name, Vector2 p, Color coat, Color silkColor, bool rider)
        {
            var go = new GameObject("Cine_" + name);
            go.transform.SetParent(transform, false);
            spawned.Add(go);
            var h = new HorseActor { root = go.transform, pos = p };
            h.body = Layer(go.transform, "Body", gallopFrames[0], coat);
            h.silk = Layer(go.transform, "Silk", silkSprite, silkColor);
            h.jockey = Layer(go.transform, "Jockey", jockeySprite, Color.white);
            h.silk.enabled = h.jockey.enabled = rider;
            go.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
            h.Draw(gallopFrames, 0f, false);
            return h;
        }

        private SpriteRenderer Layer(Transform parent, string name, Sprite s, Color c)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s; sr.color = c;
            return sr;
        }

        private PersonActor MakePerson(string name, CharacterLook look, Vector2 p, int dir, float scale)
        {
            var go = new GameObject("Cine_" + name);
            go.transform.SetParent(transform, false);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            spawned.Add(go);
            var a = new PersonActor { sr = go.AddComponent<SpriteRenderer>(), frames = CharacterSprites.Get(look), pos = p, dir = dir };
            a.Draw(0f, false);
            return a;
        }

        private SpriteRenderer MakeGlow(Vector2 p, Color c, float size, int order)
        {
            var go = new GameObject("Cine_Glow");
            go.transform.SetParent(transform, false);
            spawned.Add(go);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = glowSprite; sr.color = c; sr.sortingOrder = order;
            go.transform.position = p;
            go.transform.localScale = new Vector3(size, size, 1f);
            return sr;
        }

        // =====================================================================
        // 공용
        // =====================================================================
        private void Begin()
        {
            playing = true; skip = false; advance = false; shake = 0f;
            follow.enabled = false;
            savedOrtho = cam.orthographicSize;
            if (playerBody != null) playerBody.enabled = false;
            cut.SetCinema(true);
        }

        private void End()
        {
            for (int i = 0; i < spawned.Count; i++) if (spawned[i] != null) Destroy(spawned[i]);
            spawned.Clear();
            cam.orthographicSize = savedOrtho;
            follow.enabled = true;
            follow.Snap();
            if (playerBody != null) playerBody.enabled = true;
            if (weather != null) weather.SetCinemaOverride(-1);
            cut.SetCinema(false);
            playing = false;
        }

        private void Update()
        {
            if (!playing) return;
            if (GameInput.Cancel) skip = true;
            if (GameInput.Interact) advance = true;
        }

        private void LateUpdate()
        {
            if (!playing) return;
            var p = camBase;
            if (shake > 0f)
            {
                shake = Mathf.Max(0f, shake - Time.deltaTime * 1.8f);
                p += (Vector3)(UnityEngine.Random.insideUnitCircle * shake * 0.35f);
            }
            cam.transform.position = new Vector3(p.x, p.y, -10f);
        }

        private void Aim(Vector2 p) { camBase = new Vector3(p.x, p.y, -10f); }
        private float Lane(int i) { return laneTopY - i; }

        private IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds && !skip) { t += Time.deltaTime; yield return null; }
        }

        /// <summary>자막 하나: E를 누르거나 시간이 지나면 다음</summary>
        private IEnumerator Say(string speaker, string text, float seconds = -1f)
        {
            cut.Subtitle(speaker, text);
            advance = false;
            float t = 0f, max = seconds > 0f ? seconds : sayTime;
            while (t < max && !skip && !(advance && t > 0.3f)) { t += Time.deltaTime; yield return null; }
            advance = false;
        }

        // =====================================================================
        // 오프닝: 그랑프리 결승 직전 사고 → 비 오는 언덕의 장례
        // =====================================================================
        public void PlayIntro(RanchGame g, Action done)
        {
            Begin();
            StartCoroutine(Run(IntroScript(g), done));
        }

        public void PlayEnding(RanchGame g, Color winnerCoat, Action done)
        {
            Begin();
            StartCoroutine(Run(EndingScript(g, winnerCoat), done));
        }

        private IEnumerator Run(IEnumerator script, Action done)
        {
            while (true)
            {
                if (skip) break;
                bool more;
                try { more = script.MoveNext(); }
                catch (Exception e) { Debug.LogException(e); break; }
                if (!more) break;
                yield return script.Current;
            }
            // 건너뛰기: 검게 덮었다가 정리
            cut.FadeTo(Color.black, 0.25f);
            yield return new WaitForSecondsRealtime(0.3f);
            End();
            cut.FadeTo(new Color(0f, 0f, 0f, 1f), 0.01f);
            cut.FadeTo(Color.clear, 0.6f);
            if (done != null) done();
        }

        private IEnumerator IntroScript(RanchGame g)
        {
            var lines = StoryText.IntroShots(g);
            audioManager.PlayBgm(BgmId.Race);
            audioManager.PlayAmbience(AmbienceId.StadiumCrowd, 1.1f);
            cut.FadeTo(Color.black, 0.01f);
            cut.TintTo(new Color(0.55f, 0.42f, 0.25f, 0.28f), 0.01f);   // 회상: 바랜 세피아

            // --- 1. 경주 한가운데 ---
            var father = MakeHorse("Father", new Vector2(338f, Lane(2)), FatherCoat, FatherSilk, true);
            var rival = MakeHorse("Rival", new Vector2(336.2f, Lane(3)), RivalCoat, RivalSilk, true);
            var others = new List<HorseActor>();
            int[] otherLanes = { 0, 1, 4, 5 };
            float[] otherX = { 333.5f, 335f, 334f, 332f };
            for (int i = 0; i < 4; i++) others.Add(MakeHorse("Other" + i, new Vector2(otherX[i], Lane(otherLanes[i])), OtherCoats[i], UITheme.Silk[(i * 3 + 1) % UITheme.Silk.Length], true));
            father.speed = gallopSpeed; rival.speed = gallopSpeed * 1.03f;
            for (int i = 0; i < others.Count; i++) others[i].speed = gallopSpeed * (0.94f + i * 0.012f);
            Aim(new Vector2(father.pos.x + 3f, Lane(3)));
            cut.FadeTo(Color.clear, 1.4f);
            audioManager.PlaySfx(SfxId.Cheer, 0.8f);

            float crashX = 372f, t = 0f, cheerT = 0f;
            bool said1 = false, said2 = false;
            cut.Subtitle(lines[0][0], lines[0][1]);
            // 충돌 지점까지 달리기 (흑풍이 점점 안쪽으로 붙음)
            while (father.pos.x < crashX && !skip)
            {
                float dt = Time.deltaTime;
                t += dt; cheerT -= dt;
                if (cheerT <= 0f) { cheerT = UnityEngine.Random.Range(1.2f, 2.2f); audioManager.PlaySfx(SfxId.Cheer, 0.5f); }
                father.pos.x += father.speed * dt;
                rival.pos.x += rival.speed * dt;
                for (int i = 0; i < others.Count; i++) others[i].pos.x += others[i].speed * dt;
                if (!said1 && father.pos.x > 352f) { said1 = true; cut.Subtitle(lines[1][0], lines[1][1]); }
                if (father.pos.x > crashX - 8f)
                {
                    if (!said2) { said2 = true; cut.Subtitle(lines[2][0], lines[2][1]); audioManager.PlaySfx(SfxId.Shout, 0.7f); }
                    rival.pos.y = Mathf.MoveTowards(rival.pos.y, Lane(2) - 0.35f, dt * 0.55f);   // 안쪽으로 파고듦
                    rival.pos.x += dt * 0.4f;
                }
                father.Draw(gallopFrames, dt, true); rival.Draw(gallopFrames, dt, true);
                for (int i = 0; i < others.Count; i++) others[i].Draw(gallopFrames, dt, true);
                Aim(new Vector2(father.pos.x + 3f, Lane(3)));
                yield return null;
            }
            if (skip) yield break;

            // --- 2. 충돌: 느린 화면 + 흰 번쩍임 + 흔들림, 아버지는 말에서 떨어짐 ---
            cut.Subtitle(lines[3][0], lines[3][1]);
            audioManager.PlaySfx(SfxId.Neigh); audioManager.PlaySfx(SfxId.Snort);
            audioManager.PlaySfx(SfxId.Boo, 0.9f); audioManager.PlaySfx(SfxId.Warning, 0.5f);
            audioManager.PlayBgm(BgmId.None);
            cut.FadeTo(new Color(1f, 1f, 1f, 0.85f), 0.05f);
            shake = 1f;
            yield return Wait(0.08f);
            cut.FadeTo(Color.clear, 0.6f);
            // 떨어지는 기수 (말에서 분리)
            var thrown = new GameObject("Cine_Thrown");
            thrown.transform.SetParent(transform, false);
            spawned.Add(thrown);
            var ts = Layer(thrown.transform, "Silk", silkSprite, FatherSilk);
            var tj = Layer(thrown.transform, "Jockey", jockeySprite, Color.white);
            thrown.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
            father.silk.enabled = father.jockey.enabled = false;
            Vector2 tp = father.pos, tv = new Vector2(3.2f, 2.6f);
            float spin = 0f, slow = 0f, camX = father.pos.x + 1.5f;
            while (slow < 3.2f && !skip)
            {
                float real = Time.deltaTime;
                slow += real;
                float k = slow < 1.6f ? slowMotion : Mathf.Lerp(slowMotion, 1f, (slow - 1.6f) / 1.6f);
                float dt = real * k;
                // 천둥: 앞으로 고꾸라지며 미끄러짐
                father.speed = Mathf.Max(0f, father.speed - dt * 9f);
                father.pos.x += father.speed * dt;
                father.angle = Mathf.MoveTowards(father.angle, -78f, dt * 140f);
                father.pos.y = Mathf.MoveTowards(father.pos.y, Lane(2) - 0.35f, dt * 0.6f);
                // 흑풍: 휘청이다 그대로 달림
                rival.angle = slow < 0.8f ? Mathf.Sin(slow * 18f) * 12f : Mathf.MoveTowards(rival.angle, 0f, dt * 60f);
                rival.pos.x += rival.speed * 0.85f * dt;
                for (int i = 0; i < others.Count; i++) { others[i].pos.x += others[i].speed * dt; others[i].Draw(gallopFrames, dt, true); }
                // 기수: 포물선으로 날아가 바닥에 떨어짐
                if (tp.y > Lane(2) - 0.6f || tv.y > 0f)
                {
                    tv.y -= 9f * dt;
                    tp += tv * dt;
                    spin -= 420f * dt;
                }
                thrown.transform.position = tp;
                thrown.transform.rotation = Quaternion.Euler(0f, 0f, spin);
                ts.sortingOrder = tj.sortingOrder = YSort.Order(tp.y - 0.45f) + 3;
                father.Draw(gallopFrames, dt, father.speed > 0.5f);
                rival.Draw(gallopFrames, dt, true);
                Aim(new Vector2(camX, Lane(3)));
                yield return null;
            }
            thrown.transform.rotation = Quaternion.Euler(0f, 0f, -90f);
            audioManager.PlayAmbience(AmbienceId.StadiumCrowd, 0.4f);
            yield return Wait(1.6f);
            cut.Subtitle(lines[4][0], lines[4][1]);
            audioManager.PlayBgm(BgmId.GameOver);
            cut.FadeTo(Color.black, 2.2f);
            yield return Wait(3.6f);
            if (skip) yield break;
            for (int i = 0; i < spawned.Count; i++) if (spawned[i] != null) spawned[i].SetActive(false);

            // --- 3. 비 오는 언덕: 엄마와 어린 나, 아버지의 묘 ---
            audioManager.PlayAmbience(AmbienceId.None, 0f);
            if (weather != null) weather.SetCinemaOverride((int)WeatherKind.Rain);
            cut.TintTo(new Color(0.18f, 0.22f, 0.32f, 0.42f), 0.01f);
            Vector2 stand = new Vector2(memorial.StandCell.x + 0.5f, memorial.StandCell.y + 0.1f);
            var mom = MakePerson("Mom", momLook, stand + new Vector2(-1f, 0f), 3, 1f);
            var kid = MakePerson("Kid", playerLook, stand + new Vector2(0f, -0.15f), 3, 0.82f);
            memorial.ShowTrophy(false);
            Aim(stand + new Vector2(0f, 0.4f));
            cam.orthographicSize = savedOrtho * 0.8f;   // 가까이
            cut.FadeTo(Color.clear, 2f);
            yield return Wait(1.8f);
            yield return Say(lines[5][0], lines[5][1]);
            mom.dir = 2; mom.Draw(0f, false);           // 엄마가 아이를 봄
            yield return Wait(0.6f);
            mom.dir = 3; mom.Draw(0f, false);
            yield return Say(lines[6][0], lines[6][1]);
            kid.dir = 0; kid.Draw(0f, false);           // 돌아서서 다짐
            yield return Say(lines[7][0], lines[7][1]);
            cut.FadeTo(Color.black, 1.6f);
            yield return Wait(1.8f);
        }

        // =====================================================================
        // 엔딩: 노을 진 언덕에 트로피 → 다시 트랙을 달림 (아버지와 천둥의 모습이 곁에서 함께)
        // =====================================================================
        private IEnumerator EndingScript(RanchGame g, Color winnerCoat)
        {
            var lines = StoryText.EndingGrave(g);
            audioManager.PlayBgm(BgmId.Ending);
            audioManager.PlayAmbience(AmbienceId.None, 0f);
            cut.FadeTo(Color.black, 0.01f);
            cut.TintTo(new Color(1f, 0.55f, 0.25f, 0.2f), 0.01f);   // 노을

            // --- 1. 트로피를 들고 언덕을 오름 ---
            Vector2 stand = new Vector2(memorial.StandCell.x + 0.5f, memorial.StandCell.y + 0.1f);
            var me = MakePerson("Me", playerLook, stand + new Vector2(0f, -6f), 3, 1f);
            var mom = MakePerson("Mom", momLook, stand + new Vector2(-2.2f, -0.2f), 2, 1f);
            var held = new GameObject("Cine_Trophy").AddComponent<SpriteRenderer>();
            held.transform.SetParent(transform, false);
            spawned.Add(held.gameObject);
            held.sprite = memorial.TrophySprite;
            memorial.ShowTrophy(false);
            cam.orthographicSize = savedOrtho * 0.85f;
            Aim(stand + new Vector2(0f, -3f));
            cut.FadeTo(Color.clear, 1.6f);
            while (me.pos.y < stand.y - 0.01f && !skip)
            {
                float dt = Time.deltaTime;
                me.pos.y = Mathf.MoveTowards(me.pos.y, stand.y, dt * 2.2f);
                me.Draw(dt, true);
                held.transform.position = me.pos + new Vector2(0f, 1.45f);
                held.sortingOrder = me.sr.sortingOrder + 1;
                camBase = Vector3.Lerp(camBase, new Vector3(stand.x, me.pos.y + 0.6f, -10f), dt * 2f);
                yield return null;
            }
            me.Draw(0f, false);
            if (skip) yield break;

            // --- 2. 묘 앞 대화 (트로피를 내려놓는 순간 반짝임 + 팡파레) ---
            for (int i = 0; i < lines.Length && !skip; i++)
            {
                if (lines[i][1] == StoryText.TrophyBeat)
                {
                    Vector3 from = held.transform.position, to = memorial.TrophyPosition;
                    for (float k = 0f; k < 1f && !skip; k += Time.deltaTime / 0.7f)
                    {
                        held.transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, k)) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.4f;
                        yield return null;
                    }
                    held.enabled = false;
                    memorial.ShowTrophy(true);
                    audioManager.PlaySfx(SfxId.Fanfare);
                    var sparkle = MakeGlow(to + Vector3.up * 0.4f, new Color(1f, 0.9f, 0.5f, 0.9f), 2.5f, 31000);
                    StartCoroutine(Pulse(sparkle, 1.6f));
                }
                if (lines[i][0] == "엄마" && mom.pos.x < stand.x - 1.05f)
                {
                    // 엄마가 곁으로 걸어옴
                    while (mom.pos.x < stand.x - 1f && !skip) { float dt = Time.deltaTime; mom.pos.x += dt * 1.8f; mom.Draw(dt, true); yield return null; }
                    mom.dir = 3; mom.Draw(0f, false);
                }
                yield return Say(lines[i][0], lines[i][1], 6f);
            }
            cut.FadeTo(Color.black, 1.4f);
            yield return Wait(1.6f);
            if (skip) yield break;
            me.sr.enabled = mom.sr.enabled = false;

            // --- 3. 다시 달린다: 노을 진 트랙, 우승마와 나 + 곁에서 함께 달리는 아버지와 천둥 ---
            cam.orthographicSize = savedOrtho;
            audioManager.PlayAmbience(AmbienceId.StadiumCrowd, 1.2f);
            audioManager.PlaySfx(SfxId.Gate);
            var mine = MakeHorse("Mine", new Vector2(trackStartX + 1f, laneTopY - 3f), winnerCoat, playerLook.shirt, true);
            var ghost = MakeHorse("Ghost", new Vector2(trackStartX - 2f, laneTopY - 2f), FatherCoat, FatherSilk, true);
            SetAlpha(ghost, 0f);
            mine.speed = gallopSpeed * 0.95f; ghost.speed = gallopSpeed * 1.05f;
            Aim(new Vector2(mine.pos.x + 4f, laneTopY - 3f));
            cut.FadeTo(Color.clear, 1.2f);
            cut.Subtitle("", StoryText.EndingRideCaption);
            float cheer = 0f; bool ghostSaid = false, finished = false;
            float runT = 0f;
            while (!skip)
            {
                float dt = Time.deltaTime;
                runT += dt;
                cheer -= dt;
                if (cheer <= 0f) { cheer = UnityEngine.Random.Range(1f, 2f); audioManager.PlaySfx(SfxId.Cheer, 0.6f); }
                mine.pos.x += mine.speed * dt;
                ghost.pos.x += (mine.pos.x - 0.3f > ghost.pos.x ? ghost.speed : mine.speed) * dt;   // 따라붙어 나란히
                // 아버지 모습: 서서히 나타났다 결승선 앞에서 사라짐
                float ga = mine.pos.x < finishX - 12f ? Mathf.Clamp01(runT / 3f) * 0.45f : Mathf.Max(0f, 0.45f - (mine.pos.x - (finishX - 12f)) / 10f * 0.45f);
                SetAlpha(ghost, ga);
                if (!ghostSaid && runT > 3.2f) { ghostSaid = true; cut.Subtitle("", StoryText.EndingGhostCaption); }
                mine.Draw(gallopFrames, dt, true);
                ghost.Draw(gallopFrames, dt, true);
                Aim(new Vector2(Mathf.Min(mine.pos.x + 4f, finishX + 2f), laneTopY - 3f));
                if (!finished && mine.pos.x >= finishX)
                {
                    finished = true;
                    audioManager.PlaySfx(SfxId.Fanfare);
                    audioManager.PlaySfx(SfxId.Cheer);
                    cut.FadeTo(new Color(1f, 0.95f, 0.8f, 0.7f), 0.15f);
                }
                if (finished)
                {
                    mine.speed = Mathf.Max(0f, mine.speed - dt * 4f);
                    if (mine.speed < 3f) cut.FadeTo(Color.black, 1.5f);
                    if (mine.speed <= 0f) break;
                }
                yield return null;
            }
            yield return Wait(1.5f);
        }

        private static void SetAlpha(HorseActor h, float a)
        {
            var c = h.body.color; c.a = a; h.body.color = c;
            c = h.silk.color; c.a = a; h.silk.color = c;
            c = h.jockey.color; c.a = a; h.jockey.color = c;
        }

        private IEnumerator Pulse(SpriteRenderer sr, float seconds)
        {
            float t = 0f;
            var baseC = sr.color;
            while (t < seconds && sr != null)
            {
                t += Time.deltaTime;
                var c = baseC; c.a = baseC.a * (1f - t / seconds) * (0.7f + 0.3f * Mathf.Sin(t * 20f));
                sr.color = c;
                sr.transform.localScale = Vector3.one * (2.5f + t * 1.5f);
                yield return null;
            }
            if (sr != null) sr.enabled = false;
        }
    }
}
