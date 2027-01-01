using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using UnityEngine;

namespace WardrobeRelay
{
    public sealed partial class Plugin
    {
        private static readonly string Folder = Path.Combine(Paths.ConfigPath, "WardrobeRelay");
        private readonly Dictionary<string, string> _draft = new Dictionary<string, string>();
        private readonly Dictionary<ListInfoBase, string> _assets = new Dictionary<ListInfoBase, string>();
        private string _profile;
        private Names _names;
        private int _editing = -1;
        private ChaControl _editor;
        private GUIStyle _field;
        private Vector2 _editScroll;
        private bool _writeFailed, _readFailed;

        private static string ProfileOf(ChaControl c) => Names.Profile(c.fileParam.fullname, c.sex, c.fileFace.shapeValueFace);
        private static string Outfit(int slot) => "outfit." + (slot + 1);
        private string SlotLabel(int slot) => (_chinese.Value ? Zh : En)[slot];
        private string SlotName(int slot) => _names.Get(Outfit(slot), SlotLabel(slot));

        private string ItemKey(ChaControl c, string role, ListInfoBase item)
        {
            // Sideloader can reassign numeric IDs between game launches.
            string id;
            if (!_assets.TryGetValue(item, out id))
            {
                var asset = item.GetInfo(ChaListDefine.KeyType.MainData);
                if (string.IsNullOrEmpty(asset) || asset == "0" || asset == "p_dummy") asset = item.Name;
                id = Names.Asset(item.GetInfo(ChaListDefine.KeyType.MainAB), asset);
                _assets[item] = id;
            }
            return Names.Item(c.fileStatus.coordinateType, role, id);
        }

        private string Garment(int i) => (_chinese.Value ? PartsZh : PartsEn)[i];
        private static readonly string[] PartsZh = { "上衣", "下装", "内搭", "内衬", "手套", "裤袜", "袜子", "室内鞋", "室外鞋" };
        private static readonly string[] PartsEn = { "Top", "Bottom", "Inner top", "Inner bottom", "Gloves", "Tights", "Socks", "Indoor shoes", "Outdoor shoes" };
        private string OptionLabel(int kind, int opt) => Garment(kind) + T("部件 ", " option ") + (opt + 1);
        private string OptionKey(ChaControl c, int kind, int opt) => ItemKey(c, "part" + kind + "-" + opt, c.infoClothes[kind]);
        private string AccessoryKey(ChaControl c, int i) => ItemKey(c, "acc" + i, c.infoAccessory[i]);
        private string GarmentKey(ChaControl c, int i) => ItemKey(c, "clothes" + i, c.infoClothes[i]);
        private string VariantKey(ChaControl c, int state) => ItemKey(c, "state" + state, c.infoClothes[0]);
        private string StateLabel(int i) => i == 0 ? T("常规", "Normal") : T("变体 / Shift", "Alternate / Shift");

        private void EndEdit()
        {
            _editing = -1;
            _editor = null;
            _draft.Clear();
            _writeFailed = false;
        }

        private void LoadNames(ChaControl c)
        {
            if (!Targets.Ready(c)) { EndEdit(); return; }
            var profile = ProfileOf(c);
            if (_editing >= 0 && (c != _editor || _editing != c.fileStatus.coordinateType || _profile != profile)) EndEdit();
            if (_profile == profile) return;
            try
            {
                _names = new Names(Folder, profile);
                _readFailed = false;
            }
            catch (Exception ex)
            {
                Logger.LogWarning("Could not read local labels: " + ex.Message);
                _names = new Names();
                _readFailed = true;
                _notice = T("名称读取失败", "Names unavailable");
            }
            _profile = profile;
            _assets.Clear();
        }

        private void BeginEdit(ChaControl c)
        {
            if (_readFailed) _profile = null;
            LoadNames(c);
            if (_readFailed) return;
            _editing = c.fileStatus.coordinateType;
            _editor = c;
            _editScroll = Vector2.zero;
        }

        private void SaveNames()
        {
            if (!Targets.Ready(_editor) || _selected != _editor || _editing != _editor.fileStatus.coordinateType ||
                ProfileOf(_editor) != _profile || Targets.Busy) { EndEdit(); return; }
            var live = Targets.Scan();
            if (!ReferenceEquals(_targets.Owner, live.Owner) || !live.People.Contains(_editor)) { EndEdit(); return; }
            try
            {
                var updated = new Names(Folder, _profile);
                foreach (var pair in _draft) updated.Set(pair.Key, pair.Value);
                updated.Save();
                _names = updated;
                _notice = T("名称已保存", "Names saved");
                EndEdit();
            }
            catch (Exception ex)
            {
                _writeFailed = true;
                Logger.LogWarning("Could not save local labels: " + ex.Message);
            }
        }

        private void Field(string key, string label, float width, ref float y)
        {
            string text;
            if (!_draft.TryGetValue(key, out text)) text = _names.Get(key);
            GUI.Label(new Rect(0, y, 117, 28), Fit(Choices.Label(label, 17), 113), _caption);
            GUI.SetNextControlName(key);
            string next = GUI.TextField(new Rect(118, y, width - 199, 28), text, Names.Limit, _field);
            if (Button(new Rect(width - 78, y, 47, 28), T("粘贴", "Paste")))
            {
                var pasted = Names.Clean(GUIUtility.systemCopyBuffer);
                if (pasted.Length > 0) next = pasted;
                GUI.FocusControl(null);
            }
            if (Button(new Rect(width - 28, y, 28, 28), "×")) { next = ""; GUI.FocusControl(null); }
            if (text != next) _draft[key] = next;
            y += 32;
        }

        private void DrawEditor(ChaControl c, float width)
        {
            if (_field == null) _field = new GUIStyle(GUI.skin.textField) { font = _button.font, fontSize = 14,
                richText = false, alignment = TextAnchor.MiddleLeft, wordWrap = false };
            GUI.Label(new Rect(14, 43, width, 30), T("命名  /  ", "Names  /  ") + NameOf(c) + "   ·   #" + (_editing + 1), _title);
            GUI.Label(new Rect(14, 71, width, 25), T("留空恢复默认名。衣物和配饰按当前套装保存。", "Blank = default. Items belong to the current outfit."), _caption);
            var rect = new Rect(14, 102, width, _window.height - 161);
            float w = width - 22;
            int count = Math.Min(c.fileStatus.showAccessory.Length, c.infoAccessory.Length);
            int rows = Wardrobe.Count(c);
            for (int i = 0; i < c.infoClothes.Length && i < PartsEn.Length; i++)
                if (c.infoClothes[i] != null && c.infoClothes[i].Id != 0) rows++;
            if (c.infoClothes[0] != null) rows += 2;
            for (int i = 0; i < 4; i++) if (Wardrobe.HasOption(c, i / 2, i % 2)) rows++;
            for (int i = 0; i < count; i++) if (c.infoAccessory[i] != null) rows++;
            _editScroll = GUI.BeginScrollView(rect, _editScroll, new Rect(0, 0, w, 32 * rows + 90));
            float y = 0;
            GUI.Label(new Rect(0, y, w, 24), T("套装名称", "OUTFITS"), _caption); y += 28;
            for (int i = 0; i < Wardrobe.Count(c); i++) Field(Outfit(i), (i + 1) + "  " + SlotLabel(i), w, ref y);
            GUI.Label(new Rect(0, y, w, 24), T("当前套装  /  衣物和开关", "THIS OUTFIT  /  CLOTHING & CONTROLS"), _caption); y += 28;
            for (int i = 0; i < 4; i++)
                if (Wardrobe.HasOption(c, i / 2, i % 2)) Field(OptionKey(c, i / 2, i % 2), OptionLabel(i / 2, i % 2), w, ref y);
            if (c.infoClothes[0] != null)
                for (int i = 0; i < 2; i++) Field(VariantKey(c, i), StateLabel(i), w, ref y);
            for (int i = 0; i < c.infoClothes.Length && i < PartsEn.Length; i++)
                if (c.infoClothes[i] != null && c.infoClothes[i].Id != 0) Field(GarmentKey(c, i), Garment(i), w, ref y);
            GUI.Label(new Rect(0, y, w, 24), T("当前套装  /  配饰", "THIS OUTFIT  /  ACCESSORIES"), _caption); y += 28;
            for (int i = 0; i < count; i++)
                if (c.infoAccessory[i] != null) Field(AccessoryKey(c, i), (i + 1) + "  " + c.infoAccessory[i].Name, w, ref y);
            GUI.EndScrollView();
            if (Button(new Rect(14, _window.height - 45, 120, 31), T("保存名称", "Save names"), true)) SaveNames();
            if (Button(new Rect(140, _window.height - 45, 84, 31), T("取消", "Cancel"))) EndEdit();
            GUI.Label(new Rect(237, _window.height - 45, width - 225, 31), _writeFailed ? T("写入失败，请重试", "Save failed; retry") : T("仅保存在本机", "Local only"), _caption);
        }
    }
}
