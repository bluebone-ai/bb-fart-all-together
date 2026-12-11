using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FartTogether
{
    // English / Simplified Chinese. Every TMP text gets a LocText watcher that translates whatever English
    // the game writes into it, so existing UI code keeps writing English. Chinese glyphs come from the
    // bundled ZCOOL KuaiLe font (SIL OFL 1.1), added as a TMP fallback behind Lilita One.
    public static class Loc
    {
        public const string English = "en", Chinese = "zh";
        public static event Action Changed;

        public static string Language
        {
            get
            {
                string saved = PlayerPrefs.GetString("Language", "");
                if (saved == English || saved == Chinese)
                    return saved;
                return Application.systemLanguage == SystemLanguage.ChineseSimplified ||
                       Application.systemLanguage == SystemLanguage.Chinese ? Chinese : English;
            }
            set
            {
                PlayerPrefs.SetString("Language", value);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        public static bool IsChinese => Language == Chinese;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            AddChineseFallback();
            SceneManager.sceneLoaded += (_, _) => AttachAll();
            AttachAll();
        }

        public static void AttachAll()
        {
            foreach (TMP_Text text in UnityEngine.Object.FindObjectsOfType<TMP_Text>(true))
                Attach(text);
        }

        public static void Attach(TMP_Text text)
        {
            if (!text || text.GetComponent<LocText>())
                return;
            // Translate input placeholders, but never what the player types.
            TMP_InputField input = text.GetComponentInParent<TMP_InputField>(true);
            if (input && input.textComponent == text)
                return;
            text.gameObject.AddComponent<LocText>();
        }

        private static void AddChineseFallback()
        {
            var font = Resources.Load<Font>("Fonts/ZCOOLKuaiLe-Regular");
            if (!font)
                return;
            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, 72, 8,
                UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic);
            if (!asset)
                return;
            asset.name = "ZCOOL KuaiLe SDF (runtime)";
            asset.isMultiAtlasTexturesEnabled = true;
            if (TMP_Settings.fallbackFontAssets != null && !TMP_Settings.fallbackFontAssets.Contains(asset))
                TMP_Settings.fallbackFontAssets.Add(asset);
            foreach (TMP_FontAsset fontAsset in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (fontAsset == asset)
                    continue;
                fontAsset.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
                if (!fontAsset.fallbackFontAssetTable.Contains(asset))
                    fontAsset.fallbackFontAssetTable.Add(asset);
            }
        }

        public static string T(string english)
        {
            if (!IsChinese || string.IsNullOrEmpty(english))
                return english;
            string key = Normalize(english);
            if (Words.TryGetValue(key, out string zh))
                return zh;
            foreach ((Regex pattern, Func<Match, string> make) in Patterns)
            {
                Match m = pattern.Match(key);
                if (m.Success)
                    return make(m);
            }
            return english;
        }

        private static string Normalize(string s) => Regex.Replace(s.Trim(), @"\s+", " ");

        private static string Ordinal(string n) => $"第 {n} 名";

        private static readonly (Regex, Func<Match, string>)[] Patterns =
        {
            (new Regex(@"^LEVEL (\d+)$", RegexOptions.IgnoreCase), m => $"第 {m.Groups[1].Value} 关"),
            (new Regex(@"^\+([\d,]+) COINS$", RegexOptions.IgnoreCase), m => $"+{m.Groups[1].Value} 金币"),
            (new Regex(@"^(\d+)(ST|ND|RD|TH) PLACE!?$", RegexOptions.IgnoreCase), m => Ordinal(m.Groups[1].Value) + "！"),
            (new Regex(@"^(\d+)(ST|ND|RD|TH)$", RegexOptions.IgnoreCase), m => $"第{m.Groups[1].Value}"),
            (new Regex(@"^Next free spin in (.+)$", RegexOptions.IgnoreCase), m => $"下次免费：{m.Groups[1].Value}"),
            (new Regex(@"^(.+) UNLOCKED!$", RegexOptions.IgnoreCase), m => $"已解锁{T(m.Groups[1].Value)}！"),
            (new Regex(@"^ROBO (\w+)$", RegexOptions.IgnoreCase), m => $"机器人 {m.Groups[1].Value}"),
            (new Regex(@"^ROOM (\w+)$", RegexOptions.IgnoreCase), m => $"房间 {m.Groups[1].Value}"),
            (new Regex(@"^(\d) / (\d) PLAYERS$", RegexOptions.IgnoreCase), m => $"{m.Groups[1].Value} / {m.Groups[2].Value} 人"),
            (new Regex(@"^Waiting for (.+)$", RegexOptions.IgnoreCase), m => $"等待{T(m.Groups[1].Value)}"),
            (new Regex(@"^Robots fill empty seats in (\d+)s$", RegexOptions.IgnoreCase), m => $"{m.Groups[1].Value} 秒后由机器人补位"),
            (new Regex(@"^(.+) joined$", RegexOptions.IgnoreCase), m => $"{m.Groups[1].Value} 加入了"),
            (new Regex(@"^(.+) left$", RegexOptions.IgnoreCase), m => $"{m.Groups[1].Value} 离开了"),
        };

        private static readonly Dictionary<string, string> Words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // Home and menus
            ["PLAY"] = "开始", ["SOLO"] = "单人", ["VS ROBOTS"] = "对战机器人", ["ONLINE"] = "联机",
            ["ADVENTURE"] = "冒险", ["CHOOSE MODE"] = "选择模式", ["SELECT LEVEL"] = "选择关卡", ["VS"] = "VS",
            ["Just you and the river. Reach the finish!"] = "只有你和河流，冲到终点！",
            ["Race 3 robot rafts to the finish line!"] = "和 3 只机器人木筏比赛！",
            ["Ride ONE raft with your friends!"] = "和好友同乘一个木筏！",
            ["YOUR CREW"] = "你的船员", ["How many riders on the raft?"] = "木筏上坐几个人？", ["PLAYERS"] = "人",
            ["Your crewmates are AI buddies. You control the yellow one!"] = "船员由电脑控制，你控制黄色的那个！",
            ["SETTINGS"] = "设置", ["MUSIC"] = "音乐", ["SOUND"] = "音效", ["VIBRATION"] = "震动", ["LANGUAGE"] = "语言",
            ["HARD MODE"] = "困难模式", ["DONE"] = "完成", ["PRIVACY"] = "隐私", ["QUIT"] = "退出", ["STAY"] = "留下",
            ["LEAVING?"] = "要走了吗？", ["Your crew will miss you!"] = "船员会想你的！",
            ["ENGLISH"] = "ENGLISH", ["简体中文"] = "简体中文",
            ["Player"] = "玩家", ["PROFILE"] = "资料", ["Enter your name"] = "输入名字", ["CHOOSE COLOR"] = "选择颜色", ["SAVE"] = "保存",
            ["SHOP"] = "商店", ["COINS"] = "金币", ["FREE"] = "免费", ["BEST!"] = "最划算！", ["WATCH AD"] = "免费",
            ["NOT ENOUGH COINS"] = "金币不足",
            ["LUCKY SPIN"] = "幸运转盘", ["SPIN"] = "转盘", ["SPIN TO WIN COINS!"] = "转转盘赢金币！", ["SPIN FREE!"] = "免费转！",
            ["One FREE spin every day."] = "每天免费转一次。", ["Your free spin is ready!"] = "可以免费转啦！", ["YOU WON"] = "你赢得",
            ["CUSTOMIZE"] = "装扮", ["CHARACTER"] = "角色", ["RAFT"] = "木筏", ["TOOT"] = "喷气",
            ["Hippo"] = "河马", ["Piggy"] = "小猪", ["Froggy"] = "青蛙", ["Bear"] = "小熊", ["Panda"] = "熊猫",
            ["Tiger"] = "老虎", ["Penguin"] = "企鹅", ["Unicorn"] = "独角兽",
            ["Classic"] = "经典", ["Sunny"] = "阳光", ["Bubblegum"] = "泡泡糖", ["Lime"] = "青柠", ["Ocean"] = "海洋",
            ["Cherry"] = "樱桃", ["Grape"] = "葡萄", ["Gold"] = "黄金", ["Lemon"] = "柠檬", ["Sky"] = "天空",
            ["Lilac"] = "丁香", ["Spicy"] = "火辣", ["Stinky"] = "臭臭", ["Rainbow"] = "彩虹",
            // Loading
            ["LOADING..."] = "加载中…",
            ["Tip: Short toots save gas!"] = "提示：短促喷气更省气！",
            ["Tip: Toot from the back to go forward."] = "提示：从后面喷气才能往前走。",
            ["Tip: Too much gas makes your bum overheat."] = "提示：喷太久屁股会过热。",
            ["Tip: Work together. Blame each other later."] = "提示：先齐心协力，回头再互相甩锅。",
            // Race HUD and messages
            ["GAS"] = "气量", ["HEAT"] = "热度", ["BOOST"] = "冲刺", ["TOOT!"] = "噗！", ["HOLD TO TOOT!"] = "按住喷气！",
            ["GO!"] = "出发！", ["FINISH"] = "终点", ["PLACE"] = "名", ["YOU"] = "你", ["CHECKPOINT"] = "检查点",
            ["WATCH OUT!"] = "小心！", ["OVERHEAT!"] = "过热！", ["PERFECT TOOTING!"] = "完美喷气！",
            ["OUCH! LAST HEART!"] = "哎哟！只剩一颗心！", ["BEANS! GAS REFILL"] = "豆子！气量补满",
            ["SLOW DOWN!"] = "慢一点！", ["TOOT NOW!"] = "快喷气！", ["GO LEFT!"] = "往左！", ["GO RIGHT!"] = "往右！",
            // Pause, win, lose
            ["PAUSED"] = "暂停", ["RESUME"] = "继续", ["RESTART"] = "重新开始", ["HOME"] = "主页",
            ["LEVEL COMPLETE!"] = "过关！", ["NEXT"] = "下一关", ["RETRY"] = "重试", ["CONTINUE"] = "继续",
            ["CRASHED!"] = "撞翻了！", ["RAFT SANK!"] = "木筏沉了！", ["RAFT WRECKED!"] = "木筏撞坏了！",
            ["Avoid the logs and buoys."] = "小心避开木头和浮标。",
            ["Your bums overheated 3 times. Short toots keep you cool!"] = "屁股过热了 3 次。短促喷气就不会过热！",
            ["Your raft hit 3 obstacles. Steer around them!"] = "木筏撞了 3 次障碍，记得绕开！",
            // Online
            ["CREATE ROOM"] = "创建房间", ["JOIN"] = "加入", ["QUICK MATCH"] = "快速匹配", ["ROOM CODE"] = "房间码",
            ["CODE"] = "房间码", ["COPY"] = "复制", ["SHARE"] = "分享", ["CANCEL"] = "取消", ["START"] = "开始",
            ["WAITING..."] = "等待中…", ["FINDING CREW"] = "寻找船员", ["Connecting..."] = "连接中…",
            ["Invite friends with a code"] = "用房间码邀请好友", ["Play with anyone online"] = "和网友一起玩",
            ["Robots fill empty seats in 20s"] = "20 秒后由机器人补位", ["PLAYERS ON THE RAFT"] = "木筏上的玩家",
            ["Everyone rides the SAME raft. Toot together to go fast!"] = "大家同乘一个木筏，一起喷气才能跑得快！",
            ["PRACTICE"] = "练习", ["no internet, with robots"] = "无需联网，和机器人一起",
            ["QUICK CHAT"] = "快捷聊天", ["CHAT"] = "聊天", ["Message"] = "消息", ["Quick chat on the raft"] = "木筏上快捷聊天",
            ["HI!"] = "嗨！", ["NICE ONE!"] = "漂亮！", ["OOPS! SORRY"] = "哎呀，抱歉", ["LET'S GO!"] = "冲呀！",
            ["HA HA HA!"] = "哈哈哈！", ["GG!"] = "GG！",
            ["HOST"] = "房主", ["LAN ROOM"] = "局域网房间", ["Same Wi-Fi only"] = "仅限同一 Wi-Fi",
            ["Room not found"] = "找不到房间", ["Disconnected"] = "连接已断开", ["Room is full"] = "房间已满",
            ["Enter the room code"] = "输入房间码", ["the host"] = "房主", ["players"] = "玩家",
        };
    }
}
