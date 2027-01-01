using System;
using System.Reflection;
using KKAPI.Maker;
using TMPro;

namespace WardrobeRelay
{
    internal static class Wardrobe
    {
        private static readonly FieldInfo Dropdown = typeof(ChaCustom.CustomControl).GetField(
            "ddCoordinate", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        internal static int Count(ChaControl c) => Math.Min(7, c.chaFile.coordinate.Length);

        internal static bool Switch(ChaControl c, Context mode, int slot)
        {
            if (slot < 0 || slot >= Count(c) || c.chaFile.coordinate[slot] == null) return false;
            if (c.fileStatus.coordinateType == slot) return true;
            if (mode == Context.Maker)
            {
                var maker = MakerAPI.GetMakerBase();
                if (maker == null || MakerAPI.GetCharacterControl() != c) return false;
                // Let Maker notify all other plugins. A loaded card can have a stale dropdown index.
                var dd = Dropdown?.GetValue(maker.customCtrl) as TMP_Dropdown;
                if (dd != null && dd.value != slot && slot < dd.options.Count)
                    dd.value = slot;
                if (c.fileStatus.coordinateType != slot && !c.ChangeCoordinateTypeAndReload((ChaFileDefine.CoordinateType)slot))
                    return false;
                maker.updateCustomUI = true;
            }
            else if (!c.ChangeCoordinateTypeAndReload((ChaFileDefine.CoordinateType)slot, false)) return false;
            if (c.fileStatus.coordinateType != slot) return false;
            c.SetClothesStateAll(0);
            c.SetAccessoryStateAll(true);
            return true;
        }

        internal static bool HasOption(ChaControl c, int kind, int index)
        {
            if (kind < 0 || kind > 1 || index < 0 || index > 1 || c.cusClothesCmp == null ||
                c.cusClothesCmp.Length <= kind || c.cusClothesCmp[kind] == null || c.infoClothes[kind] == null) return false;
            var part = c.cusClothesCmp[kind];
            var objects = index == 0 ? part.objOpt01 : part.objOpt02;
            var flags = c.nowCoordinate.clothes.parts[kind].hideOpt;
            return flags != null && flags.Length >= 2 && objects != null && objects.Length > 0;
        }

        internal static bool Option(ChaControl c, int kind, int index, bool show)
        {
            if (!HasOption(c, kind, index)) return false;
            c.nowCoordinate.clothes.parts[kind].hideOpt[index] = !show;
            c.DrawOption((ChaFileDefine.ClothesKind)kind);
            return true;
        }

        internal static bool Top(ChaControl c, byte state)
        {
            if (state > 1 || !c.IsClothes(0) || !c.IsClothesStateType(0, state)) return false;
            c.SetClothesState(0, state);
            return c.fileStatus.clothesState[0] == state;
        }

        internal static bool Accessory(ChaControl c, int slot, bool show)
        {
            if (slot < 0 || slot >= c.fileStatus.showAccessory.Length || slot >= c.infoAccessory.Length ||
                c.infoAccessory[slot] == null) return false;
            c.SetAccessoryState(slot, show);
            return c.fileStatus.showAccessory[slot] == show;
        }
    }

    // One in-memory checkpoint per live target, never written to a card or a save slot.
    internal sealed class Look
    {
        private readonly int _slot;
        private readonly byte[] _state;
        private readonly bool[] _accessories;
        private readonly bool[][] _hidden;
        private readonly ChaFileControl _file;
        private readonly ChaFileCoordinate _coordinate;

        internal Look(ChaControl c)
        {
            _file = c.chaFile;
            _slot = c.fileStatus.coordinateType;
            _coordinate = _file.coordinate[_slot];
            _state = (byte[])c.fileStatus.clothesState.Clone();
            _accessories = Choices.Copy(c.fileStatus.showAccessory);
            var parts = c.nowCoordinate.clothes.parts;
            _hidden = new[] { Choices.Copy(parts[0].hideOpt), Choices.Copy(parts[1].hideOpt) };
        }

        internal bool Matches(ChaControl c) => ReferenceEquals(c.chaFile, _file) &&
            _slot < _file.coordinate.Length && ReferenceEquals(_coordinate, _file.coordinate[_slot]);

        internal bool Restore(ChaControl c, Context mode)
        {
            if (!Matches(c) || (c.fileStatus.coordinateType != _slot && !Wardrobe.Switch(c, mode, _slot))) return false;
            Array.Copy(_state, c.fileStatus.clothesState, Math.Min(_state.Length, c.fileStatus.clothesState.Length));
            if (_accessories != null && c.fileStatus.showAccessory != null)
                Array.Copy(_accessories, c.fileStatus.showAccessory, Math.Min(_accessories.Length, c.fileStatus.showAccessory.Length));
            for (int i = 0; i < _hidden.Length; ++i)
                if (_hidden[i] != null)
                    for (int j = 0; j < _hidden[i].Length; ++j) Wardrobe.Option(c, i, j, !_hidden[i][j]);
            return true;
        }
    }
}
