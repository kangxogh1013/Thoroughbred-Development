using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HorseRanch
{
    /// <summary>
    /// 목장 2차 확장 화면: 교배소(교배실 · 육아방) · 같이 훈련 · 방목장 건초 · 집 책상(메모 · 집 꾸미기) · 가구점
    /// </summary>
    public partial class GameUI
    {
        private HomeDecor homeDecor;
        private bool decorating;           // 집 꾸미기 중 (빈 칸 E = 놓기, 가구 E = 치우기, Esc = 끝)
        private GameObject memoRoot;
        private TMP_InputField memoInput;

        private HomeDecor Decor { get { if (homeDecor == null) homeDecor = FindFirstObjectByType<HomeDecor>(); return homeDecor; } }
        private bool MemoOpen { get { return memoRoot != null && memoRoot.activeSelf; } }

        /// <summary>Interact에서: 새 상호작용 처리 (true = 처리함)</summary>
        private bool Ranch2Interact(Interactable it)
        {
            switch (it.Kind)
            {
                case InteractKind.BreedStall: AskBreedStall(); return true;
                case InteractKind.BreedNursery: AskNursery(); return true;
                case InteractKind.TrainAssist: AskTrainAssist(); return true;
                case InteractKind.PastureHay: AskPastureHay(); return true;
                case InteractKind.HomeDesk: AskHomeDesk(); return true;
                case InteractKind.FurnitureShop:
                    if (it.Param >= 0) AskBuyDisplay(it.Param); else AskFurnitureShop(it.DisplayName, 0);
                    return true;
                case InteractKind.Lake: AskLake(it); return true;
                case InteractKind.FishShop: AskFishShop(it.DisplayName); return true;
            }
            return false;
        }

        // ===== 교배소 =====
        private void AskBreedStall()
        {
            var g = Game;
            var b = g.Data.balance;
            var room = g.BreedRoomHorses;
            var body = new StringBuilder();
            if (g.Pregnant)
            {
                body.Append("「").Append(room[0].name).Append("」와(과) 「").Append(room[1].name).Append("」가 나란히 쉬고 있다.\n")
                    .Append("<b>출산까지 ").Append(g.BreedDaysLeft).Append("일</b>");
                dialogue.Show("교배실", body.ToString());
                return;
            }
            body.Append("교배실: ");
            if (room.Count == 0) body.Append("비어 있음");
            foreach (var h in room) body.Append("「").Append(h.name).Append("」(").Append(h.male ? "수" : "암").Append(") ");
            body.Append("\n<size=80%><color=#566458>교배할 말을 타고 와서 넣으세요. 수말 + 암말이 모이면 교배료 ")
                .Append(RanchGame.Gold(b.breedFee)).Append("를 내고 시작, ").Append(b.breedDays).Append("일 뒤 망아지가 태어나요.</color></size>");
            var opts = new List<ModalAction>();
            var riding = g.RidingHorse;
            if (riding != null)
            {
                string why;
                bool ok = g.CanEnterBreedRoom(riding, out why);
                if (!ok) body.Append("\n<size=80%><color=#B3342A>").Append(why).Append("</color></size>");
                opts.Add(new ModalAction("「" + riding.name + "」 교배실에 넣기", () =>
                {
                    string msg = g.PutInBreedRoom(riding.id);
                    if (msg == null) return;
                    audioManager.PlaySfx(SfxId.Neigh, 0.7f);
                    dialogue.ShowThen("교배실", msg, AskBreedStall);
                }, ModalStyle.Primary, ok));
            }
            else body.Append("\n<size=80%><color=#566458>(지금 타고 있는 말이 없어요. 마구간에서 타고 오세요.)</color></size>");
            if (room.Count == 2)
                opts.Add(new ModalAction("교배 시작 (" + RanchGame.Gold(b.breedFee) + ")", () => dialogue.ShowThen("교배실", g.TryStartBreeding(), AskBreedStall), ModalStyle.Primary, g.State.gold >= b.breedFee));
            foreach (var h in room)
            {
                var hh = h;
                opts.Add(new ModalAction("「" + h.name + "」 마구간으로 돌려보내기", () => { if (g.TakeOutOfBreedRoom(hh.id)) AskBreedStall(); }));
            }
            opts.Add(new ModalAction("나가기", null));
            dialogue.Show("교배실", body.ToString(), opts.ToArray());
        }

        private void AskNursery()
        {
            var g = Game;
            var fl = g.Foals;
            if (fl.Count == 0) { dialogue.Show("육아방", "아직 망아지가 없다. 폭신한 볏짚만 깔려 있다."); return; }
            var body = new StringBuilder();
            foreach (var f in fl)
                body.Append("<b>").Append(f.name).Append("</b> (").Append(f.male ? "수" : "암").Append(")  능력 총합 ").Append(f.Total.ToString("0.0"))
                    .Append("  -  ").Append(f.foalDays).Append("일 뒤 다 자람").Append(f.thunderBlood ? "  <color=#B8860B>천둥 혈통</color>" : "").Append('\n');
            body.Append("<size=80%><color=#566458>다 자라면 마구간으로 옮겨져 훈련 · 출전할 수 있어요.</color></size>");
            audioManager.PlaySfx(SfxId.Neigh, 0.4f);
            dialogue.Show("육아방", body.ToString());
        }

        // ===== 훈련장 같이 훈련 =====
        private void AskTrainAssist()
        {
            var g = Game;
            var b = g.Data.balance;
            var list = g.TrainingHorses;
            if (list.Count == 0) { dialogue.Show("", "허들이 세워져 있다. 훈련 중인 말이 있으면 같이 달릴 수 있다.\n<size=80%><color=#566458>트레이너 김코치에게 훈련을 맡기세요.</color></size>"); return; }
            var opts = new List<ModalAction>();
            int n = 0;
            foreach (var h in list)
            {
                if (n >= 5) break;
                var hh = h;
                bool done = g.AssistedToday(h);
                opts.Add(new ModalAction("「" + h.name + "」과(와) " + g.Data.stats[h.trainStat].trainingName + (done ? " (오늘 함)" : ""), () =>
                {
                    if (!g.AssistTraining(hh.id)) return;
                    audioManager.PlaySfx(SfxId.Hoof, 0.8f);
                    dialogue.Show("", "「" + hh.name + "」과(와) 땀을 흘리며 함께 달렸다!\n<size=80%><color=#566458>이번 훈련이 끝날 때 성장량 +" + Mathf.RoundToInt(b.trainAssistBonus * 100f)
                        + "% (같이 한 날 x " + hh.trainAssist + "). " + b.trainAssistMinutes + "분이 지났다.</color></size>");
                }, ModalStyle.Primary, !done));
                n++;
            }
            opts.Add(new ModalAction("그만두기", null));
            dialogue.Show("", "어느 말과 같이 훈련할까?\n<size=80%><color=#566458>같이 하면 그 훈련이 끝날 때 오르는 능력치가 하루마다 +" + Mathf.RoundToInt(b.trainAssistBonus * 100f) + "%. 안 해도 평소만큼은 올라요.</color></size>", opts.ToArray());
        }

        // ===== 방목장 건초 =====
        private void AskPastureHay()
        {
            var g = Game;
            var b = g.Data.balance;
            if (g.PastureFedToday) { dialogue.Show("", "오늘은 이미 건초를 나눠 줬다. 말들이 배부르게 풀을 뜯고 있다."); return; }
            dialogue.Show("", "건초 더미가 쌓여 있다. 말들에게 나눠 줄까?\n<size=80%><color=#566458>하루 한 번, 모든 말 컨디션 +" + b.pastureFeedCondition.ToString("0") + ", 피로 -" + b.pastureFeedFatigue.ToString("0") + "</color></size>",
                new ModalAction("건초 나눠 주기", () =>
                {
                    if (!g.FeedPasture()) return;
                    audioManager.PlaySfx(SfxId.Neigh, 0.6f);
                    dialogue.Show("", "말들이 우르르 몰려와 건초를 먹는다.");
                }, ModalStyle.Primary),
                new ModalAction("그만두기", null));
        }

        // ===== 집 책상 =====
        private void AskHomeDesk()
        {
            var g = Game;
            string preview = string.IsNullOrEmpty(g.State.memo) ? "(빈 메모장)" : g.State.memo.Length > 60 ? g.State.memo.Substring(0, 60) + "..." : g.State.memo;
            int owned = 0;
            for (int i = 0; i < RanchGame.FurnitureShopCount; i++) owned += g.FurnitureOwned(i);
            dialogue.Show("", "아버지가 쓰던 낡은 책상이다. 메모장이 놓여 있다.\n<size=80%><color=#566458>" + preview + "</color></size>",
                new ModalAction("메모 쓰기", OpenMemo, ModalStyle.Primary),
                new ModalAction("집 꾸미기 (가방에 가구 " + owned + "개)", StartDecorating),
                new ModalAction("그만두기", null));
        }

        private void StartDecorating()
        {
            if (Decor == null) { toast.Show("씬을 다시 생성해 주세요 (Tools > HorseRanch > 전체 자동 생성)", true); return; }
            decorating = true;
            dialogue.Show("집 꾸미기", "빈 바닥을 바라보고 E를 누르면 가구를 놓고, 놓은 가구를 바라보고 E를 누르면 가방으로 치워요.\n<size=80%><color=#566458>Esc를 누르면 꾸미기를 끝냅니다. 가구는 마을 가구점에서 살 수 있어요.</color></size>");
        }

        /// <summary>PlayerController: 바라보는 칸에 상호작용 대상이 없을 때의 안내</summary>
        public string EmptyPrompt(Vector2Int cell)
        {
            if (Game == null) return null;
            // 방목장 · 훈련장의 내 말: 이름 + 타기
            PaddockHorses.Mode mode;
            var horse = RanchHorseAt(cell, out mode);
            if (horse != null)
            {
                if (Game.RidingHorse != null) return "「" + horse.name + "」 (내 말)";
                return "「" + horse.name + "」 " + (mode == PaddockHorses.Mode.Training ? "타고 같이 훈련하기" : "타기");
            }
            if (Decor == null || !Decor.Contains(cell)) return null;
            var l = Decor.ToLocal(cell);
            int i = Game.PlacedAt(l.x, l.y);
            if (decorating) return i >= 0 ? "가구 치우기 (" + RanchGame.FurnitureNames[Game.State.placedFurniture[i].id] + ")" : "가구 놓기";
            return i >= 0 ? RanchGame.FurnitureUseLabel(Game.State.placedFurniture[i].id) : null;   // 놓은 가구 쓰기
        }

        private PaddockHorses[] ranchHorses;

        /// <summary>그 칸에 서 있는 방목장 · 훈련장의 내 말</summary>
        private HorseData RanchHorseAt(Vector2Int cell, out PaddockHorses.Mode mode)
        {
            mode = PaddockHorses.Mode.Pasture;
            if (ranchHorses == null || ranchHorses.Length == 0) ranchHorses = FindObjectsByType<PaddockHorses>(FindObjectsSortMode.None);
            foreach (var r in ranchHorses)
            {
                if (r == null) continue;
                var h = r.HorseAt(cell);
                if (h != null) { mode = r.HorseMode; return h; }
            }
            return null;
        }

        /// <summary>PlayerController: 대상이 없는 칸에서 E (집 꾸미기)</summary>
        public void InteractEmpty(Vector2Int cell)
        {
            var g = Game;
            if (g == null) return;
            PaddockHorses.Mode mode;
            var horse = RanchHorseAt(cell, out mode);
            if (horse != null) { RideRanchHorse(horse, mode); return; }
            if (Decor == null || !Decor.Contains(cell)) return;
            if (!decorating) { UseFurniture(cell); return; }
            var l = Decor.ToLocal(cell);
            if (g.PlacedAt(l.x, l.y) >= 0)
            {
                if (g.RemoveFurniture(l.x, l.y)) audioManager.PlaySfx(SfxId.Click);
                return;
            }
            AskPlaceFurniture(cell, 0);
        }

        private void AskPlaceFurniture(Vector2Int cell, int page)
        {
            var g = Game;
            var have = new List<int>();
            for (int i = 0; i < RanchGame.FurnitureShopCount; i++) if (g.FurnitureOwned(i) > 0) have.Add(i);
            if (have.Count == 0) { toast.Show("가방에 가구가 없어요. 마을 가구점에서 사 오세요", false); return; }
            const int per = 4;
            int pages = (have.Count + per - 1) / per;
            page = Mathf.Clamp(page, 0, pages - 1);
            var opts = new List<ModalAction>();
            for (int k = page * per; k < Mathf.Min(have.Count, page * per + per); k++)
            {
                int id = have[k];
                opts.Add(new ModalAction(RanchGame.FurnitureNames[id] + " (" + g.FurnitureOwned(id) + "개)", () =>
                {
                    string why;
                    if (!Decor.CanPlace(cell, id, out why)) { toast.Show(why, false); return; }
                    var l = Decor.ToLocal(cell);
                    if (g.PlaceFurniture(id, l.x, l.y)) audioManager.PlaySfx(SfxId.Click);
                }, ModalStyle.Primary));
            }
            if (pages > 1) opts.Add(new ModalAction("다음 쪽 (" + (page + 1) + "/" + pages + ")", () => AskPlaceFurniture(cell, (page + 1) % pages)));
            opts.Add(new ModalAction("그만두기", null));
            dialogue.Show("집 꾸미기", "어떤 가구를 놓을까?", opts.ToArray());
        }

        // ===== 가구점 =====
        private void AskFurnitureShop(string name, int page)
        {
            var g = Game;
            const int per = 4;
            int pages = (RanchGame.FurnitureShopCount + per - 1) / per;
            var body = new StringBuilder("집을 꾸밀 가구를 골라 보세요. 산 가구는 집 책상에서 '집 꾸미기'로 놓을 수 있어요.\n");
            var opts = new List<ModalAction>();
            for (int id = page * per; id < Mathf.Min(RanchGame.FurnitureShopCount, page * per + per); id++)
            {
                int fid = id;
                int price = RanchGame.FurniturePrices[id];
                body.Append(RanchGame.FurnitureNames[id]).Append("  <color=#2A6A3D>").Append(RanchGame.Gold(price)).Append("</color>")
                    .Append(g.FurnitureOwned(id) > 0 ? "  <color=#566458>(가방에 " + g.FurnitureOwned(id) + "개)</color>" : "").Append('\n');
                opts.Add(new ModalAction(RanchGame.FurnitureNames[id] + " 사기", () =>
                {
                    if (g.BuyFurniture(fid)) audioManager.PlaySfx(SfxId.Coin);
                    AskFurnitureShop(name, page);
                }, ModalStyle.Primary, g.State.gold >= price));
            }
            opts.Add(new ModalAction("다음 쪽 (" + (page + 1) + "/" + pages + ")", () => AskFurnitureShop(name, (page + 1) % pages)));
            opts.Add(new ModalAction("나가기", null));
            dialogue.Show(name, body.ToString(), opts.ToArray());
        }

        // ===== 메모장 (TMP 입력칸, 실행 중에 만들어 씀) =====
        private void OpenMemo()
        {
            if (memoRoot == null) BuildMemo();
            memoInput.text = Game.State.memo ?? "";
            memoRoot.SetActive(true);
            memoInput.Select();
            memoInput.ActivateInputField();
        }

        private void CloseMemo()
        {
            if (!MemoOpen) return;
            Game.SaveMemo(memoInput.text);
            memoInput.DeactivateInputField();
            memoRoot.SetActive(false);
            toast.Show("메모를 저장했다", false);
        }

        private void BuildMemo()
        {
            var parent = dialogue.transform.parent;
            var font = dialogue.GetComponentInChildren<TMP_Text>(true).font;
            memoRoot = new GameObject("MemoView", typeof(RectTransform), typeof(Image));
            var rt = memoRoot.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            memoRoot.GetComponent<Image>().color = UITheme.Dim;

            // 종이 (가운데 고정 크기: Canvas Scaler 1920x1080 기준)
            var paper = NewUi("Paper", rt, new Vector2(900f, 640f), Vector2.zero);
            paper.gameObject.AddComponent<Image>().color = new Color(0.98f, 0.96f, 0.88f);
            var title = NewLabel("Title", paper, font, "메모장", 30f, new Vector2(0f, 282f), new Vector2(820f, 50f));
            title.fontStyle = FontStyles.Bold;
            NewLabel("Hint", paper, font, "Esc 또는 닫기 버튼으로 저장하고 닫기 (" + RanchGame.MemoMax + "자까지)", 18f, new Vector2(0f, -290f), new Vector2(820f, 30f)).color = UITheme.Mute;

            var box = NewUi("Input", paper, new Vector2(820f, 470f), new Vector2(0f, 0f));
            box.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 0.96f);
            var area = NewUi("TextArea", box, new Vector2(790f, 450f), Vector2.zero);
            area.gameObject.AddComponent<RectMask2D>();
            var text = NewLabel("Text", area, font, "", 24f, Vector2.zero, new Vector2(790f, 450f));
            text.alignment = TextAlignmentOptions.TopLeft;
            var ph = NewLabel("Placeholder", area, font, "목표, 말 이름, 눈여겨본 경주 등을 적어 두세요.", 24f, Vector2.zero, new Vector2(790f, 450f));
            ph.alignment = TextAlignmentOptions.TopLeft;
            ph.color = new Color(0.55f, 0.55f, 0.5f);
            memoInput = box.gameObject.AddComponent<TMP_InputField>();
            memoInput.textViewport = area;
            memoInput.textComponent = text;
            memoInput.placeholder = ph;
            memoInput.lineType = TMP_InputField.LineType.MultiLineNewline;
            memoInput.characterLimit = RanchGame.MemoMax;

            var close = NewUi("Close", paper, new Vector2(160f, 50f), new Vector2(350f, 282f));
            close.gameObject.AddComponent<Image>().color = UITheme.Turf;
            var btn = close.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(CloseMemo);
            NewLabel("Label", close, font, "닫기", 22f, Vector2.zero, new Vector2(160f, 50f)).color = Color.white;
            memoRoot.SetActive(false);
        }

        private static RectTransform NewUi(string name, Transform parent, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var r = go.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = size; r.anchoredPosition = pos;
            return r;
        }

        private static TextMeshProUGUI NewLabel(string name, Transform parent, TMP_FontAsset font, string s, float size, Vector2 pos, Vector2 box)
        {
            var r = NewUi(name, parent, box, pos);
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font; t.text = s; t.fontSize = size; t.color = UITheme.Ink;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Update에서: 메모장 · 집 꾸미기 Esc 처리 (true = 이번 프레임 처리함)</summary>
        private NpcController asideNpc;   // 방금 말을 건 NPC: 대화가 끝나면 바로 옆 칸으로 비켜섬 (길 막기 방지)

        private bool UpdateRanch2()
        {
            if (asideNpc != null && !dialogue.IsOpen && openWindow < 0 && !CardOpen)
            {
                if (asideNpc.isActiveAndEnabled) asideNpc.StepAside(player.Mover.Cell);
                asideNpc = null;
            }
            if (CardOpen)
            {
                AnimateCard();
                if (GameInput.Cancel || GameInput.Interact) CloseCard();
                return true;
            }
            if (MemoOpen)
            {
                if (GameInput.Cancel) CloseMemo();
                return true;
            }
            UpdateTrainingRide();
            if (decorating)
            {
                if (currentArea != "우리 집") { decorating = false; return false; }
                if (GameInput.Cancel && !dialogue.IsOpen) { decorating = false; toast.Show("집 꾸미기 끝", false); return true; }
            }
            return false;
        }
    
        // ===== 방목장 · 훈련장 말 타기 =====
        private void RideRanchHorse(HorseData h, PaddockHorses.Mode mode)
        {
            var g = Game;
            if (g.RidingHorse != null) { toast.Show("이미 말을 타고 있다 (R로 내리기)", false); return; }
            if (mode == PaddockHorses.Mode.Training)
            {
                if (!g.StartTrainingRide(h.id)) return;
                audioManager.PlaySfx(SfxId.Neigh);
                lapQ = -1; lapSteps = 0; lapDir = 0;
                var b = g.Data.balance;
                toast.Show(g.AssistedToday(h) ? "「" + h.name + "」에 올라탔다. 오늘 같이 훈련은 이미 했다"
                    : "「" + h.name + "」에 올라탔다! 흙 트랙을 " + b.trainAssistLaps + "바퀴 돌면 같이 훈련 (R 내리기)", true);
                return;
            }
            GetOn(h);
        }

        // 트랙 바퀴 판정: 훈련장 가운데를 기준으로 4분면을 한 방향으로 차례로 지나면 1바퀴
        private int lapQ = -1, lapSteps, lapDir;
        private static readonly RectInt TrainYard = new RectInt(27, 5, 13, 13);    // 울타리 안 (월드 칸, x27~39 y5~17)
        private static readonly RectInt TrainInfield = new RectInt(29, 7, 9, 9);   // 안쪽 잔디 (x29~37 y7~15)

        private void UpdateTrainingRide()
        {
            var g = Game;
            if (!g.TrainRiding) return;
            var c = player.Mover.Cell;
            bool inYard = currentArea == "목장 마을" && TrainYard.Contains(c);
            if (!inYard)
            {
                g.StopRiding();
                toast.Show("훈련 중인 말은 훈련장에 두고 나왔다", false);
                return;
            }
            if (TrainInfield.Contains(c)) return;   // 잔디 안은 트랙이 아님
            float dx = c.x + 0.5f - 33.5f, dy = c.y + 0.5f - 11.5f;
            int q = dx >= 0 ? (dy >= 0 ? 0 : 3) : (dy >= 0 ? 1 : 2);   // 반시계 방향 번호
            if (lapQ < 0) { lapQ = q; return; }
            if (q == lapQ) return;
            int step = (q - lapQ + 4) % 4;
            lapQ = q;
            if (step == 2) return;                       // 건너뜀 (판정 안 함)
            int dir = step == 1 ? 1 : -1;
            if (lapDir == 0) lapDir = dir;
            if (dir != lapDir) { lapDir = dir; lapSteps = 0; return; }   // 거꾸로 돌면 처음부터
            lapSteps++;
            if (lapSteps < 4) return;
            lapSteps = 0;
            var h = g.RidingHorse;
            if (g.CompleteLap() && h != null)
            {
                audioManager.PlaySfx(SfxId.Cheer, 0.7f);
                var b = g.Data.balance;
                toast.Show("「" + h.name + "」과(와) 같이 훈련 완료! 이번 훈련이 끝날 때 성장량 +" + Mathf.RoundToInt(b.trainAssistBonus * 100f) + "% (" + h.trainAssist + "일째)", true);
            }
        }

        // ===== 집 가구 쓰기 =====
        private bool lampOn;

        private void UseFurniture(Vector2Int cell)
        {
            var g = Game;
            var l = Decor.ToLocal(cell);
            int i = g.PlacedAt(l.x, l.y);
            if (i < 0) return;
            int id = g.State.placedFurniture[i].id;
            if (RanchGame.FurnitureSeat(id))
            {
                if (g.RidingHorse != null) { toast.Show("말에서 내려야 앉을 수 있다 (R)", false); return; }
                player.SitAt(new Vector3(cell.x + 0.5f, cell.y + 0.18f, 0f));
                toast.Show(id == 0 ? "푹신한 소파에 몸을 묻었다. (방향키로 일어나기)" : "흔들의자가 삐걱삐걱 흔들린다. (방향키로 일어나기)", false);
                return;
            }
            switch (id)
            {
                case 1: audioManager.PlaySfx(SfxId.Splash, 0.4f); toast.Show("화분에 물을 줬다. 잎이 반짝인다", false); break;
                case 2: lampOn = !lampOn; audioManager.PlaySfx(SfxId.Click); toast.Show(lampOn ? "스탠드 조명을 켰다. 방이 아늑해졌다" : "조명을 껐다", false); break;
                case 3: dialogue.Show("책장", BookTips[Random.Range(0, BookTips.Length)]); break;
                case 6: dialogue.Show("트로피 진열대", "지금까지 내 말들이 거둔 우승: " + TotalWins() + "번\n<size=80%><color=#566458>트로피는 아버지 것과 나란히 놓여 있다.</color></size>"); break;
                case 7: toast.Show("말 조각상을 반짝반짝 닦았다", false); break;
                case 8: toast.Show("작은 물고기들이 수초 사이를 헤엄친다", false); break;
                case 9: audioManager.PlaySfx(SfxId.Bell, 0.5f); toast.Show("괘종시계: 지금은 " + RanchGame.ClockLabel(g.ClockMinute) + "이다", false); break;
                case 10: toast.Show("이젤에 목장 풍경을 그렸다. 제법 그럴싸하다", false); break;
                case 11: audioManager.PlaySfx(SfxId.Bell, 0.3f); toast.Show("축음기에서 오래된 왈츠가 흘러나온다", false); break;
            }
        }

        private int TotalWins() { int n = 0; foreach (var h in Game.State.horses) n += h.wins; return n; }

        private static readonly string[] BookTips =
        {
            "「말 기르기 입문」: 피로가 70을 넘으면 훈련 효과가 떨어진다고 적혀 있다.",
            "「경주의 과학」: 단거리는 스피드와 반응속도, 장거리는 체력과 지능이 중요하다.",
            "아버지의 일기: \"좋은 말은 사람을 믿을 때 가장 빨리 달린다.\"",
            "「연못의 비밀」: 물수제비는 납작한 돌을 낮게 던져야 멀리 튄다.",
            "「교배 안내서」: 망아지는 부모를 닮지만, 운이 나쁘면 부모보다 못할 수도 있다.",
        };

        // ===== 가구점 진열 가구 바로 사기 =====
        private void AskBuyDisplay(int id)
        {
            var g = Game;
            int price = RanchGame.FurniturePrices[id];
            string use = RanchGame.FurnitureUseLabel(id);
            dialogue.Show("가구점 주인", RanchGame.FurnitureNames[id] + "  <color=#2A6A3D>" + RanchGame.Gold(price) + "</color>\n<size=80%><color=#566458>"
                + (use != null ? "집에 놓으면: " + use : "집에 놓으면 밟고 지나갈 수 있는 장식") + "   (가방에 " + g.FurnitureOwned(id) + "개)</color></size>",
                new ModalAction("사기 (" + RanchGame.Gold(price) + ")", () => { if (g.BuyFurniture(id)) audioManager.PlaySfx(SfxId.Coin); }, ModalStyle.Primary, g.State.gold >= price),
                new ModalAction("그만두기", null));
        }

        // ===== 연못 (마을의 유일한 호수): 물수제비 · 말 씻기기 · 살펴보기 (낚시는 동쪽 강가 낚시터에서만) =====
        private void AskLake(Interactable it)
        {
            var g = Game;
            var b = g.Data.balance;
            var riding = g.RidingHorse;
            var opts = new List<ModalAction>();
            opts.Add(new ModalAction("물수제비 뜨기", () => ThrowStone(), ModalStyle.Primary, !stoneFlying));
            if (riding != null)
                opts.Add(new ModalAction("「" + riding.name + "」 씻기기" + (g.WashedToday(riding) ? " (오늘 함)" : ""), () =>
                {
                    if (!g.WashHorse()) return;
                    audioManager.PlaySfx(SfxId.Splash);
                    dialogue.Show("연못", "「" + riding.name + "」이(가) 시원한 물에 몸을 담그고 기분 좋게 투레질한다.\n<size=80%><color=#566458>컨디션 +" + b.lakeWashCondition.ToString("0") + ", 피로 -" + b.lakeWashFatigue.ToString("0") + ", 친밀도 +1</color></size>");
                }, ModalStyle.Normal, !g.WashedToday(riding)));
            opts.Add(new ModalAction("물속 살펴보기", () => AskSearch(it)));
            opts.Add(new ModalAction("그만두기", null));
            dialogue.Show("연못", "맑은 연못이다. 오리가 떠다니고 물결이 잔잔하다.\n<size=80%><color=#566458>물수제비 최고 기록: " + g.State.skipRecord + "번 (던진 횟수 " + g.State.skipThrows + "번)"
                + (riding == null ? "  /  말을 타고 오면 씻길 수 있어요" : "") + "\n낚시는 동쪽 강가 낚시터에서 할 수 있어요.</color></size>", opts.ToArray());
        }

        // ----- 물수제비: 돌이 물 위를 통통 튀고 물결이 퍼지는 연출 -----
        private bool stoneFlying;
        private Sprite stoneSprite, rippleSprite, splashSprite;

        private void ThrowStone()
        {
            if (stoneFlying) return;
            bool record;
            int n = Game.SkipStone(out record);
            StartCoroutine(StoneRoutine(n, record));
        }

        private System.Collections.IEnumerator StoneRoutine(int n, bool record)
        {
            stoneFlying = true;
            EnsureStoneSprites();
            Vector2 dir = player.Mover.Facing;
            if (dir == Vector2.zero) dir = Vector2.up;
            Vector3 pos = player.transform.position + new Vector3(dir.x * 0.4f, 0.55f + dir.y * 0.2f, 0f);
            var stone = new GameObject("SkipStone").AddComponent<SpriteRenderer>();
            stone.sprite = stoneSprite;
            stone.sortingOrder = 30000;
            audioManager.PlaySfx(SfxId.Cast, 0.5f);
            float waterY = pos.y - 0.45f;   // 물 위 높이 (발밑 기준으로 살짝 아래)
            Vector3 start = pos;
            float hop = 1.1f, height = 0.75f, dur = 0.34f;
            for (int i = 0; i <= n; i++)
            {
                // 한 번 날아서 물에 닿기 (마지막은 가라앉기)
                Vector3 land = new Vector3(start.x + dir.x * hop, (dir.y != 0f ? start.y + dir.y * hop : waterY), 0f);
                if (i == 0 && dir.y == 0f) land.y = waterY;
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime / dur;
                    float u = Mathf.Clamp01(t);
                    var p = Vector3.Lerp(start, land, u);
                    p.y += Mathf.Sin(u * Mathf.PI) * height;
                    stone.transform.position = p;
                    stone.transform.Rotate(0f, 0f, 900f * Time.deltaTime);
                    yield return null;
                }
                if (i == n) break;
                SpawnRipple(land, 1f - i * 0.05f);
                audioManager.PlaySfx(SfxId.Splash, Mathf.Max(0.15f, 0.55f - i * 0.04f));
                start = land;
                hop *= 0.8f; height *= 0.72f; dur = Mathf.Max(0.12f, dur * 0.85f);
            }
            // 마지막: 퐁당 가라앉음
            SpawnRipple(stone.transform.position, 1.3f, true);
            audioManager.PlaySfx(SfxId.Splash, 0.6f);
            Destroy(stone.gameObject);
            yield return new WaitForSeconds(0.35f);
            stoneFlying = false;
            string msg = "<b>" + n + "번</b> 튀었다!" + (record ? "  <color=#B8860B>새 기록!</color>" : "");
            dialogue.Show("물수제비", msg + "\n<size=80%><color=#566458>최고 기록 " + Game.State.skipRecord + "번 / 던진 횟수 " + Game.State.skipThrows + "번</color></size>",
                new ModalAction("한 번 더 던지기", ThrowStone, ModalStyle.Primary),
                new ModalAction("그만두기", null));
        }

        private void SpawnRipple(Vector3 at, float scale, bool big = false)
        {
            var go = new GameObject("Ripple");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = rippleSprite; sr.sortingOrder = 29990;
            go.transform.position = at;
            var sp = new GameObject("Splash").AddComponent<SpriteRenderer>();
            sp.sprite = splashSprite; sp.sortingOrder = 29995;
            sp.transform.position = at + new Vector3(0f, 0.08f, 0f);
            StartCoroutine(RippleRoutine(sr, sp, scale * (big ? 1.4f : 1f)));
        }

        private System.Collections.IEnumerator RippleRoutine(SpriteRenderer ring, SpriteRenderer splash, float scale)
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.8f;
                float u = Mathf.Clamp01(t);
                ring.transform.localScale = new Vector3(0.3f + u * 1.4f, 0.3f + u * 1.4f, 1f) * scale;
                ring.color = new Color(1f, 1f, 1f, 1f - u);
                splash.transform.localScale = Vector3.one * scale * (0.6f + u * 0.6f);
                splash.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - u * 2.2f));
                splash.transform.position += new Vector3(0f, Time.deltaTime * 0.4f, 0f);
                yield return null;
            }
            Destroy(ring.gameObject); Destroy(splash.gameObject);
        }

        /// <summary>돌 · 물결 고리 · 물보라 그림을 실행 중에 만든다 (32px = 1칸)</summary>
        private void EnsureStoneSprites()
        {
            if (stoneSprite != null) return;
            stoneSprite = MakeSprite(10, 7, (x, y) =>
            {
                float dx = (x - 4.5f) / 5f, dy = (y - 3f) / 3.5f; float d = dx * dx + dy * dy;
                return d > 1f ? Color.clear : d > 0.65f ? new Color(0.25f, 0.24f, 0.24f) : y > 3 ? new Color(0.72f, 0.72f, 0.7f) : new Color(0.55f, 0.55f, 0.53f);
            });
            rippleSprite = MakeSprite(24, 10, (x, y) =>
            {
                float dx = (x - 11.5f) / 12f, dy = (y - 4.5f) / 5f; float d = Mathf.Sqrt(dx * dx + dy * dy);
                return d > 0.78f && d < 1f ? new Color(0.9f, 0.97f, 1f, 0.95f) : Color.clear;
            });
            splashSprite = MakeSprite(12, 10, (x, y) =>
            {
                bool drop = (x == 2 && y >= 4 && y <= 6) || (x == 5 && y >= 5) || (x == 6 && y >= 6) || (x == 9 && y >= 3 && y <= 6) || (y <= 2 && x >= 3 && x <= 8);
                return drop ? new Color(0.85f, 0.95f, 1f, 0.95f) : Color.clear;
            });
        }

        private static Sprite MakeSprite(int w, int h, System.Func<int, int, Color> pix)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) tex.SetPixel(x, y, pix(x, y));
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
        }

        // ===== 강가 낚시점 (낚싯대 · 미끼) =====
        private void AskFishShop(string name)
        {
            var g = Game;
            string bait = g.ActiveBait >= 0 ? RanchGame.BaitNames[g.ActiveBait] + " (" + g.State.bait[g.ActiveBait] + "개)" : "안 씀";
            dialogue.Show(name, "어서 와! 좋은 낚싯대에 좋은 미끼면 귀한 녀석도 걸려들지.\n<size=80%><color=#566458>내 낚싯대: " + RanchGame.RodNames[g.State.fishRod] + "   /   미끼: " + bait
                + "   /   도감 " + g.FishSpeciesSeen + "/" + (RanchGame.FishNames.Length - 1) + "종</color></size>",
                new ModalAction("낚싯대 사기", () => AskRods(name), ModalStyle.Primary),
                new ModalAction("미끼 사기", () => AskBaitShop(name)),
                new ModalAction("쓸 미끼 고르기", () => AskBaitSelect(name)),
                new ModalAction("물고기 도감 보기", () => ShowFishBook(name)),
                new ModalAction("나가기", null));
        }

        private void AskRods(string name)
        {
            var g = Game;
            var opts = new List<ModalAction>();
            for (int r = 1; r < RanchGame.RodNames.Length; r++)
            {
                int rod = r;
                bool owned = g.State.fishRod >= rod;
                opts.Add(new ModalAction(RanchGame.RodNames[rod] + (owned ? " (가지고 있음)" : " " + RanchGame.Gold(RanchGame.RodPrices[rod])), () =>
                {
                    if (g.BuyRod(rod)) { audioManager.PlaySfx(SfxId.Coin); toast.Show(RanchGame.RodNames[rod] + " 구매! " + RanchGame.RodEffect(rod), true); }
                    AskRods(name);
                }, ModalStyle.Primary, !owned && g.State.gold >= RanchGame.RodPrices[rod]));
            }
            opts.Add(new ModalAction("돌아가기", () => AskFishShop(name)));
            dialogue.Show(name, "낚싯대마다 잘 걸리는 물고기가 달라.\n<size=80%><color=#566458>일반: " + RanchGame.RodEffect(1) + "\n중급: " + RanchGame.RodEffect(2) + "\n고급: " + RanchGame.RodEffect(3) + "</color></size>", opts.ToArray());
        }

        private void AskBaitShop(string name)
        {
            var g = Game;
            var opts = new List<ModalAction>();
            for (int b = 0; b < RanchGame.BaitNames.Length; b++)
            {
                int bt = b;
                opts.Add(new ModalAction(RanchGame.BaitNames[bt] + " " + RanchGame.BaitPack + "개 " + RanchGame.Gold(RanchGame.BaitPackPrices[bt]) + " (가진 것 " + g.State.bait[bt] + ")", () =>
                {
                    if (g.BuyBait(bt)) audioManager.PlaySfx(SfxId.Coin);
                    AskBaitShop(name);
                }, ModalStyle.Primary, g.State.gold >= RanchGame.BaitPackPrices[bt]));
            }
            opts.Add(new ModalAction("돌아가기", () => AskFishShop(name)));
            dialogue.Show(name, "미끼는 한 번 던질 때마다 하나씩 써.\n<size=80%><color=#566458>떡밥: " + RanchGame.BaitEffect(0) + " / 지렁이: " + RanchGame.BaitEffect(1) + " / 새우 미끼: " + RanchGame.BaitEffect(2) + "</color></size>", opts.ToArray());
        }

        private void AskBaitSelect(string name)
        {
            var g = Game;
            var opts = new List<ModalAction>();
            opts.Add(new ModalAction("미끼 안 쓰기" + (g.State.baitSel < 0 ? " (지금)" : ""), () => { g.SelectBait(-1); AskFishShop(name); }));
            for (int b = 0; b < RanchGame.BaitNames.Length; b++)
            {
                int bt = b;
                opts.Add(new ModalAction(RanchGame.BaitNames[bt] + " (" + g.State.bait[bt] + "개)" + (g.State.baitSel == bt ? " (지금)" : ""), () => { g.SelectBait(bt); AskFishShop(name); }, ModalStyle.Normal, g.State.bait[bt] > 0));
            }
            opts.Add(new ModalAction("돌아가기", () => AskFishShop(name)));
            dialogue.Show(name, "어떤 미끼를 쓸까?", opts.ToArray());
        }

        private void ShowFishBook(string name)
        {
            var g = Game;
            var sb = new StringBuilder();
            for (int i = 1; i < RanchGame.FishNames.Length; i++)
            {
                bool seen = g.FishSeen(i);
                int tier = RanchGame.FishTier[i];
                string col = tier == 4 ? "#B8860B" : tier == 3 ? "#7A3FA0" : "#3A4A3C";
                sb.Append(seen ? "<color=" + col + ">" + RanchGame.FishNames[i] + "</color>" : "<color=#9AA39A>???</color>")
                  .Append("<size=75%><color=#566458> ").Append(RanchGame.FishTierNames[tier]).Append("</color></size>")
                  .Append(i % 4 == 0 ? "\n" : "   ");
            }
            dialogue.Show(name, "<size=85%>" + sb + "</size>", new ModalAction("돌아가기", () => AskFishShop(name)));
        }

        // ===== 업적 카드 팝업: 달성하면 카드 그림 + 내용 + 보상. Esc 또는 아무 곳이나 누르면 닫힘 =====
        private GameObject cardRoot;
        private Image cardImage;
        private RectTransform cardRt;
        private TextMeshProUGUI cardHeader, cardName, cardCategory, cardDesc, cardReward;
        private readonly Queue<KeyValuePair<AchievementDefinition, bool>> cardQueue = new Queue<KeyValuePair<AchievementDefinition, bool>>();
        private float cardAnim = -1f;
        private int cardOpenFrame;
        private bool CardOpen { get { return cardRoot != null && cardRoot.activeSelf; } }

        public void Toast(string message) { toast.Show(message, false); }

        /// <summary>업적 카드 보여 주기 (justUnlocked = 방금 달성)</summary>
        public void ShowAchievementCard(AchievementDefinition a, bool justUnlocked)
        {
            if (a == null) return;
            if (CardOpen) { cardQueue.Enqueue(new KeyValuePair<AchievementDefinition, bool>(a, justUnlocked)); return; }
            if (cardRoot == null) BuildCardPopup();
            var view = windows[(int)WindowId.Achievements].GetComponentInChildren<AchievementView>(true);
            var sprite = view != null ? view.CardSprite(a.id) : null;
            cardImage.sprite = sprite;
            cardImage.color = sprite != null ? Color.white : new Color(0.3f, 0.28f, 0.26f);
            cardHeader.text = justUnlocked ? "업적 달성!" : "업적 카드";
            cardName.text = a.displayName;
            cardCategory.text = RanchGame.CategoryNames[(int)RanchGame.CategoryOf(a.id)] + " 업적";
            cardDesc.text = a.description;
            cardReward.text = "보상: " + a.rewardText + (justUnlocked ? "  <color=#2A6A3D>(받음)</color>" : "");
            cardRoot.transform.SetAsLastSibling();
            cardRoot.SetActive(true);
            cardAnim = 0f;
            cardOpenFrame = Time.frameCount;
            if (justUnlocked) audioManager.PlaySfx(SfxId.Fanfare);
        }

        private void CloseCard()
        {
            if (!CardOpen || Time.frameCount <= cardOpenFrame + 1) return;
            cardRoot.SetActive(false);
            if (cardQueue.Count > 0) { var n = cardQueue.Dequeue(); ShowAchievementCard(n.Key, n.Value); }
        }

        private void BuildCardPopup()
        {
            var parent = dialogue.transform.parent;
            var font = dialogue.GetComponentInChildren<TMP_Text>(true).font;
            cardRoot = new GameObject("AchievementCardPopup", typeof(RectTransform), typeof(Image), typeof(Button));
            var rt = cardRoot.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var dim = cardRoot.GetComponent<Image>();
            dim.color = new Color(0.05f, 0.05f, 0.08f, 0.82f);
            cardRoot.GetComponent<Button>().onClick.AddListener(CloseCard);   // 아무 곳이나 누르면 닫힘

            // 카드 그림 (450 x 630, 왼쪽)
            cardRt = NewUi("Card", rt, new Vector2(450f, 630f), new Vector2(-300f, 0f));
            cardImage = cardRt.gameObject.AddComponent<Image>();
            cardImage.preserveAspect = true; cardImage.raycastTarget = false;
            // 글 (오른쪽)
            cardHeader = NewLabel("Header", rt, font, "업적 달성!", 54f, new Vector2(330f, 220f), new Vector2(720f, 80f));
            cardHeader.color = new Color(1f, 0.82f, 0.35f); cardHeader.fontStyle = FontStyles.Bold;
            cardName = NewLabel("Name", rt, font, "", 64f, new Vector2(330f, 120f), new Vector2(720f, 90f));
            cardName.color = Color.white; cardName.fontStyle = FontStyles.Bold;
            cardCategory = NewLabel("Category", rt, font, "", 28f, new Vector2(330f, 50f), new Vector2(720f, 40f));
            cardCategory.color = new Color(0.75f, 0.8f, 0.85f);
            cardDesc = NewLabel("Desc", rt, font, "", 32f, new Vector2(330f, -40f), new Vector2(720f, 110f));
            cardDesc.color = new Color(0.93f, 0.93f, 0.9f);
            cardReward = NewLabel("Reward", rt, font, "", 32f, new Vector2(330f, -150f), new Vector2(720f, 90f));
            cardReward.color = new Color(1f, 0.85f, 0.45f);
            var hint = NewLabel("Hint", rt, font, "Esc를 누르거나 아무 곳이나 클릭하면 닫혀요", 24f, new Vector2(0f, -440f), new Vector2(1200f, 40f));
            hint.color = new Color(0.7f, 0.7f, 0.72f);
            cardRoot.SetActive(false);
        }

        private void AnimateCard()
        {
            if (cardAnim < 0f || cardRt == null) return;
            cardAnim += Time.unscaledDeltaTime / 0.45f;
            float u = Mathf.Clamp01(cardAnim);
            float e = 1f + 2.2f * Mathf.Pow(u - 1f, 3) + 1.2f * Mathf.Pow(u - 1f, 2);   // 살짝 튀어나오는 easing
            cardRt.localScale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1f, e);
            cardRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-8f, 0f, u));
            if (u >= 1f) cardAnim = -1f;
        }
    }
}
