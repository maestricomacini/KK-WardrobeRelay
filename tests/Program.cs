using System;
using System.IO;
using KKAPI.MainGame;
using KKAPI.Maker;
using WardrobeRelay;
using World = UnityEngine.Object;

static class Program
{
    static int passed;
    static void Check(bool ok, string label)
    {
        if (!ok) throw new Exception(label);
        Console.WriteLine("ok " + ++passed + " - " + label);
    }

    static void Main()
    {
        var a = new ChaControl { Id = 10 };
        var b = new ChaControl { Id = 20 };
        var first = new Person { chaCtrl = a };
        var other = new Person { chaCtrl = b };
        Check(Targets.Scan().Mode == Context.None, "no targets at title");
        GameAPI.Campus = new World();
        World.Campus = new[] { b, a, new ChaControl { visibleAll = false }, new ChaControl { loadEnd = false } };
        var people = Targets.Scan().People;
        Check(people.Count == 2 && people[0] == a, "only visible, loaded campus actors in stable order");
        Check(Choices.Select(people, null, null) == null, "multiple actors require selection");
        Check(Choices.Select(people, b, a) == b, "previous reference wins even with duplicate names");
        Check(Choices.Select(new[] { b }, a, b) == null, "no click redirection to a replacement");
        Check(Choices.Select(new[] { b }, null, null) == b, "one actor can be selected automatically");
        GameAPI.Adv = new Dialogue { currentHeroine = other };
        Check(Targets.Scan().Focus == b, "ADV follows explicit focus");
        GameAPI.Talk = new Dialogue();
        Check(Targets.Scan().People.Count == 0, "no campus fallback while talk target loads");
        GameAPI.Talk.targetHeroine = first;
        var talk = Targets.Scan();
        Check(talk.Mode == Context.Talk && talk.People.Count == 1 && talk.Focus == a, "conversation precedes ADV");
        Check(Wardrobe.Switch(talk.Focus, talk.Mode, 1) && a.coordinateType == 1 && !a.BackChanged && b.coordinateType == 0,
            "conversation changes only the focused actor and preserves back slot");
        GameAPI.InsideHScene = true;
        Check(Targets.Scan().People.Count == 0, "no fallback during scene initialization");
        World.Scene = new HFlag { lstHeroine = { first, null, first }, player = other };
        var scene = Targets.Scan();
        Check(scene.Mode == Context.Scene && scene.People.Count == 2 && scene.People[1] == b, "deduplicate live participants");
        Check(Wardrobe.Switch(scene.People[1], scene.Mode, 6) && b.coordinateType == 6 && !b.BackChanged && a.coordinateType == 1,
            "participant switch isolated from namesake");
        MakerAPI.InsideMaker = true;
        Check(Targets.Scan().People.Count == 0, "Maker loading blocks background actors");
        MakerAPI.InsideAndLoaded = true;
        MakerAPI.Current = a;
        Check(Targets.Scan().Mode == Context.Maker && Targets.Scan().People[0] == a, "Maker takes precedence");
        Check(!Wardrobe.Switch(b, Context.Maker, 0), "Maker rejects a different actor");
        Check(Wardrobe.Switch(a, Context.Maker, 0) && MakerAPI.Maker.updateCustomUI && a.coordinateType == 0,
            "stale dropdown falls back to native reload");
        Check(!Wardrobe.Switch(a, Context.Maker, -1) && !Wardrobe.Switch(a, Context.Maker, 7), "stock slot bounds");
        Check(!Wardrobe.Accessory(a, 1, true) && !Wardrobe.Accessory(a, -1, true), "empty and invalid accessories");
        Check(!Wardrobe.Option(a, 0, 1, true) && !Wardrobe.Option(a, 2, 0, true), "missing and unsupported parts");
        Check(Wardrobe.Top(a, 1) && !Wardrobe.Top(a, 2), "only supported top variants");
        Check(Wardrobe.Option(a, 0, 0, false) && a.nowCoordinate.parts[0].hideOpt[0] && !a.chaFile.coordinate[0].parts[0].hideOpt[0],
            "optional parts change the live copy");
        Check(Wardrobe.Accessory(a, 0, false), "valid accessory");
        var mark = new Look(a);
        Wardrobe.Option(a, 0, 0, true);
        Wardrobe.Switch(a, Context.Maker, 5);
        Check(a.showAccessory[0] && a.clothesState[0] == 0, "fresh outfit starts with normal visibility");
        Check(!mark.Restore(b, Context.Scene), "unrelated card rejected");
        Check(mark.Restore(a, Context.Maker) && !a.showAccessory[0] && a.clothesState[0] == 1 &&
            a.coordinateType == 0 && a.nowCoordinate.parts[0].hideOpt[0], "deep snapshot survives outfit changes");
        a.chaFile.coordinate[0] = new ChaFileCoordinate();
        Check(!mark.Matches(a), "replaced outfit invalidates snapshot");
        KKAPI.SceneApi.Loading = true;
        Check(Targets.Busy, "loading guard");
        KKAPI.SceneApi.Loading = false;
        GameAPI.GameBeingSaved = true;
        Check(Targets.Busy, "saving guard");
        Check(Choices.Label(" \n A\tB\r ") == "A B" && Choices.Label("abcdef", 4) == "abc…", "single-line labels");
        TestNames();
        Console.WriteLine($"{passed} checks passed");
    }

    static void TestNames()
    {
        var folder = Directory.CreateTempSubdirectory("relay-");
        try
        {
            var profile = Names.Profile("同名/../", 1, new[] { .25f });
            var other = Names.Profile("同名/../", 1, new[] { .33f });
            Check(profile != other && profile.Length == 64 && !profile.Contains('/'), "same names with distinct faces use safe, separate paths");
            Check(profile == Names.Profile("同名/../", 1, new[] { .2500001f }), "minor float noise ignored");
            var names = new Names(folder.FullName, profile);
            var asset = Names.Asset("coats", "jacket");
            var key = Names.Item(1, "part0-0", asset);
            names.Set("outfit.2", "  夜空 = 二号  ");
            names.Set(key, "外套\n口袋");
            Check(folder.GetFiles().Length == 0, "no automatic disk writes");
            names.Save();
            var read = new Names(folder.FullName, profile);
            Check(read.Get("outfit.2") == "夜空 = 二号" && read.Get(key) == "外套 口袋", "UTF-8 labels survive reload without extra lines");
            Check(read.Get(Names.Item(0, "part0-0", asset)) == "", "same garment in another outfit unaffected");
            Check(read.Get(Names.Item(1, "part0-0", Names.Asset("coats", "hoodie"))) == "", "replacing a garment does not inherit an alias");
            Check(read.Get(Names.Item(1, "acc0", asset)) == "", "separate accessory and garment labels");
            Check(new Names(folder.FullName, other).Get(key) == "", "second profile untouched");
            read.Set(key, "  ");
            read.Save();
            read = new Names(folder.FullName, profile);
            Check(read.Get(key, "Default") == "Default" && read.Get("outfit.2") == "夜空 = 二号", "blank resets only that field on replacement");
            Check(Names.Clean(new string('z', Names.Limit - 1) + "🌕").Length == Names.Limit - 1, "truncate without splitting a surrogate pair");
        }
        finally { folder.Delete(true); }
    }
}
