// Based on Atlas by yokkenUA (https://github.com/yokkenUA/Atlas). FCL 1.0, see AtlasNavigation.LICENSE.txt.
namespace Atlas2
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.IO;
    using System.Numerics;
    using System.Threading.Tasks;
    using GameHelper;
    using GameHelper.Utils;
    using GameHelper.RemoteObjects.States.InGameStateObjects;
    using ImGuiNET;
    using Newtonsoft.Json;
    using Grid = GameOffsets.Natives.StdTuple2D<int>;

    // Keep snapshots detached from game objects. Only a live accessible map can start a route.
    public sealed partial class Atlas2
    {
        private sealed record Place(int X, int Y);
        private sealed record AreaNote(int X, int Y, string Area, string Content, Place[] Links,
            string Owner, string Reward, short? Key, bool Seen);
        private readonly Dictionary<Grid, AreaNote> journal = new();
        private bool atlasOpen, dirtyJournal;
        private string scope, journalError, contentQuery = "";
        private long checkAt, writeAt;
        private Task writer = Task.CompletedTask;
        private string filePath;
        private bool showContent;
        private readonly HashSet<Grid> seenThisSession = new();

        private void CheckJournal()
        {
            long now = Environment.TickCount64;
            if (now < checkAt) return;
            checkAt = now + 1200;
            var league = Core.States.InGameStateObject.CurrentAreaInstance.ServerDataObject?.AtlasLeague;
            var newScope = !Settings.RememberAtlas || string.IsNullOrEmpty(league) ? "" : league;
            if (newScope == scope) return;
            SaveJournal(true);
            journal.Clear();
            seenThisSession.Clear();
            nodeCache.Clear();
            hideouts.Clear();
            selectedHideout = null;
            CancelPan();
            scope = newScope;
            dirtyJournal = false;
            journalError = null;
            filePath = null;
            if (scope.Length == 0) return;
            string id = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(scope)));
            filePath = Path.Join(DllDirectory,"config","atlas-memory",id+".json");
            if (!File.Exists(filePath)) return;
            try
            {
                var data = JsonConvert.DeserializeObject<AreaNote[]>(File.ReadAllText(filePath));
                foreach (var n in data ?? Array.Empty<AreaNote>())
                    if (n is { Area.Length: > 0, Links: not null } && n.Links.All(x => x != null))
                        journal[new Grid(n.X,n.Y)] = n;
            }
            catch (Exception ex) { journalError = ex.Message; }
        }

        private void SaveJournal(bool flush)
        {
            if (filePath == null || (!flush && Environment.TickCount64 < writeAt)) return;
            if (!writer.IsCompleted && !flush) return;
            if (flush || writer.IsCompleted)
            {
                try { writer.GetAwaiter().GetResult(); }
                catch (Exception e) { journalError = e.Message; dirtyJournal = true; }
            }
            if (!dirtyJournal) return;
            string path = filePath;
            var snapshot = journal.Values.ToArray();
            dirtyJournal = false;
            writeAt = Environment.TickCount64 + 5000;
            writer = Task.Run(() =>
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var temp = path + ".tmp";
                File.WriteAllText(temp, JsonConvert.SerializeObject(snapshot));
                File.Move(temp,path,true);
            });
            if (flush)
            {
                try { writer.GetAwaiter().GetResult(); }
                catch (Exception e) { journalError = e.Message; dirtyJournal = true; }
            }
        }

        private void RememberNode(NodeData n)
        {
            if (filePath == null) return;
            if (string.IsNullOrEmpty(n.InternalId)) return;
            Grid g=n.GridPosition;
            var h=n.State == AtlasNodeState.CompletedBase ? null : n.Source.PlayerHideout;
            journal.TryGetValue(g,out var old);
            if (old?.Area == n.InternalId && h != null && string.IsNullOrWhiteSpace(h.RewardName) && old.Reward != null)
                return;
            var same = old != null && old.Area == n.InternalId && old.Owner == h?.Owner &&
                old.Reward == h?.RewardName && old.Key == h?.RewardKey;
            string contents = string.Join(" · ",n.ContentDisplay);
            if (same && old.Content == contents && old.Links.Length == n.ConnectedGridPositions.Count &&
                old.Links.Select(l => new Grid(l.X,l.Y)).SequenceEqual(n.ConnectedGridPositions)) return;
            journal[g]=new(g.X,g.Y,n.InternalId,contents,n.ConnectedGridPositions.Select(l=>new Place(l.X,l.Y)).ToArray(),
                h?.Owner,h?.RewardName,h?.RewardKey,same && old.Seen);
            dirtyJournal=true;
        }

        private void RestoreHideouts(HashSet<Grid> blocked, HashSet<Grid> noPass)
        {
            var tree=cachedBfsTree;
            if (journal.Count>0)
            {
                var combined=new Dictionary<Grid,List<Grid>>(cachedRouteGraph);
                foreach (var (grid,n) in journal)
                {
                    if (combined.ContainsKey(grid)) continue;
                    if (Settings.AvoidedMaps.Contains(WorldAreaNames.GetDisplayName(n.Area))) blocked.Add(grid);
                    if (RoutingExcludedMaps.Contains(n.Area)) noPass.Add(grid);
                    combined[grid]=n.Links.Select(p=>new Grid(p.X,p.Y)).ToList();
                    if (!string.IsNullOrWhiteSpace(n.Reward))
                        hideouts.Add(new HideoutEntry(-1,grid,new AtlasPlayerHideout(n.Owner,n.Key,n.Reward)));
                }
                if (combined.Count>cachedRouteGraph.Count) tree=MultiSourceBfs(combined,cachedAccessible,blocked,noPass);
            }
            foreach (var h in hideouts)
                h.Path=PathFromAccessible(h.Grid,tree,cachedAccessible);
            if (selectedHideout.HasValue && !hideouts.Any(h=>h.Grid.Equals(selectedHideout.Value))) selectedHideout=null;
        }

        private bool IsNew(HideoutEntry h) => h.Reward!="?" &&
            (journal.TryGetValue(h.Grid,out var n) ? !n.Seen : !seenThisSession.Contains(h.Grid));
        private void MarkSeen(HideoutEntry h)
        {
            if (!IsNew(h)) return;
            seenThisSession.Add(h.Grid);
            if (journal.TryGetValue(h.Grid,out var n)) { journal[h.Grid]=n with {Seen=true}; dirtyJournal=true; }
        }

        private static bool Valuable(string reward,string keywords)
        {
            if (string.IsNullOrWhiteSpace(reward)) return false;
            string Normalize(string text) => text.Replace(" ","").Replace("×","").Replace("10x","10").Replace("10X","10");
            var name=Normalize(reward);
            return (keywords??"").Split(new[]{',','，'},StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries)
                .Any(key=>name.Contains(Normalize(key),StringComparison.OrdinalIgnoreCase));
        }

        private void DrawJournalSettings()
        {
            ImGui.Checkbox("显示藏身处奖励入口和新增数量",ref Settings.HideoutShortcut);
            ImGui.Checkbox("高价值藏身处奖励提醒",ref Settings.AlertHideoutRewards);
            if (Settings.AlertHideoutRewards)
                ImGui.InputTextWithHint("奖励关键词","多个名称用逗号分隔",ref Settings.RewardKeywords,1024);
            if (ImGui.Checkbox("按赛季记住已加载的地图和藏身处",ref Settings.RememberAtlas)) checkAt=0;
            ImGui.TextDisabled("单击选择路线，双击定位。移动鼠标或按 Esc 停止。");
            if (journalError!=null) ImGui.TextWrapped("地图记忆读写失败："+journalError);
        }

        private void DrawRewardNotices()
        {
            var screen=ImGui.GetIO().DisplaySize;
            var flags=ImGuiWindowFlags.AlwaysAutoResize|ImGuiWindowFlags.NoSavedSettings|
                ImGuiWindowFlags.NoTitleBar|ImGuiWindowFlags.NoFocusOnAppearing;
            if (Settings.HideoutShortcut && !Settings.ShowHideoutRewardsWindow)
            {
                ImGui.SetNextWindowPos(new Vector2(12,screen.Y*.34f),ImGuiCond.FirstUseEver);
                if (ImGui.Begin("###AtlasRewardTab",flags))
                {
                    if (ImGui.Button($"藏身处  {hideouts.Count(IsNew)} / {hideouts.Count}###open")) Settings.ShowHideoutRewardsWindow=true;
                    if (ImGui.IsItemHovered()) ImGui.SetTooltip("新增 / 总数");
                }
                ImGui.End();
            }
            var alert=Settings.AlertHideoutRewards ? hideouts.Where(IsNew).Where(h=>Valuable(h.Reward,Settings.RewardKeywords))
                .OrderBy(h=>h.Hops).FirstOrDefault() : null;
            if (alert!=null || panGrid.HasValue || Environment.TickCount64<messageUntil)
            {
                ImGui.SetNextWindowPos(new Vector2(screen.X*.5f,65),ImGuiCond.Always,new Vector2(.5f,0));
                if (ImGui.Begin("###AtlasRewardAlert",flags))
                {
                    if (panGrid.HasValue) ImGui.TextUnformatted("正在定位，移动鼠标或按 Esc 停止");
                    else if (Environment.TickCount64<messageUntil) ImGui.TextUnformatted(panMessage);
                    else if (alert!=null)
                    {
                        ImGui.TextColored(new Vector4(1,.82f,.28f,1),"新奖励  "+alert.Reward);
                        ImGui.SameLine();
                        if (ImGui.Button("定位")) FocusReward(alert);
                        ImGui.SameLine();
                        if (ImGui.Button("已读")) MarkSeen(alert);
                    }
                }
                ImGui.End();
            }
        }

        private void FocusReward(HideoutEntry h)
        {
            selectedHideout=h.Grid;
            MarkSeen(h);
            StartPan(h.Grid);
        }
    }
}
