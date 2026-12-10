using UnityEngine;

namespace HorseRanch
{
    /// <summary>
    /// 경비대 단속 · 감옥 · 털기 연출.
    /// - 암시장에서 이틀 연속 밤을 새우면 다음 날 아침 단속: 경고등 + 사이렌, 경비대가 줄지어 들어와 출구를 막고 붙잡음 → 감옥
    /// - 감옥: 창살(또는 간수)에서 보석금 · 작업 · 탈옥. 탈옥하면 창살 문이 열리고, 경비 시야에 들키지 않고 정문까지 가면 성공
    ///   들키면 사이렌이 울리고 모든 경비가 쫓아옴 (붙잡히면 감방으로, 보석금 상승)
    /// - 밤에 은행 · 마권 도박장 문따기: 어렵고 실패하면 바로 감옥. 성공하면 돈을 챙김. 주민 집은 약간의 돈
    /// </summary>
    public partial class GameUI
    {
        public const string JailArea = "감옥";
        private const string MazeArea = "비밀 통로";

        [Header("단속 · 감옥 (자동 생성이 연결)")]
        [SerializeField] private RaidSquad raid;
        [SerializeField] private HiddenDoorSpot hiddenDoor;
        [SerializeField] private GuardWatcher[] jailGuards;
        [SerializeField] private Vector2Int jailCell;
        [SerializeField] private Vector2Int jailCellDoor;
        [SerializeField] private Vector2Int jailExit;
        [Tooltip("단속 · 탈옥 경보 때 화면에 깜빡이는 빨간 경고등 세기")]
        [SerializeField] [Range(0f, 1f)] private float alarmFlash = 0.35f;

        private bool escaping, alarm, catching;
        private float alarmT, sirenTimer;

        /// <summary>밤에도 문이 열려 있는 곳 (잠자리 · 잠긴 문 규칙에서 빠짐)</summary>
        private bool NightOpenArea(string area) { return area == BlackArea || area == MazeArea || area == JailArea || area == "주점" || area == "숨은 오두막"; }

        /// <summary>매 프레임 (UpdateLife에서): 숨겨진 문 · 단속 추격 · 탈옥 감시 · 경고등</summary>
        private void UpdateJail()
        {
            var g = Game;
            if (g == null) return;
            if (hiddenDoor != null) hiddenDoor.Show(g.HiddenDoorOpen);
            if (map != null && jailCellDoor != Vector2Int.zero) map.SetDynamicBlock(jailCellDoor, !escaping);

            if (raid != null && raid.Active && !catching && !IsFading)
            {
                if (raid.Tick(player.Mover.Cell)) { catching = true; Caught("경비대 단속에 붙잡혔다! 수갑이 채워진다…", "암시장 단속"); }
            }
            if (escaping && currentArea == JailArea && !catching && !IsFading && jailGuards != null)
            {
                var me = player.Mover.Cell;
                if (!alarm)
                    foreach (var w in jailGuards)
                        if (w != null && w.Sees(me)) { RaiseAlarm(); break; }
                if (alarm)
                    foreach (var w in jailGuards)
                    {
                        if (w == null) continue;
                        var d = me - w.Mover.Cell;
                        if (Mathf.Abs(d.x) + Mathf.Abs(d.y) <= 1) { catching = true; RecaptureInJail(); break; }
                        w.ChaseStep(me);
                    }
            }
            // 경고등 · 사이렌 반복
            bool flashing = alarm || (raid != null && raid.Active);
            if (flashing)
            {
                alarmT += Time.deltaTime;
                sirenTimer -= Time.deltaTime;
                if (sirenTimer <= 0f) { sirenTimer = 2.6f; audioManager.PlaySfx(SfxId.Siren, 0.55f); }
            }
        }

        /// <summary>경고등: 밤 색조 대신 빨간 번쩍임 (UpdateLife의 SetOverlay 뒤에 덮어씀)</summary>
        private bool AlarmOverlay()
        {
            bool flashing = alarm || (raid != null && raid.Active);
            if (!flashing) return false;
            float k = (Mathf.Sin(alarmT * 9f) * 0.5f + 0.5f) * alarmFlash;
            SetOverlay(new Color(0.9f, 0.05f, 0.05f, k));
            return true;
        }

        // ===== 단속 =====
        partial void OnBlackMarketDawn()
        {
            if (Game.State.blackNights < 2 || raid == null || currentArea != BlackArea) return;
            raid.Begin();
            alarmT = 0f; sirenTimer = 0f;
            audioManager.PlaySfx(SfxId.Whistle, 0.8f);
            audioManager.PlaySfx(SfxId.Bark, 0.6f);
            toast.Show("경비대 단속이다!! 출구가 막혔다!", true);
            dialogue.ShowAuto("", "\"전원 그 자리에 엎드려! 경비대다!\"\n<size=80%><color=#8B3A3A>이틀이나 밤을 새운 게 화근이었다…</color></size>", 2.5f);
        }

        /// <summary>붙잡힘 → 감옥 (단속 · 털기 실패 공통)</summary>
        private void Caught(string msg, string why)
        {
            audioManager.PlaySfx(SfxId.Whistle, 0.8f);
            dialogue.ShowThen("", msg, () =>
            {
                if (raid != null && raid.Active) raid.End();
                if (Game.RidingHorse != null) GetOff(false);
                Game.SendToJail(why);
                StartFade(() =>
                {
                    escaping = false; alarm = false; catching = false;
                    ResetJailGuards();
                    player.WarpTo(jailCell, Vector2Int.down);
                    cameraFollow.Snap();
                    audioManager.PlaySfx(SfxId.CellDoor, 0.8f);
                    toast.Show("감옥에 갇혔다. 창살을 보고 E: 보석금 · 작업 · 탈옥", true);
                });
            });
        }

        private void ResetJailGuards()
        {
            if (jailGuards == null) return;
            foreach (var w in jailGuards) if (w != null) w.ResetPost();
        }

        // ===== 감옥 상호작용 =====
        private bool JailInteract(Interactable it)
        {
            var g = Game;
            switch (it.Kind)
            {
                case InteractKind.JailGate:
                    audioManager.PlaySfx(SfxId.Door, 0.4f);
                    dialogue.Show("감옥 경비", "여긴 감옥이다. 볼일 없으면 돌아가.\n<size=80%><color=#566458>암시장에 이틀 넘게 머물거나, 밤에 은행 · 도박장을 털다 걸리면 여기로 끌려와요.</color></size>");
                    return true;
                case InteractKind.JailBed:
                    if (!g.InJail) { dialogue.Show("", "딱딱한 감옥 침대다."); return true; }
                    dialogue.Show("", "딱딱한 침대에 누울까? (다음 날 아침, 감옥에서 일어남)",
                        new ModalAction("잔다", () => SleepInJail(), ModalStyle.Primary), new ModalAction("그만두기", null));
                    return true;
                case InteractKind.JailBars:
                    if (!g.InJail) { dialogue.Show(it.DisplayName, "얌전히 지내라고."); return true; }
                    AskJail();
                    return true;
            }
            return false;
        }

        private void AskJail()
        {
            var g = Game;
            var s = g.State;
            bool canPick = s.skillLockpick;
            int pick = canPick ? g.LockpickChanceFor(false) : 35;
            dialogue.Show("간수", "나가고 싶으면 보석금을 내든가, 일을 하든가.\n보석금 <b>" + s.jailBail.ToString("N0") + "G</b> · 남은 작업 <b>" + s.jailWorkLeft + "번</b> (한 번에 " + (g.Data.balance.jailWorkMinutes / 60) + "시간)",
                new ModalAction("보석금 내기 (" + s.jailBail.ToString("N0") + "G)", () =>
                {
                    if (g.PayBail()) { audioManager.PlaySfx(SfxId.Coin); ReleaseFromJail("보석금을 내고 풀려났다."); }
                }, ModalStyle.Primary, s.gold >= s.jailBail),
                new ModalAction("작업하기 (빨래 · 청소)", () =>
                {
                    StartFade(() =>
                    {
                        int left = g.DoJailWork();
                        if (!g.InJail) ReleaseFromJail("작업을 모두 마치고 풀려났다.");
                        else toast.Show("땀 흘려 일했다. 남은 작업 " + left + "번", false);
                    });
                }),
                new ModalAction((canPick ? "철사로 창살 문 따기 (" : "창살 흔들어 보기 (") + pick + "%)", () =>
                {
                    bool ok = canPick ? g.TryLockpick(false) : Random.Range(0, 100) < pick;
                    if (ok)
                    {
                        escaping = true; alarm = false;
                        audioManager.PlaySfx(SfxId.CellDoor, 0.4f);
                        toast.Show("창살 문이 열렸다! 경비의 시야(노란 부채꼴)를 피해 정문까지 가자", true);
                    }
                    else { audioManager.PlaySfx(SfxId.Click); dialogue.Show("", "끼익… 꿈쩍도 안 한다. 간수가 이쪽을 흘끔 본다."); }
                }),
                new ModalAction("나중에", null));
        }

        private void SleepInJail()
        {
            StartFade(() =>
            {
                Game.NextDay();
                if (raid != null) raid.RestoreCrowd();
                player.WarpTo(jailCell, Vector2Int.down);
                cameraFollow.Snap();
                toast.Show(Game.State.day + "일차 아침. 감옥 천장이 보인다…", true);
            });
        }

        private void ReleaseFromJail(string msg)
        {
            escaping = false; alarm = false;
            StartFade(() =>
            {
                ResetJailGuards();
                player.WarpTo(jailExit, Vector2Int.right);
                cameraFollow.Snap();
                toast.Show(msg, true);
            });
        }

        private void RaiseAlarm()
        {
            alarm = true;
            alarmT = 0f; sirenTimer = 0f;
            foreach (var w in jailGuards) if (w != null) w.Alert = true;
            audioManager.PlaySfx(SfxId.Whistle, 0.9f);
            audioManager.PlaySfx(SfxId.Bark, 0.7f);
            toast.Show("들켰다! 경비들이 쫓아온다! 정문까지 달려!", true);
        }

        private void RecaptureInJail()
        {
            audioManager.PlaySfx(SfxId.Whistle, 0.8f);
            Game.EscapeCaught();
            dialogue.ShowThen("", "어깨를 콱 붙잡혔다. 다시 감방으로 끌려간다…", () => StartFade(() =>
            {
                escaping = false; alarm = false; catching = false;
                ResetJailGuards();
                player.WarpTo(jailCell, Vector2Int.down);
                cameraFollow.Snap();
                audioManager.PlaySfx(SfxId.CellDoor, 0.8f);
                toast.Show("보석금이 " + Game.State.jailBail.ToString("N0") + "G로 올랐다", true);
            }));
        }

        /// <summary>구역이 바뀔 때: 감옥에서 마을로 나왔으면 탈옥 성공</summary>
        private void OnAreaChangedJail(string from, string to)
        {
            if (from == JailArea && to == "목장 마을" && Game.InJail && escaping)
            {
                escaping = false; alarm = false;
                ResetJailGuards();
                Game.EscapeSucceeded();
                audioManager.PlaySfx(SfxId.Fanfare, 0.8f);
                toast.Show(alarm ? "추격을 뿌리치고 감옥을 빠져나왔다!" : "아무도 모르게 감옥을 빠져나왔다! (탈옥 성공)", true);
            }
        }

        /// <summary>이어하기 · 쓰러짐 등으로 위치를 정할 때: 갇혀 있으면 감방으로</summary>
        private bool PutInJailIfJailed()
        {
            if (!Game.InJail) return false;
            escaping = false; alarm = false;
            player.WarpTo(jailCell, Vector2Int.down);
            cameraFollow.Snap();
            return true;
        }

        // ===== 밤 문따기 · 털기 =====
        private bool OfferBreakIn(Interactable door, string dest)
        {
            var g = Game;
            if (!g.State.skillLockpick) return false;
            bool heist = dest == "은행" || dest == "마권 도박장";
            int chance = g.LockpickChanceFor(heist);
            string warn = heist ? "\n<size=80%><color=#8B3A3A>" + dest + " 경비는 삼엄하다. 실패하면 그 자리에서 붙잡혀 감옥에 간다.</color></size>" : "";
            dialogue.Show("", "문이 잠겨 있다. 주머니 속 철사를 만지작거린다…" + warn,
                new ModalAction("문 따기 (" + chance + "%)", () =>
                {
                    if (g.TryLockpick(heist))
                    {
                        audioManager.PlaySfx(SfxId.Door, 0.5f);
                        Warp(door.WarpCell, door.WarpFacing);
                        int got = g.Burgle(dest);
                        if (got > 0) toast.Show(dest + "에서 " + got.ToString("N0") + "G를 슬쩍 챙겼다", true);
                    }
                    else if (heist) Caught("딸깍… 경보가 울렸다! 순식간에 경비대가 들이닥친다!", dest + " 털기 실패");
                    else { audioManager.PlaySfx(SfxId.Bark, 0.5f); dialogue.Show("", "딸깍… 철사가 미끄러졌다. 어디선가 개 짖는 소리가 난다. 오늘은 그만두자."); }
                }, heist ? ModalStyle.Danger : ModalStyle.Primary),
                new ModalAction("그만두기", null));
            return true;
        }
    }
}
