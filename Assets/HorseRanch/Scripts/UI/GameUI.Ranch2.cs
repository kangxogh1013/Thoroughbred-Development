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
        private bool UpdateRanch2()
        {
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

        // ===== 연못 (마을의 유일한 호수) =====
        private void AskLake(Interactable it)
        {
            var g = Game;
            var b = g.Data.balance;
            var riding = g.RidingHorse;
            var opts = new List<ModalAction>();
            opts.Add(new ModalAction("낚시하기", () =>
            {
                if (g.IsBedtime) { toast.Show("밤이 늦었다. 집에 가서 자자", false); return; }
                OpenWindow(WindowId.Fishing, "연못 낚시");
            }, ModalStyle.Primary));
            opts.Add(new ModalAction("물수제비 뜨기 (오늘 " + g.SkipsLeft + "번 남음)", () => ThrowStone(it), ModalStyle.Normal, g.SkipsLeft > 0));
            if (riding != null)
                opts.Add(new ModalAction("「" + riding.name + "」 씻기기" + (g.WashedToday(riding) ? " (오늘 함)" : ""), () =>
                {
                    if (!g.WashHorse()) return;
                    audioManager.PlaySfx(SfxId.Splash);
                    dialogue.Show("연못", "「" + riding.name + "」이(가) 시원한 물에 몸을 담그고 기분 좋게 투레질한다.\n<size=80%><color=#566458>컨디션 +" + b.lakeWashCondition.ToString("0") + ", 피로 -" + b.lakeWashFatigue.ToString("0") + ", 친밀도 +1</color></size>");
                }, ModalStyle.Normal, !g.WashedToday(riding)));
            opts.Add(new ModalAction("물속 살펴보기", () => AskSearch(it)));
            opts.Add(new ModalAction("그만두기", null));
            dialogue.Show("연못", "맑은 연못이다. 물고기가 튀어 오르고 오리가 떠다닌다.\n<size=80%><color=#566458>물수제비 최고 기록: " + g.State.skipRecord + "번"
                + (riding == null ? "  /  말을 타고 오면 씻길 수 있어요" : "") + "</color></size>", opts.ToArray());
        }

        private void ThrowStone(Interactable it)
        {
            bool record; int reward;
            int n = Game.SkipStone(out record, out reward);
            if (n <= 0) { toast.Show("오늘은 팔이 아프다. 내일 다시 던지자", false); return; }
            audioManager.PlaySfx(SfxId.Splash, 0.6f);
            var sb = new StringBuilder("납작한 돌을 낮게 던졌다... ");
            for (int k = 0; k < n; k++) sb.Append(k == 0 ? "통" : " 통");
            sb.Append("!\n<b>").Append(n).Append("번</b> 튀었다.");
            if (record) sb.Append("  <color=#B8860B>새 기록! +").Append(RanchGame.Gold(reward)).Append("</color>");
            dialogue.Show("물수제비", sb.ToString(),
                new ModalAction("한 번 더 (" + Game.SkipsLeft + "번 남음)", () => ThrowStone(it), ModalStyle.Primary, Game.SkipsLeft > 0),
                new ModalAction("그만두기", null));
        }
}
}
