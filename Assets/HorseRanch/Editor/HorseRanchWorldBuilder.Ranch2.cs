using TMPro;
using UnityEngine;
using static HorseRanch.EditorTools.HorseRanchWorldArt;

namespace HorseRanch.EditorTools
{
    /// <summary>목장 2차 확장 구역: 교배소 실내 · 가구점 · 주민 집 꾸미기</summary>
    public static partial class HorseRanchWorldBuilder
    {
        // =====================================================================
        // 교배소 (22 x 12): 왼쪽 교배실 (수말 + 암말), 오른쪽 육아방 (망아지), 가운데 연구원
        // =====================================================================
        static void BuildBreedBarn()
        {
            var a = NewArea("교배소", BreedO, 22, 12, 'h');
            Walls(a);
            Opening(a, 11, 0);
            // 교배실 울타리 (x2~8, y5~9) / 육아방 울타리 (x13~19, y5~9)
            FenceRect(a, 2, 5, 8, 9);
            FenceRect(a, 13, 5, 19, 9);
            Fill(a, 3, 6, 7, 8, 'g'); Fill(a, 14, 6, 18, 8, 'g');
            var room = Interact(a, "BreedStall", InteractKind.BreedStall, "교배실 (타고 온 말 넣기 · 꺼내기)", null, Cells(a, 3, 5, 7, 5), false, Vector2Int.zero, Vector2Int.zero);
            var nursery = Interact(a, "BreedNursery", InteractKind.BreedNursery, "육아방 (망아지 보기)", null, Cells(a, 14, 5, 18, 5), false, Vector2Int.zero, Vector2Int.zero);

            var pair = new SpriteRenderer[2];
            var pairPlates = new TMP_Text[2];
            for (int i = 0; i < 2; i++)
            {
                var h = new GameObject("BreedHorse_" + i);
                h.transform.SetParent(a.root, false);
                h.transform.position = new Vector3(a.o.x + 4f + i * 2.4f, 6.6f + i * 0.4f, 0f);
                h.transform.localScale = new Vector3(i == 0 ? 0.8f : -0.8f, 0.8f, 1f);
                pair[i] = h.AddComponent<SpriteRenderer>();
                pair[i].sprite = horseArt.gallopA;
                pair[i].sortingOrder = YSort.Order(6.5f);
                HorseShadow(h);
                pairPlates[i] = Sign(a.root, "빈 자리", new Vector3(a.o.x + 4f + i * 2.4f, 8.9f, 0f), 2.2f, YSort.Order(5f), 2.2f);
            }
            var foals = new SpriteRenderer[3];
            var foalPlates = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
            {
                var h = new GameObject("Foal_" + i);
                h.transform.SetParent(a.root, false);
                h.transform.position = new Vector3(a.o.x + 15f + i * 1.6f, 6.4f + (i % 2) * 0.6f, 0f);
                h.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
                foals[i] = h.AddComponent<SpriteRenderer>();
                foals[i].sprite = horseArt.gallopA;
                foals[i].sortingOrder = YSort.Order(6.5f);
                HorseShadow(h);
                foalPlates[i] = Sign(a.root, "", new Vector3(a.o.x + 15f + i * 1.6f, 4.3f + (i % 2) * 0.0f, 0f), 1.7f, YSort.Order(4f), 1.7f);
            }
            var status = Sign(a.root, "수말 + 암말을 데려오세요", new Vector3(a.o.x + 5.5f, 10.3f, 0f), 6f, YSort.Order(1f), 2.6f);
            Sign(a.root, "육아방", new Vector3(a.o.x + 16.5f, 10.3f, 0f), 4f, YSort.Order(1f), 2.6f);
            var view = a.root.gameObject.AddComponent<BreedBarnHorses>();
            view.EditorSetup(runner, pair, pairPlates, foals, foalPlates, status, new[] { horseArt.gallopA, horseArt.gallopB });

            Npc(a, "Breeder", Looks.Breeder, 11, 6, Vector2Int.down, null, InteractKind.Talk, "교배소 연구원",
                "교배할 말을 타고 와서 왼쪽 교배실에 넣어 주세요. 수말 한 마리, 암말 한 마리요.",
                "둘이 모이면 교배료를 받고 시작해요. 이틀 뒤에 망아지가 태어나죠.",
                "망아지는 부모 평균을 닮지만, 운이 나쁘면 부모보다 못할 수도 있어요.",
                "태어난 망아지는 오른쪽 육아방에서 사흘 동안 키운 뒤 마구간으로 보내요.");
            HayAt(a, 20, 8, -1); HayAt(a, 1, 2, -1); HayAt(a, 20, 2, -1);
            Door(a, "Exit", G(a, 11, 0), TownO + new Vector2Int(58, 9), Vector2Int.down);
            Label(a, "교배실", 5, 10); Label(a, "육아방", 16, 10); Label(a, "출구", 11, 1.5f);
            Finish(a);
        }

        // =====================================================================
        // 가구점 (18 x 10): 주인에게 말을 걸어 가구를 산다. 벽 쪽엔 진열 가구
        // =====================================================================
        static void BuildFurnitureShop()
        {
            var a = NewArea("가구점", FurnO, 18, 10, 'w');
            Walls(a);
            Opening(a, 8, 0);
            Fill(a, 7, 2, 10, 3, 'u');
            // 진열 가구 12종: 앞에서 E = 바로 사기, 아래에 가격표
            int[,] show = { { 0, 2, 7 }, { 3, 4, 7 }, { 9, 6, 7 }, { 2, 10, 7 }, { 7, 12, 7 }, { 8, 14, 7 },
                            { 5, 2, 3 }, { 6, 4, 3 }, { 4, 6, 3 }, { 1, 11, 3 }, { 11, 13, 3 }, { 10, 15, 3 } };   // { 가구 번호, x, y }
            for (int i = 0; i < show.GetLength(0); i++)
            {
                int id = show[i, 0], x = show[i, 1], y = show[i, 2];
                var sr = Prop(a, "Show_" + id, furnitureSprites[id], x + 0.5f, y, !RanchGame.FurnitureWalkable(id));
                if (RanchGame.FurnitureWalkable(id)) sr.sortingOrder = YSort.GroundOrder + 20;
                var it = Interact(a, "ShowItem_" + id, InteractKind.FurnitureShop, RanchGame.FurnitureNames[id] + " " + RanchGame.Gold(RanchGame.FurniturePrices[id]) + " (사기)", null,
                    new[] { G(a, x, y) }, false, Vector2Int.zero, Vector2Int.zero);
                it.EditorSetParam(id);
                Sign(a.root, RanchGame.Gold(RanchGame.FurniturePrices[id]), new Vector3(a.o.x + x + 0.5f, y - 0.32f, 0f), 1.6f, YSort.Order(y - 1f) + 10, 2.2f);
            }
            Prop(a, "Plant", furnitureSprites[1], 1.5f, 1, true); Prop(a, "Plant", furnitureSprites[1], 16.5f, 1, true);
            PlaceSprite(a.root, "Frame", furnitureSprites[16], new Vector3(a.o.x + 8.5f, 8.5f, 0f), 8f);
            Npc(a, "FurnitureKeeper", Looks.Auntie, 8, 5, Vector2Int.down, null, InteractKind.FurnitureShop, "가구점 주인",
                "어서 오세요! 집을 꾸밀 가구를 골라 보세요.");
            Door(a, "Exit", G(a, 8, 0), TownO + new Vector2Int(72, 8), Vector2Int.down);
            Label(a, "가구점 주인", 8, 6.5f); Label(a, "출구", 8, 1.5f);
            Finish(a);
        }

        // =====================================================================
        // 낚시점 (14 x 9): 안쪽에 주인. 벽에 낚싯대 걸이, 어항, 미끼 통
        // =====================================================================
        static void BuildFishShop()
        {
            var a = NewArea("낚시점", FishO, 14, 9, 'w');
            Walls(a);
            Opening(a, 7, 0);
            foreach (int x in new[] { 2, 4, 9, 11 }) Prop(a, "RodRack", furnitureSprites[15], x + 0.5f, 6, true);
            Prop(a, "Tank", furnitureSprites[8], 12.5f, 3, true);
            Prop(a, "Tank", furnitureSprites[8], 1.5f, 3, true);
            Prop(a, "Plant", furnitureSprites[1], 1.5f, 1, true); Prop(a, "Plant", furnitureSprites[1], 12.5f, 1, true);
            HayAt(a, 12, 5, -1);
            Prop(a, "Counter", props["table"], 6f, 5, false, 2, 1); BlockRect(a, 6, 5, 7, 5);
            PlaceSprite(a.root, "Frame", furnitureSprites[16], new Vector3(a.o.x + 7f, 7.5f, 0f), 7f);
            // 주인은 계산대 앞에 서 있음 (계산대 뒤면 말을 걸 수 없음)
            Npc(a, "FishShopKeeper", Looks.Town(6), 7, 4, Vector2Int.down, null, InteractKind.FishShop, "낚시점 주인",
                "좋은 낚싯대에 좋은 미끼면 귀한 녀석도 걸려들지.");
            Door(a, "Exit", G(a, 7, 0), TownO + new Vector2Int(88, 24), Vector2Int.down);
            Label(a, "낚시점 주인", 7, 3.2f); Label(a, "출구", 7, 1.5f);
            Finish(a);
        }

        // =====================================================================
        // 주민 집 꾸미기: 주민마다 어울리는 가구 5자리 (2,3) (12,4) (12,6) (8,7) (4,7), -1이면 빈 자리
        // =====================================================================
        static int[] residenceDecor;
        static bool residenceGallery;   // 화가: 벽에 그림 액자
        static readonly Vector2Int[] DecorSpots = { new Vector2Int(2, 3), new Vector2Int(12, 4), new Vector2Int(12, 6), new Vector2Int(8, 7), new Vector2Int(4, 7) };

        static void DecorateResidence(Area a)
        {
            if (residenceDecor != null)
                for (int i = 0; i < DecorSpots.Length && i < residenceDecor.Length; i++)
                {
                    int id = residenceDecor[i];
                    if (id < 0) continue;
                    var c = DecorSpots[i];
                    Prop(a, "Decor_" + id, furnitureSprites[id], c.x + 0.5f, c.y, true);
                }
            if (residenceGallery)
                foreach (int x in new[] { 3, 6, 9 })
                    PlaceSprite(a.root, "WallPainting", furnitureSprites[16], new Vector3(a.o.x + x + 0.5f, a.h - 1.5f, 0f), a.h - 2);
        }
    }
}
