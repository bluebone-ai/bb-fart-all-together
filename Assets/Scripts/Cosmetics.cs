using UnityEngine;

namespace FartTogether
{
    // Customisation catalogue from the original CustomizePanel: three tabs of eight items each, with the
    // original colours and coin prices. Character names come from the original scene; raft and toot names
    // were not recoverable and are descriptive.
    public static class Cosmetics
    {
        public const int Character = 0, Raft = 1, Toot = 2;

        public readonly struct Item
        {
            public readonly string name;
            public readonly Color color;
            public readonly int price;
            public bool Rainbow => price == 3000 && color == Color.clear;

            public Item(string name, Color32 color, int price)
            {
                this.name = name;
                this.color = color;
                this.price = price;
            }
        }

        public static readonly string[] TabNames = { "CHARACTER", "RAFT", "TOOT" };

        public static readonly Item[][] Tabs =
        {
            new[]
            {
                new Item("Hippo", new Color32(169, 139, 216, 255), 0),
                new Item("Piggy", new Color32(255, 158, 196, 255), 300),
                new Item("Froggy", new Color32(107, 212, 37, 255), 500),
                new Item("Bear", new Color32(176, 122, 79, 255), 800),
                new Item("Panda", new Color32(242, 242, 242, 255), 1200),
                new Item("Tiger", new Color32(255, 138, 61, 255), 1500),
                new Item("Penguin", new Color32(59, 74, 107, 255), 2000),
                new Item("Unicorn", new Color32(232, 182, 255, 255), 3000),
            },
            new[]
            {
                new Item("Classic", new Color32(255, 138, 61, 255), 0),
                new Item("Sunny", new Color32(255, 201, 60, 255), 250),
                new Item("Bubblegum", new Color32(255, 123, 181, 255), 500),
                new Item("Lime", new Color32(156, 224, 74, 255), 600),
                new Item("Ocean", new Color32(41, 182, 246, 255), 800),
                new Item("Cherry", new Color32(255, 75, 75, 255), 1000),
                new Item("Grape", new Color32(142, 92, 247, 255), 1500),
                new Item("Gold", new Color32(255, 201, 60, 255), 3000),
            },
            new[]
            {
                new Item("Classic", new Color32(168, 224, 95, 255), 0),
                new Item("Lemon", new Color32(255, 224, 102, 255), 200),
                new Item("Bubblegum", new Color32(255, 158, 196, 255), 400),
                new Item("Sky", new Color32(143, 227, 255, 255), 600),
                new Item("Lilac", new Color32(195, 155, 255, 255), 800),
                new Item("Spicy", new Color32(255, 107, 61, 255), 1200),
                new Item("Stinky", new Color32(122, 106, 80, 255), 1500),
                new Item("Rainbow", new Color32(0, 0, 0, 0), 3000),
            },
        };

        public static bool Owned(int tab, int index) =>
            Tabs[tab][index].price == 0 || PlayerPrefs.GetInt($"Owned_{tab}_{index}", 0) == 1;

        public static int Equipped(int tab) => Mathf.Clamp(PlayerPrefs.GetInt($"Equipped_{tab}", 0), 0, Tabs[tab].Length - 1);

        public static void Buy(int tab, int index)
        {
            PlayerPrefs.SetInt($"Owned_{tab}_{index}", 1);
            Equip(tab, index);
        }

        public static void Equip(int tab, int index)
        {
            PlayerPrefs.SetInt($"Equipped_{tab}", index);
            PlayerPrefs.Save();
        }

        public static Item Current(int tab) => Tabs[tab][Equipped(tab)];

        // Colour for display; rainbow cycles through hues over time.
        public static Color Display(Item item) =>
            item.Rainbow ? Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * .25f, 1f), .55f, 1f) : item.color;
    }
}
