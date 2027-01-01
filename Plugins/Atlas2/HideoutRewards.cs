// <copyright file="HideoutRewards.cs" company="None">
// Copyright (c) None. All rights reserved.
// </copyright>

namespace Atlas2
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Globalization;
    using System.Linq;
    using System.Numerics;
    using GameHelper.RemoteObjects.States.InGameStateObjects;
    using GameHelper.RemoteObjects.UiElement;
    using GameHelper.Utils;
    using ImGuiNET;
    using Grid = GameOffsets.Natives.StdTuple2D<int>;

    public sealed partial class Atlas2
    {
        private sealed class HideoutEntry(int index, Grid grid, AtlasPlayerHideout data)
        {
            public int Index { get; } = index;
            public Grid Grid { get; } = grid;
            public string Owner { get; } = data.Owner ?? "";
            public string Reward { get; } = string.IsNullOrWhiteSpace(data.RewardName) ? "?" : data.RewardName;
            public List<Grid> Path { get; set; }
            public int Hops => Path == null ? int.MaxValue : Path.Count - 1;
            public string Distance => Path == null ? "—" : Hops.ToString(CultureInfo.InvariantCulture);
        }

        private readonly List<HideoutEntry> hideouts = new();
        // Child indices change when panning streams a region back in.
        private Grid? selectedHideout;
        private string hideoutFilter = string.Empty;

        private void DrawHideoutRoute(ImDrawListPtr draw, Dictionary<Grid, Vector2> centers,
            RectangleF bounds, float scale, Vector2 player)
        {
            var path = hideouts.FirstOrDefault(h => h.Grid.Equals(selectedHideout.Value))?.Path;
            if (path == null)
                return;

            var gold = ImGuiHelper.Color(new Vector4(1f, 0.8f, 0.2f, 1f));
            DrawNodePath(draw, path, centers, gold, MathF.Max(1.5f, scale * Settings.PathLineThickness * 2f), bounds);
            if (!centers.TryGetValue(path[0], out var start))
                return;

            draw.ChannelsSetCurrent(ChannelLines);
            var display = ImGui.GetIO().DisplaySize;
            var thickness = MathF.Max(2f, 2.5f * scale);
            if (start.X < 0 || start.Y < 0 || start.X > display.X || start.Y > display.Y ||
                Vector2.Distance(player, start) >= 0.7f * MathF.Min(display.X, display.Y))
                DrawAtlasLine(draw, player, start, gold, thickness, PathOutlineWidth, ImGuiHelper.Color(Settings.PathOutlineColor));
            draw.AddCircle(start, 16f * scale, gold, 0, thickness);
            draw.AddCircle(start, 20f * scale, gold, 0, thickness * 0.5f);
        }

        private void DrawHideoutLabels(ImDrawListPtr draw, UiElementBase atlas,
            Dictionary<Grid, Vector2> centers, RectangleF panel, float scale)
        {
            draw.ChannelsSetCurrent(ChannelLabels);
            foreach (var h in hideouts)
            {
                if (h.Index < 0 || !centers.TryGetValue(h.Grid, out var center) || !panel.Contains(center.X, center.Y))
                    continue;

                var widget = atlas[h.Index];
                if (widget == null)
                    continue;

                var text = (IsNew(h) ? "新 · " : "★ ") + h.Reward;
                var size = ImGui.CalcTextSize(text);
                var pos = center - new Vector2(size.X * 0.5f, widget.Size.Y * 0.5f + size.Y + 6f * scale);
                var padding = new Vector2(4, 2) * scale;
                bool selected = Settings.ShowHideoutRewardsWindow && selectedHideout.Equals(h.Grid);
                var background = selected ? new Vector4(0.45f, 0.3f, 0f, 0.95f) : new Vector4(0.1f, 0.08f, 0.02f, 0.9f);
                draw.AddRectFilled(pos - padding, pos + size + padding, ImGuiHelper.Color(background), 3f);
                draw.AddRect(pos - padding, pos + size + padding, ImGuiHelper.Color(new Vector4(1f, 0.8f, 0.2f, 1f)), 3f);
                draw.AddText(pos, ImGuiHelper.Color(new Vector4(1f, 0.9f, 0.6f, 1f)), text);
            }
        }

        private IEnumerable<List<HideoutEntry>> FilterHideouts()
        {
            var query = hideoutFilter.Trim();
            return hideouts.Where(h => h.Reward.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || h.Owner.Contains(query, StringComparison.OrdinalIgnoreCase))
                .GroupBy(h => h.Reward)
                .Select(group => group.OrderBy(h => h.Hops).ThenBy(h => h.Owner).ToList())
                .OrderBy(group => group[0].Hops)
                .ThenBy(group => group[0].Reward, StringComparer.OrdinalIgnoreCase);
        }

        private void DrawHideoutWindow()
        {
            ImGui.SetNextWindowSize(new Vector2(475, 390), ImGuiCond.FirstUseEver);
            if (!ImGui.Begin(Loc.Title("atlas.hideout_title", "Hideout rewards", "Atlas2HideoutRewards"),
                ref Settings.ShowHideoutRewardsWindow))
            {
                ImGui.End();
                return;
            }

            if(ImGui.SmallButton("奖励列表")) showContent=false;
            ImGui.SameLine();
            if(ImGui.SmallButton($"地图记忆 ({journal.Count})###atlasJournal")) showContent=true;
            ImGui.SameLine();
            if(ImGui.SmallButton("全部已读")) foreach(var h in hideouts) MarkSeen(h);
            if (showContent)
            {
                ImGui.TextDisabled(filePath==null ? "记忆未启用或赛季未识别" : scope+" · 双击定位，记录仅保存在本机");
                ImGui.SetNextItemWidth(-1);
                ImGui.InputTextWithHint("##atlasNotes","搜索地图名或内容",ref contentQuery,128);
                if(ImGui.BeginChild("##atlasNoteRows"))
                {
                    foreach(var (grid,n) in journal)
                    {
                        var name=WorldAreaNames.GetDisplayName(n.Area);
                        var text=NodeLabel(n.Area,name)+"   "+n.Content;
                        if(!text.Contains(contentQuery,StringComparison.OrdinalIgnoreCase) &&
                           !name.Contains(contentQuery,StringComparison.OrdinalIgnoreCase) &&
                           !MapAlias(name).Contains(contentQuery,StringComparison.OrdinalIgnoreCase))continue;
                        ImGui.Selectable($"{text} ({n.X},{n.Y})###memo{n.X}_{n.Y}");
                        if(ImGui.IsItemHovered() && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))StartPan(grid);
                    }
                }
                ImGui.EndChild();
                ImGui.End();
                return;
            }
            ImGui.TextDisabled("单击选路线 · 双击定位 · 移动鼠标或 Esc 停止");
            var clear = L("atlas.hideout_clear_route", "Clear route");
            ImGui.SetNextItemWidth(MathF.Max(80f, ImGui.GetContentRegionAvail().X - ImGui.CalcTextSize(clear).X - 24f));
            ImGui.InputTextWithHint("##hideoutFilter", L("atlas.hideout_filter", "Filter by reward or owner…"), ref hideoutFilter, 128);
            ImGui.SameLine();
            if (ImGui.Button(clear))
            { selectedHideout = null; CancelPan(); }
            ImGui.TextDisabled(Loc.F("atlas.hideout_count", "Player hideouts in the loaded area ({0})", hideouts.Count));

            if (ImGui.BeginTable("##hideouts", 3, ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.ScrollY))
            {
                ImGui.TableSetupScrollFreeze(0, 1);
                ImGui.TableSetupColumn(L("atlas.hideout_col_reward", "Reward"), ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn(L("atlas.hideout_col_count", "Hideouts"), ImGuiTableColumnFlags.WidthFixed);
                ImGui.TableSetupColumn(L("atlas.hideout_col_away", "Maps away"), ImGuiTableColumnFlags.WidthFixed);
                ImGui.TableHeadersRow();
                foreach (var group in FilterHideouts())
                {
                    ImGui.TableNextRow();
                    ImGui.TableNextColumn();
                    bool fresh=group.Any(IsNew);
                    bool expanded = ImGui.TreeNodeEx((fresh?"新 · ":"")+group[0].Reward+"###reward"+group[0].Reward,
                        ImGuiTreeNodeFlags.SpanFullWidth | ImGuiTreeNodeFlags.OpenOnArrow | ImGuiTreeNodeFlags.OpenOnDoubleClick);
                    if (ImGui.IsItemHovered() && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
                        FocusReward(group[0]);
                    ImGui.TableNextColumn();
                    ImGui.TextUnformatted(group.Count.ToString(CultureInfo.InvariantCulture));
                    ImGui.TableNextColumn();
                    ImGui.TextUnformatted(group[0].Distance);
                    if (!expanded)
                        continue;

                    foreach (var h in group)
                    {
                        ImGui.TableNextRow();
                        ImGui.TableNextColumn();
                        bool selected = selectedHideout.Equals(h.Grid);
                        var owner = string.IsNullOrEmpty(h.Owner) ? "?" : h.Owner;
                        var prefix=(IsNew(h)?"新 · ":"")+(h.Index<0?"[记忆] ":"");
                        if (ImGui.Selectable($"{prefix}{owner}  ({h.Grid.X}, {h.Grid.Y})###ho{h.Grid.X}_{h.Grid.Y}",
                            selected, ImGuiSelectableFlags.SpanAllColumns | ImGuiSelectableFlags.AllowDoubleClick))
                        {
                            if (ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left)) FocusReward(h);
                            else selectedHideout = selected ? null : h.Grid;
                            MarkSeen(h);
                        }

                        ImGui.TableNextColumn();
                        ImGui.TableNextColumn();
                        ImGui.TextUnformatted(h.Distance);
                    }

                    ImGui.TreePop();
                }

                ImGui.EndTable();
            }

            ImGui.End();
        }
    }
}
