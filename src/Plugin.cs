using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using KKAPI.Maker;
using KKAPI.Utilities;
using UnityEngine;

namespace WardrobeRelay
{
    [BepInPlugin("io.github.maestricomacini.wardroberelay", "Wardrobe Relay", "0.1.0")]
    [BepInDependency("marco.kkapi")]
    [BepInProcess("Koikatu")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private ConfigEntry<KeyboardShortcut> _hotkey;
        private ConfigEntry<bool> _chinese, _launcher;
        private Action _pending;
        private readonly Dictionary<ChaControl, Look> _marks = new Dictionary<ChaControl, Look>();
        private Targets _targets = new Targets();
        private ChaControl _selected;
        private bool _open, _picking, _blocked;
        private float _nextRefresh, _cooldown;
        private Rect _window;
        private Vector2 _scroll;
        private string _notice = "";
        private int _windowId;
        private GUIStyle _title, _caption, _button, _row, _panel;

        private string T(string zh, string en) => _chinese.Value ? zh : en;

        private void Awake()
        {
            _hotkey = Config.Bind("Panel", "Toggle", new KeyboardShortcut(KeyCode.F8, KeyCode.LeftShift),
                "Open or close Wardrobe Relay.");
            _chinese = Config.Bind("Panel", "Chinese", true, "Use Simplified Chinese instead of English.");
            _launcher = Config.Bind("Panel", "Maker button", true, "Show a small launcher in Maker.");
            _windowId = GetInstanceID();
            MakerAPI.MakerExiting += Clear;
            MakerAPI.ReloadCustomInterface += OnLoad;
            Logger.LogInfo("Wardrobe Relay ready: " + _hotkey.Value);
        }

        private void OnDestroy()
        {
            MakerAPI.MakerExiting -= Clear;
            MakerAPI.ReloadCustomInterface -= OnLoad;
        }

        private void OnLoad(object sender, EventArgs e)
        {
            _pending = null;
            _marks.Clear();
            _nextRefresh = 0;
            _notice = "";
        }
        private void Clear(object sender, EventArgs e)
        {
            _open = false;
            OnLoad(sender, e);
            _selected = null;
            _targets = new Targets();
        }

        private void Toggle()
        {
            _open = !_open;
            _pending = null;
            if (!_open) return;
            _notice = "";
            _nextRefresh = 0;
            if (_window.width == 0) _window = new Rect(Math.Max(8, Screen.width * .32f - 420), 70, 416, 540);
        }

        private void Update()
        {
            try
            {
                if (_hotkey.Value.IsDown()) Toggle();
                if (!_open && !(_launcher.Value && MakerAPI.InsideAndLoaded)) return;
                _blocked = Targets.Busy || (MakerAPI.InsideMaker && !MakerAPI.IsInterfaceVisible());
                var pending = _pending;
                _pending = null;
                if (!_open || _blocked) return;
                pending?.Invoke();
                if (Time.unscaledTime < _nextRefresh) return;
                Refresh();
            }
            catch (Exception ex) { Fail(ex); }
        }

        private void Fail(Exception ex)
        {
            _open = false;
            Logger.LogError("Panel closed: " + ex);
        }

        private void Refresh()
        {
            _nextRefresh = Time.unscaledTime + .5f;
            var next = Targets.Scan();
            bool changed = next.Mode != _targets.Mode || !ReferenceEquals(next.Owner, _targets.Owner);
            if (changed)
            {
                _marks.Clear();
                _selected = null;
                _notice = "";
            }
            var old = _selected;
            _selected = Choices.Select(next.People, old, next.Focus);
            if (changed || !ReferenceEquals(old, _selected)) _scroll = Vector2.zero;
            if (changed || _selected == null || (ReferenceEquals(old, null) && _selected != null && _targets.People.Count == 0))
                _picking = _selected == null;
            _targets = next;
            foreach (var key in new List<ChaControl>(_marks.Keys))
                if (key == null || !next.People.Contains(key) || !_marks[key].Matches(key)) _marks.Remove(key);
        }

        // Reload outside IMGUI. Bind each click to one actor, card, outfit and scene.
        private void Act(ChaControl person, Func<bool> edit, bool undo = false)
        {
            var scene = _targets;
            var file = person.chaFile;
            var slot = person.fileStatus.coordinateType;
            var outfit = file.coordinate[slot];
            _pending = () =>
            {
                if (Targets.Ready(person) && ReferenceEquals(scene, _targets) && ReferenceEquals(file, person.chaFile) &&
                    slot == person.fileStatus.coordinateType && ReferenceEquals(outfit, file.coordinate[slot]))
                    Apply(person, edit, undo);
            };
        }

        private void Apply(ChaControl person, Func<bool> edit, bool undo)
        {
            if (Targets.Busy || Time.unscaledTime < _cooldown || !Targets.Ready(person)) return;
            var current = Targets.Scan();
            if (current.Mode != _targets.Mode || !ReferenceEquals(current.Owner, _targets.Owner) ||
                !ReferenceEquals(person, _selected) || !current.People.Contains(person)) return;
            Look mark;
            if (!_marks.TryGetValue(person, out mark) || !mark.Matches(person))
            {
                if (undo) { _marks.Remove(person); return; }
                _marks[person] = new Look(person);
            }
            var ok = edit();
            _notice = ok ? (undo ? T("已还原", "Restored") : T("已应用", "Applied")) : T("不可用", "Unavailable");
            _cooldown = Time.unscaledTime + .25f;
            _nextRefresh = 0;
        }

        private void Styles()
        {
            if (_title != null) return;
            _panel = new GUIStyle(GUIStyle.none);
            _title = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold, richText = false };
            _caption = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = false, alignment = TextAnchor.MiddleLeft };
            _caption.normal.textColor = new Color(.68f, .87f, 1f);
            _button = new GUIStyle(GUIStyle.none) { fontSize = 14, richText = false, wordWrap = false,
                alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip };
            _button.normal.textColor = _button.hover.textColor = _button.active.textColor = Color.white;
            _row = new GUIStyle(_button) { alignment = TextAnchor.MiddleLeft, padding = new RectOffset(12, 6, 2, 2) };
            var font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "Noto Sans CJK SC", "SimHei", "Yu Gothic", "Arial" }, 15);
            if (font != null) _title.font = _caption.font = _button.font = _row.font = font;
        }

        private void OnGUI()
        {
            if (_blocked || (!_open && !(_launcher.Value && MakerAPI.InsideAndLoaded))) return;
            var skin = GUI.skin;
            var color = GUI.color;
            var background = GUI.backgroundColor;
            var enabled = GUI.enabled;
            try
            {
                GUI.skin = IMGUIUtils.SolidBackgroundGuiSkin;
                Styles();
                if (!_open)
                {
                    var rect = new Rect(Screen.width * .45f, 8, 172, 30);
                    string key = _hotkey.Value.ToString();
                    if (key == "F8 + LeftShift") key = "Shift + F8";
                    if (Button(rect, T("衣橱   /   ", "Relay   /   ") + key, true)) Toggle();
                    IMGUIUtils.EatInputInRect(rect);
                    return;
                }
                _window.width = Mathf.Min(416, Screen.width - 8);
                _window.height = Mathf.Min(540, Screen.height - 8);
                _window.x = Mathf.Clamp(_window.x, 0, Screen.width - _window.width);
                _window.y = Mathf.Clamp(_window.y, 0, Screen.height - _window.height);
                _window = GUI.Window(_windowId, _window, Draw, "", _panel);
                IMGUIUtils.EatInputInRect(_window);
            }
            catch (ExitGUIException) { throw; }
            catch (Exception ex) { Fail(ex); }
            finally { GUI.skin = skin; GUI.color = color; GUI.backgroundColor = background; GUI.enabled = enabled; }
        }

        private static void Fill(Rect rect, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private bool Button(Rect rect, string label, bool active = false, bool row = false)
        {
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            var color = active ? new Color(.12f, .36f, .51f) : new Color(.16f, .21f, .30f);
            Fill(rect, hover ? Color.Lerp(color, Color.white, .16f) : color);
            if (active) Fill(new Rect(rect.x, rect.y, 3, rect.height), new Color(.39f, .95f, .87f));
            return GUI.Button(rect, label, row ? _row : _button);
        }

        private string NameOf(ChaControl c) => Choices.Label(c.fileParam.fullname, 26);
        private string SceneName()
        {
            switch (_targets.Mode)
            {
                case Context.Maker: return T("编辑器", "Maker");
                case Context.Talk: return T("对话", "Talk");
                case Context.Campus: return T("校园", "Campus");
                case Context.Scene: return T("场景", "Scene");
                default: return "—";
            }
        }

        private void Draw(int id)
        {
            float w = _window.width - 28;
            Fill(new Rect(0, 0, _window.width, _window.height), new Color(.065f, .095f, .16f));
            Fill(new Rect(0, 0, _window.width, 3), new Color(.39f, .95f, .87f));
            GUI.Label(new Rect(14, 10, w - 95, 27), "Wardrobe Relay   /   " + SceneName(), _title);
            if (Button(new Rect(w - 72, 9, 50, 26), _chinese.Value ? "EN" : "中文")) _chinese.Value = !_chinese.Value;
            if (Button(new Rect(w - 16, 9, 30, 26), "×")) Toggle();
            GUI.DragWindow(new Rect(0, 0, w - 80, 38));
            var c = _selected;
            var list = _targets.People;
            if (!Targets.Ready(c)) _picking = true;
            string target = _picking ? T("选择角色", "Select character") : NameOf(c);
            string counter = _picking ? list.Count.ToString() : (list.IndexOf(c) + 1) + " / " + list.Count;
            if (Button(new Rect(14, 45, w, 33), counter + "     " + target + "    +", true, true))
            {
                _picking = !_picking || !Targets.Ready(c);
                _scroll = Vector2.zero;
            }
            if (_picking)
            {
                if (list.Count == 0) GUI.Label(new Rect(16, 90, w, 30), T("等待可用的角色…", "Waiting for a character…"), _caption);
                _scroll = GUI.BeginScrollView(new Rect(14, 86, w, _window.height - 101), _scroll,
                    new Rect(0, 0, w - 22, list.Count * 36));
                for (int i = 0; i < list.Count; i++)
                {
                    var person = list[i];
                    if (Targets.Ready(person) && Button(new Rect(0, i * 36, w - 22, 32),
                        (i + 1) + "   " + NameOf(person) + "    ·    #" + (person.fileStatus.coordinateType + 1), person == c, true))
                    {
                        _selected = person; _picking = false; _notice = ""; _scroll = Vector2.zero;
                    }
                }
                GUI.EndScrollView();
                return;
            }
            GUI.enabled = Time.unscaledTime >= _cooldown;
            var pos = new Rect(14, 85, w, _window.height - 144);
            int options = 0;
            for (int i = 0; i < 4; i++) if (Wardrobe.HasOption(c, i / 2, i % 2)) ++options;
            int count = Math.Min(c.fileStatus.showAccessory.Length, c.infoAccessory.Length);
            int slots = 0;
            for (int i = 0; i < count; i++) if (c.infoAccessory[i] != null) ++slots;
            w -= 22;
            _scroll = GUI.BeginScrollView(pos, _scroll, new Rect(0, 0, w, 208 + (options + slots) * 34));
            GUI.Label(new Rect(0, 0, w, 24), T("套装   /   当前 #", "OUTFITS   /   current #") + (c.fileStatus.coordinateType + 1), _caption);
            string[] labels = _chinese.Value ? Zh : En;
            float cell = (w + 4) / 4;
            for (int j = 0; j < Wardrobe.Count(c); j++)
            {
                int slot = j;
                bool active = slot == c.fileStatus.coordinateType;
                if (Button(new Rect(slot % 4 * cell, 27 + slot / 4 * 35, cell - 4, 31), labels[slot], active) && !active)
                    Act(c, () => { _scroll = Vector2.zero; return Wardrobe.Switch(c, _targets.Mode, slot); });
            }
            GUI.Label(new Rect(0, 102, w, 23), T("上衣   /   可选部件随服装变化", "TOP   /   options depend on the item"), _caption);
            for (byte j = 0; j < 2; j++)
            {
                byte state = j;
                bool enabled = GUI.enabled;
                GUI.enabled = enabled && c.IsClothes(0) && c.IsClothesStateType(0, state);
                if (Button(new Rect(j * cell * 2, 128, cell * 2 - 4, 30),
                    j == 0 ? T("常规", "Normal") : T("变体  /  Shift", "Alternate / Shift"), c.fileStatus.clothesState[0] == j))
                    Act(c, () => Wardrobe.Top(c, state));
                GUI.enabled = enabled;
            }
            float y = 164;
            for (int i = 0; i < 4; i++)
            {
                int kind = i / 2, opt = i % 2;
                if (!Wardrobe.HasOption(c, kind, opt)) continue;
                bool on = !c.nowCoordinate.clothes.parts[kind].hideOpt[opt];
                string label = (kind == 0 ? T("上衣部件 ", "Top option ") : T("下装部件 ", "Bottom option ")) + (opt + 1);
                if (Button(new Rect(0, y, w, 30), Prefix(on) + label, on, true))
                    Act(c, () => Wardrobe.Option(c, kind, opt, !on));
                y += 34;
            }
            GUI.Label(new Rect(0, y, w, 24), T("配饰", "ACCESSORIES") + "   /   " + slots, _caption);
            y += 27;
            for (int i = 0; i < count; i++)
            {
                int slot = i;
                var info = c.infoAccessory[slot];
                if (info == null) continue;
                bool on = c.fileStatus.showAccessory[slot];
                if (Button(new Rect(0, y, w, 30), Prefix(on) + (slot + 1) + "   " + Choices.Label(info.Name), on, true))
                    Act(c, () => Wardrobe.Accessory(c, slot, !on));
                y += 34;
            }
            GUI.EndScrollView();
            if (Button(new Rect(14, _window.height - 45, 112, 31), T("记住搭配", "Remember")))
                Act(c, () => { _marks[c] = new Look(c); return true; });
            Look mark;
            GUI.enabled = GUI.enabled && _marks.ContainsKey(c);
            if (Button(new Rect(131, _window.height - 45, 92, 31), T("还原", "Restore")) && _marks.TryGetValue(c, out mark))
                Act(c, () => mark.Restore(c, _targets.Mode), true);
            GUI.enabled = true;
            GUI.Label(new Rect(235, _window.height - 45, w - 205, 31), _notice.Length > 0 ? _notice : T("预览 · 不主动写卡", "Preview · no auto-save"), _caption);
        }

        private string Prefix(bool on) => on ? T("开    ", "ON    ") : T("关    ", "OFF   ");
        private static readonly string[] Zh = { "1 校服一", "2 校服二", "3 运动", "4 泳装", "5 社团", "6 私服", "7 睡衣" };
        private static readonly string[] En = { "1 School", "2 After", "3 Gym", "4 Swim", "5 Club", "6 Casual", "7 Sleep" };
    }
}
