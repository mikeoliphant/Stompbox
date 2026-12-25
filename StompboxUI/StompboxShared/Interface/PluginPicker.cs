using System;
using System.Collections.Generic;
using UILayout;

namespace Stompbox
{
    /// <summary>
    /// The plugins to choose from, in a popup: a section per category (a header over its plugins in a row, or more
    /// rows when they don't fit the window's width), the sections across in rows; the plugin under the mouse highlighted (a ring on its box). For a chain's add button, every category, the
    /// chain's own first (<see cref="ChainCategoryOrder"/>); for "Swap Plugin", the plugin's own category, with a
    /// button for all the others. Closes when a plugin is chosen or on a click outside it.
    ///
    /// One per interface (<see cref="InterfaceBase.PluginPicker"/>), built from the client's plugin definitions when
    /// they're known and again only when they change; showing it only puts the sections built then in order.
    /// </summary>
    public class PluginPicker : Frame, IPopup
    {
        const float TileSpacing = 4;
        const float SectionSpacing = 16;
        const float RowSpacing = 10;

        // The room the picker keeps from the window's sides
        const float WindowMargin = 20;

        /// <summary>The categories in order when no chain puts others first, then any others (new ones), then none.</summary>
        public static readonly string[] DefaultCategoryOrder =
        {
            "Drive", "Amp", "Cab", "Dynamics", "Gate", "EQ", "Modulation", "Delay", "Reverb"
        };

        /// <summary>The categories each chain shows first, in order; the rest follow in the default order.</summary>
        public static readonly Dictionary<string, string[]> ChainCategoryOrder = new Dictionary<string, string[]>
        {
            { "Input", new[] { "Gate", "Dynamics", "Drive", "Amp", "Modulation", "EQ" } },
            { "FxLoop", new[] { "Modulation", "Delay", "Reverb", "EQ", "Dynamics" } },
            { "Output", new[] { "Delay", "Reverb" } }
        };

        public Action CloseAction { get; set; }

        VerticalStack rowStack;
        TextButton allPluginsButton;

        // Built from the definitions: every category's section, in the default order
        List<PluginSection> sections = new List<PluginSection>();

        // Rows of sections, reused each time the picker is arranged (made as more are needed)
        List<HorizontalStack> rows = new List<HorizontalStack>();

        // The sections in the order shown, reused
        List<PluginSection> ordered = new List<PluginSection>();

        // The client's definitions the sections were built from (none yet)
        int definitionsVersion = -1;

        // What the current add or swap does with the chosen plugin's name, and the chain it's for
        Action<string> selectAction;
        string chainName;

        public PluginPicker()
            : base(new VerticalStack { ChildSpacing = RowSpacing })
        {
            HorizontalAlignment = EHorizontalAlignment.Center;
            VerticalAlignment = EVerticalAlignment.Center;

            SetPopupStyle();

            ContentPadding = new LayoutPadding(12);

            rowStack = (VerticalStack)Content;

            allPluginsButton = new TextButton("All plugins")
            {
                HorizontalAlignment = EHorizontalAlignment.Center,
                ClickAction = delegate
                {
                    Arrange(null);

                    // Larger now
                    Layout.Current.UpdateLayout();
                }
            };

            UpdateDefinitions();
        }

        /// <summary>
        /// Builds the sections from the client's plugin definitions if they changed since (a remote's config arrived);
        /// otherwise does nothing.
        /// </summary>
        public void UpdateDefinitions()
        {
            if (definitionsVersion == StompboxClient.Instance.PluginDefinitionsVersion)
                return;

            definitionsVersion = StompboxClient.Instance.PluginDefinitionsVersion;

            sections.Clear();

            Dictionary<string, PluginSection> byCategory = new Dictionary<string, PluginSection>();

            foreach (IAudioPlugin plugin in StompboxClient.Instance.UserPluginDefinitions)
            {
                string category = plugin.Category ?? "";

                if (!byCategory.TryGetValue(category, out PluginSection section))
                {
                    section = new PluginSection(category);

                    byCategory[category] = section;
                }

                section.AddPlugin(plugin, delegate
                {
                    selectAction?.Invoke(plugin.Name);

                    CloseAction();
                });
            }

            // Every tile as tall as the tallest
            float tileHeight = 0;

            foreach (PluginSection section in byCategory.Values)
                tileHeight = Math.Max(tileHeight, section.TallestTile());

            foreach (PluginSection section in byCategory.Values)
                section.SetTileHeight(tileHeight);

            // The default order, then categories it doesn't know (in the definitions' order), then the uncategorized
            foreach (string category in DefaultCategoryOrder)
            {
                if (byCategory.Remove(category, out PluginSection section))
                    sections.Add(section);
            }

            byCategory.Remove("", out PluginSection uncategorized);

            sections.AddRange(byCategory.Values);

            if (uncategorized != null)
                sections.Add(uncategorized);
        }

        /// <summary>
        /// Shows every category for adding to a chain, the chain's own first; selectAction gets the chosen plugin's
        /// name.
        /// </summary>
        public void Show(string chainName, Action<string> selectAction)
        {
            this.chainName = chainName;
            this.selectAction = selectAction;

            UpdateDefinitions();

            Arrange(null);

            Layout.Current.ShowPopup(this, closeOnOutsideClick: true, dimBehind: true);
        }

        /// <summary>
        /// Shows the alternatives to a plugin (its category), with a button for every category (in its chain's order,
        /// if it's in one); selectAction gets the chosen plugin's name.
        /// </summary>
        public void ShowSwap(IAudioPlugin plugin, string chainName, Action<string> selectAction)
        {
            this.chainName = chainName;
            this.selectAction = selectAction;

            UpdateDefinitions();

            Arrange(plugin.Category ?? "");

            Layout.Current.ShowPopup(this, closeOnOutsideClick: true, dimBehind: true);
        }

        /// <summary>Called by the layout once the popup is shown.</summary>
        public void Opened()
        {
        }

        // Puts the sections in rows: only the one category with "All plugins" under it, or (null) every category in
        // the chain's order
        void Arrange(string onlyCategory)
        {
            ordered.Clear();

            if (onlyCategory != null)
            {
                foreach (PluginSection section in sections)
                {
                    if (section.Category == onlyCategory)
                        ordered.Add(section);
                }
            }
            else
            {
                if ((chainName != null) && ChainCategoryOrder.TryGetValue(chainName, out string[] chainOrder))
                {
                    foreach (string category in chainOrder)
                    {
                        foreach (PluginSection section in sections)
                        {
                            if (section.Category == category)
                                ordered.Add(section);
                        }
                    }
                }

                foreach (PluginSection section in sections)
                {
                    if (!ordered.Contains(section))
                        ordered.Add(section);
                }
            }

            foreach (HorizontalStack row in rows)
            {
                row.Children.Clear();
            }

            rowStack.Children.Clear();

            // Across, to a new row when the next section wouldn't fit
            float maxWidth = Layout.Current.Bounds.Width - (2 * WindowMargin) - ContentPadding.Left - ContentPadding.Right;
            float rowWidth = 0;
            int rowIndex = -1;

            foreach (PluginSection section in ordered)
            {
                // Its tiles in as many rows as it takes to fit (a narrow window: a phone)
                section.Wrap(maxWidth);

                float width = section.TilesWidth;

                if ((rowIndex < 0) || ((rowWidth + SectionSpacing + width) > maxWidth))
                {
                    rowIndex++;

                    if (rowIndex == rows.Count)
                        rows.Add(new HorizontalStack { ChildSpacing = SectionSpacing });

                    rowStack.Children.Add(rows[rowIndex]);

                    rowWidth = width;
                }
                else
                {
                    rowWidth += SectionSpacing + width;
                }

                rows[rowIndex].Children.Add(section);
            }

            if ((onlyCategory != null) && (ordered.Count < sections.Count))
                rowStack.Children.Add(allPluginsButton);
        }

        /// <summary>A category's header over its plugins, in rows (one, unless they don't fit: <see cref="Wrap"/>).</summary>
        class PluginSection : VerticalStack
        {
            public string Category { get; private set; }

            /// <summary>The width of its widest row of plugins (each tile as wide as its content: its name, its controls).</summary>
            public float TilesWidth { get; private set; }

            VerticalStack tileRowStack;

            // Rows of tiles, reused each time it's wrapped (made as more are needed)
            List<HorizontalStack> tileRows = new List<HorizontalStack>();

            List<MiniPluginInterface> tiles = new List<MiniPluginInterface>();
            List<float> tileWidths = new List<float>();

            public PluginSection(string category)
            {
                Category = category;

                // Its header lines up with those beside it, also when one has more rows
                VerticalAlignment = EVerticalAlignment.Top;
                ChildSpacing = 2;

                Children.Add(new TextBlock(string.IsNullOrEmpty(category) ? "Other" : category)
                {
                    TextColor = Layout.Current.Theme.Text
                });

                tileRowStack = new VerticalStack { ChildSpacing = TileSpacing };
                Children.Add(tileRowStack);
            }

            public void AddPlugin(IAudioPlugin plugin, Action clickAction)
            {
                MiniPluginInterface tile = new MiniPluginInterface(plugin)
                {
                    HighlightOnHover = true,
                    ClickAction = clickAction
                };

                tile.GetSize(out float tileWidth, out _);

                tiles.Add(tile);
                tileWidths.Add(tileWidth);
            }

            /// <summary>
            /// Puts its tiles in rows, across, to a new row when the next wouldn't fit the width (a row has at least
            /// one); <see cref="TilesWidth"/> is then the widest row's.
            /// </summary>
            public void Wrap(float maxWidth)
            {
                foreach (HorizontalStack row in tileRows)
                {
                    row.Children.Clear();
                }

                tileRowStack.Children.Clear();

                TilesWidth = 0;

                float rowWidth = 0;
                int rowIndex = -1;

                for (int i = 0; i < tiles.Count; i++)
                {
                    float width = tileWidths[i];

                    if ((rowIndex < 0) || ((rowWidth + TileSpacing + width) > maxWidth))
                    {
                        rowIndex++;

                        if (rowIndex == tileRows.Count)
                            tileRows.Add(new HorizontalStack { ChildSpacing = TileSpacing });

                        tileRowStack.Children.Add(tileRows[rowIndex]);

                        rowWidth = width;
                    }
                    else
                    {
                        rowWidth += TileSpacing + width;
                    }

                    tileRows[rowIndex].Children.Add(tiles[i]);

                    TilesWidth = Math.Max(TilesWidth, rowWidth);
                }
            }

            /// <summary>The height of its tallest tile, as its content makes it.</summary>
            public float TallestTile()
            {
                float height = 0;

                foreach (MiniPluginInterface tile in tiles)
                {
                    tile.GetSize(out _, out float tileHeight);

                    height = Math.Max(height, tileHeight);
                }

                return height;
            }

            /// <summary>Makes every tile at least the height (the tallest tile's of all sections).</summary>
            public void SetTileHeight(float height)
            {
                foreach (MiniPluginInterface tile in tiles)
                    tile.MinHeight = height;
            }
        }


    }
}
