using System.Collections.Generic;
using KKAPI;
using KKAPI.MainGame;
using KKAPI.Maker;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WardrobeRelay
{
    internal sealed class Targets
    {
        internal Context Mode;
        internal Object Owner;
        internal ChaControl Focus;
        internal readonly List<ChaControl> People = new List<ChaControl>();

        internal static bool Busy => GameAPI.GameBeingSaved || SceneApi.GetIsNowLoading() ||
            SceneApi.GetIsNowLoadingFade() || SceneApi.GetIsOverlap() || SceneApi.GetAddSceneName() == "Config";

        internal static bool Ready(ChaControl c) => c != null && c.chaFile != null && c.fileStatus != null &&
            c.fileParam != null && c.nowCoordinate != null && c.chaFile.coordinate != null &&
            c.fileStatus.coordinateType >= 0 && c.fileStatus.coordinateType < c.chaFile.coordinate.Length &&
            c.chaFile.coordinate[c.fileStatus.coordinateType] != null && c.nowCoordinate.clothes?.parts?.Length >= 2 &&
            c.fileStatus.clothesState?.Length > 0 && c.fileStatus.showAccessory != null && c.infoAccessory != null &&
            c.infoClothes?.Length >= 2 && c.fileFace?.shapeValueFace != null &&
            c.loadEnd && c.GetActiveTop();

        private void Add(ChaControl c)
        {
            if (Ready(c) && !People.Contains(c)) People.Add(c);
        }

        internal static Targets Scan()
        {
            var result = new Targets();
            bool maker = MakerAPI.InsideMaker;
            var flag = maker ? null : Object.FindObjectOfType<HFlag>();
            var talk = maker || flag != null ? null : GameAPI.GetTalkScene();
            var adv = maker || flag != null || talk != null ? null : GameAPI.GetADVScene();
            bool dialogue = talk != null || (adv != null && adv.Scenario != null && adv.Scenario.currentHeroine != null);
            var action = maker || flag != null || dialogue ? null : GameAPI.GetActionScene();
            result.Mode = Choices.Resolve(maker, flag != null || GameAPI.InsideHScene, dialogue, action != null);
            switch (result.Mode)
            {
                case Context.Maker:
                    if (!MakerAPI.InsideAndLoaded) break;
                    result.Owner = MakerAPI.GetMakerBase();
                    result.Add(MakerAPI.GetCharacterControl());
                    break;
                case Context.Talk:
                    result.Owner = talk != null ? (Object)talk : adv;
                    result.Focus = talk != null ? talk.targetHeroine?.chaCtrl : adv.Scenario.currentHeroine.chaCtrl;
                    result.Add(result.Focus);
                    break;
                case Context.Scene:
                    result.Owner = flag;
                    if (flag == null) break;
                    if (flag.lstHeroine != null)
                        foreach (var person in flag.lstHeroine) result.Add(person?.chaCtrl);
                    result.Add(flag.player?.chaCtrl);
                    break;
                case Context.Campus:
                    result.Owner = action;
                    foreach (var c in Object.FindObjectsOfType<ChaControl>())
                        if (Ready(c) && c.visibleAll) result.Add(c);
                    result.People.Sort((a, b) => a.GetInstanceID().CompareTo(b.GetInstanceID()));
                    break;
            }
            return result;
        }
    }
}
