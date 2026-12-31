using System;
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
        Console.WriteLine($"{passed} checks passed");
    }
}
