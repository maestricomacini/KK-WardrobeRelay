// In-memory test doubles only. No Unity, game files or saved data needed.
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    class Object
    {
        public static HFlag Scene;
        public static ChaControl[] Campus = Array.Empty<ChaControl>();
        public static T FindObjectOfType<T>() where T : class => Scene as T;
        public static T[] FindObjectsOfType<T>() => Campus as T[];
    }
}

namespace KKAPI
{
    static class SceneApi
    {
        public static bool Loading;
        public static bool GetIsNowLoading() => Loading;
        public static bool GetIsNowLoadingFade() => false;
        public static bool GetIsOverlap() => false;
        public static string GetAddSceneName() => "";
    }
}

namespace KKAPI.MainGame
{
    static class GameAPI
    {
        public static bool GameBeingSaved, InsideHScene;
        public static Dialogue Talk, Adv;
        public static UnityEngine.Object Campus;
        public static Dialogue GetTalkScene() => Talk;
        public static Dialogue GetADVScene() => Adv;
        public static UnityEngine.Object GetActionScene() => Campus;
    }
}

namespace KKAPI.Maker
{
    static class MakerAPI
    {
        public static bool InsideMaker, InsideAndLoaded;
        public static ChaControl Current;
        public static ChaCustom.CustomControl Maker = new ChaCustom.CustomControl();
        public static ChaCustom.CustomControl GetMakerBase() => Maker;
        public static ChaControl GetCharacterControl() => Current;
    }
}

class Person { public ChaControl chaCtrl; }
class Dialogue : UnityEngine.Object
{
    public Dialogue Scenario => this;
    public Person targetHeroine, currentHeroine;
}
class HFlag : UnityEngine.Object
{
    public List<Person> lstHeroine = new List<Person>();
    public Person player;
}
namespace ChaCustom
{
    class CustomControl : UnityEngine.Object
    {
        public CustomControl customCtrl => this;
        public TMPro.TMP_Dropdown ddCoordinate = new TMPro.TMP_Dropdown();
        public bool updateCustomUI;
    }
}
namespace TMPro
{
    class TMP_Dropdown
    {
        public List<int> options = new List<int> { 0, 1, 2, 3, 4, 5, 6 };
        public int value;
    }
}
static class ChaFileDefine
{
    public enum CoordinateType { First }
    public enum ClothesKind { Top }
}
class Part
{
    public bool[] hideOpt = new bool[2];
    public object[] objOpt01 = { new object() }, objOpt02 = Array.Empty<object>();
}
class ChaFileCoordinate
{
    public ChaFileCoordinate clothes => this;
    public Part[] parts = { new Part(), new Part() };
}
class ChaFileControl
{
    public ChaFileCoordinate[] coordinate = Array.ConvertAll(new int[8], _ => new ChaFileCoordinate());
}
class ChaControl : UnityEngine.Object
{
    public int coordinateType, Id;
    public string fileParam = "same name";
    public bool visibleAll = true, loadEnd = true, BackChanged;
    public ChaFileControl chaFile = new ChaFileControl();
    public ChaControl fileStatus => this;
    public ChaControl fileFace => this;
    public float[] shapeValueFace = { .25f };
    public object[] infoClothes = { new object(), new object() };
    public ChaFileCoordinate nowCoordinate = new ChaFileCoordinate();
    public Part[] cusClothesCmp => nowCoordinate.parts;
    public byte[] clothesState = new byte[9];
    public bool[] showAccessory = { true, false };
    public object[] infoAccessory = { new object(), null };
    public int GetInstanceID() => Id;
    public bool GetActiveTop() => true;
    public bool ChangeCoordinateTypeAndReload(ChaFileDefine.CoordinateType type, bool back = true)
    {
        BackChanged = back;
        coordinateType = (int)type;
        nowCoordinate = new ChaFileCoordinate();
        return true;
    }
    public bool IsClothes(int i) => true;
    public bool IsClothesStateType(int i, byte state) => state < 2;
    public void SetClothesState(int i, byte state) => clothesState[i] = state;
    public void SetClothesStateAll(byte s) => Array.Fill(clothesState, s);
    public void SetAccessoryState(int i, bool value) => showAccessory[i] = value;
    public void SetAccessoryStateAll(bool value) => Array.Fill(showAccessory, value);
    public void DrawOption(ChaFileDefine.ClothesKind kind) { }
}
