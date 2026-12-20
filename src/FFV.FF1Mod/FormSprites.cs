using System;
using System.Collections.Generic;
using Last.Data.Master;
using Last.Defaine;
using Last.Management;

namespace FFV.FF1Mod;

/// <summary>
/// Battle sprites of a changed shape (issue #16: Pond's Chorus froze the battle). When a party member becomes a toad or
/// tiny, FFV swaps its sprites for another group (InstantiateManager.LoadPlayerMotions): the member's group without
/// its job part, plus a suffix per condition (AssetNameDefine.FooterCharacterGroupName: _t Toad, _m Mini, _o Old,
/// _z Zombie). A group that does not exist is a null reference, thrown again every frame by the attack's effect, so
/// the battle never goes on. CacheSprites makes our groups' _o and _z; here every Toad and Mini group our characters
/// can ask for (the name comes from FFV's own function) points to FFV's toad and mini sprites (bc_ff5_p00N_t / _m,
/// five colours, shared out by job). FFV's own groups are only read.
/// </summary>
internal static class FormSprites
{
    private static readonly (ConditionType Condition, string Suffix)[] Forms =
        { (ConditionType.Frog, "_t"), (ConditionType.Child, "_m"), (ConditionType.Aging, "_o"), (ConditionType.Zombie, "_z") };

    // after the characters' character_asset rows exist and CharacterAssetNameProvider is rebuilt (also after Promote)
    internal static void Ensure()
    {
        try
        {
            var pm = Il2CppSystem.Asset.AssetBundlePathMatch.Instance;
            var cl = Last.Data.CharacterAssetLoader.Instance();
            var done = ResourceManager.Instance?.completeAssetDic;
            if (pm?.originalData == null || cl?.SpriteList == null || done == null) { Plugin.L.LogWarning("[FORMS] asset managers not ready"); return; }
            var util = new Serial.FF5.Management.SerialBattleUtility();
            var added = new List<string>();
            var missing = new SortedSet<string>();
            int unloaded = 0;
            for (int job = 1; job <= 22; job++)
                foreach (var (condition, suffix) in Forms)
                {
                    string own = util.GetFormChangeGroupNameBase(NewCharacters.FirstStatus, job, condition);
                    string group = Last.Systems.Utility.AssetUtility.GetCharacterGroupNameFromCondition(own, condition);
                    if (pm.originalData.ContainsKey(group)) continue;
                    string src = $"bc_ff5_p{Colour(own):000}{suffix}";
                    if (suffix is "_o" or "_z" || !pm.originalData.ContainsKey(src)) { missing.Add(group); continue; }
                    var paths = new Il2CppSystem.Collections.Generic.Dictionary<string, string>();
                    foreach (var kv in pm.originalData[src])
                    {
                        paths.Add(kv.Key, kv.Value);                 // pose -> FFV's own address
                        if (!done.ContainsKey(kv.Value)) unloaded++;
                    }
                    pm.originalData.Add(group, paths);
                    if (cl.SpriteList.ContainsKey(src) && !cl.SpriteList.ContainsKey(group))
                    {
                        var poses = new Il2CppSystem.Collections.Generic.Dictionary<string, string>();
                        foreach (var kv in cl.SpriteList[src]) poses.Add(kv.Key, kv.Value);
                        cl.SpriteList.Add(group, poses);
                    }
                    added.Add($"{group} <- {src}");
                }
            Plugin.L.LogInfo($"[FORMS] {added.Count} toad / mini groups added ({unloaded} sprites not loaded yet): {string.Join(", ", added)}");
            if (missing.Count > 0) Plugin.L.LogWarning($"[FORMS] no sprites for: {string.Join(", ", missing)} (that condition would freeze a battle)");
        }
        catch (Exception e) { Plugin.L.LogError("[FORMS] " + e); }
    }

    // FFV has five colours of toad and mini, one per character: FFI's six classes (and their promoted forms, +6) and
    // FFIII's jobs share them out by number: Warrior blue, Thief orange, Monk teal, Red Mage green, White Mage violet
    private static int Colour(string group)
    {
        var m = System.Text.RegularExpressions.Regex.Match(group, @"_p(\d{3})");
        return m.Success ? (int.Parse(m.Groups[1].Value) - 1) % 6 % 5 + 1 : 1;
    }
}
