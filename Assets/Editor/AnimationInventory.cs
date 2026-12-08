
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class AnimationInventory
{
    [MenuItem("Tools/Forest Adventure/Check All Animations")]
    public static void Check()
    {
        string[] groups =
        {
            "玩家手部",
            "鹿",
            "老虎",
            "馬",
            "熊王",
            "其他動畫"
        };

        Dictionary<string, List<string>> results =
            new Dictionary<string, List<string>>();

        foreach (string group in groups)
            results[group] = new List<string>();

        // 搜尋 Unity 能辨識的 Animation Clip
        string[] guids =
            AssetDatabase.FindAssets(
                "t:AnimationClip",
                new[] { "Assets" }
            );

        HashSet<string> seen =
            new HashSet<string>();

        foreach (string guid in guids)
        {
            string path =
                AssetDatabase.GUIDToAssetPath(guid);

            UnityEngine.Object[] assets =
                AssetDatabase.LoadAllAssetsAtPath(path);

            foreach (UnityEngine.Object asset in assets)
            {
                AnimationClip clip =
                    asset as AnimationClip;

                if (clip == null)
                    continue;

                if (clip.name.StartsWith("__preview__"))
                    continue;

                string id = path + "|" + clip.name;

                if (!seen.Add(id))
                    continue;

                string group = GetGroup(path);

                string info =
                    clip.name +
                    " | " +
                    clip.length.ToString("0.00") +
                    " 秒" +
                    " | " +
                    (clip.isLooping ? "循環" : "非循環") +
                    "\n    " + path;

                results[group].Add(info);
            }
        }

        StringBuilder report =
            new StringBuilder();

        report.AppendLine(
            "森林冒險 Animation Inventory"
        );

        report.AppendLine(
            "================================"
        );

        int total = 0;

        foreach (string group in groups)
        {
            List<string> clips = results[group];
            clips.Sort();

            report.AppendLine();
            report.AppendLine(
                "【" + group + "】" +
                clips.Count + " 個 Clip"
            );

            foreach (string clip in clips)
            {
                report.AppendLine(clip);
            }

            total += clips.Count;
        }

        report.AppendLine();
        report.AppendLine(
            "總共找到：" + total + " 個 Animation Clip"
        );

        string outputPath = Path.Combine(
            Directory.GetCurrentDirectory(),
            "AnimationInventory.txt"
        );

        File.WriteAllText(
            outputPath,
            report.ToString(),
            Encoding.UTF8
        );

        Debug.Log(
            "[AnimationInventory] " +
            report.ToString()
        );

        EditorUtility.DisplayDialog(
            "動畫盤點完成",
            "找到 " + total + " 個動畫 Clip。\n\n" +
            "已產生 AnimationInventory.txt\n" +
            "位置：Unity 專案根目錄",
            "確定"
        );

        EditorUtility.RevealInFinder(outputPath);
    }

    private static string GetGroup(string path)
    {
        string p = path.Replace('\\', '/')
                       .ToLowerInvariant();

        if (p.Contains("/level1/player/"))
            return "玩家手部";

        if (p.Contains("/level2/deer/"))
            return "鹿";

        if (p.Contains("/level2/tiger/"))
            return "老虎";

        if (p.Contains("/level2/horse/"))
            return "馬";

        if (p.Contains("/level3/bear/"))
            return "熊王";

        return "其他動畫";
    }
}
#endif
