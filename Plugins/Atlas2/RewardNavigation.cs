// Based on Atlas by yokkenUA (https://github.com/yokkenUA/Atlas). FCL 1.0, see AtlasNavigation.LICENSE.txt.
namespace Atlas2
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using System.Runtime.InteropServices;
    using GameHelper;
    using ImGuiNET;
    using Grid = GameOffsets.Natives.StdTuple2D<int>;

    // One foreground-only drag at a time. Re-read the atlas after every drag.
    public sealed partial class Atlas2
    {
        private Grid? panGrid, flashGrid;
        private Vector2 panMouse, dragStart, dragEnd, lastSent, previousTarget;
        private long nextPan, dragTime, panDeadline, messageUntil, flashUntil;
        private int stalled;
        private nint dragging, panWindow;
        private uint panPid;
        private string panMessage;

        [DllImport("user32.dll", EntryPoint="PostMessageW")]
        private static extern bool SendAtlasMessage(nint hwnd, uint message, nint buttons, nint point);
        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(nint window, out uint pid);

        private static uint ForegroundPid()
        {
            GetWindowThreadProcessId(GetForegroundWindow(),out var pid);
            return pid;
        }

        [DllImport("user32.dll")]
        private static extern bool IsIconic(nint window);

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out System.Drawing.Point point);

        private static bool AllowAtlasFocus(uint foreground, uint game, uint overlay) =>
            game != 0 && foreground != 0 && (foreground == game || foreground == overlay);

        private static bool IsGameWindow(nint window, uint pid) =>
            window != 0 && pid != 0 && GetWindowThreadProcessId(window, out var owner) != 0 && owner == pid;

        private static nint ResolveGameWindow(uint pid)
        {
            if (pid == 0) return 0;
            try
            {
                using var game = System.Diagnostics.Process.GetProcessById((int)pid);
                var window = game.MainWindowHandle;
                return IsGameWindow(window, pid) ? window : 0;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                return 0;
            }
        }

        private static nint Pack(Vector2 p) => (nint)(((int)p.Y<<16) | ((int)p.X & 65535));

        private void StartPan(Grid target)
        {
            CancelPan();
            panPid = Core.Process.Pid;
            panWindow = ResolveGameWindow(panPid);
            if (panWindow == 0 || !GetCursorPos(out var cursor))
            {
                CancelPan("无法获取游戏窗口或鼠标位置，请切回游戏重试");
                return;
            }
            panGrid=target;
            panMouse=new Vector2(cursor.X, cursor.Y);
            nextPan=Environment.TickCount64+180;
            panDeadline=nextPan+16000;
            previousTarget=new(float.NaN);
            stalled=0;
            fitRetries=0;
            flashGrid=null;
            messageUntil=0;
        }

        private void ReleaseDrag()
        {
            if (dragging==0) return;
            if (IsGameWindow(dragging, panPid)) SendAtlasMessage(dragging,0x202,0,Pack(lastSent));
            dragging=0;
        }

        private void CancelPan(string message=null)
        {
            ReleaseDrag();
            panGrid=null;
            panWindow=0;
            panPid=0;
            if (message!=null)
            {
                panMessage=message;
                messageUntil=Environment.TickCount64+3000;
            }
        }

        private readonly HashSet<Grid> visiblePanNodes = new();
        private int fitRetries;
        private static bool InView(Vector2 c, Vector2 size) =>
            c.X >= 0 && c.Y >= 0 && c.X < size.X && c.Y < size.Y;

        // Adapted from yokkenUA/Atlas AtlasGridFit and SolveAffine (FCL 1.0).
        private static Vector2? Locate(Grid target, Dictionary<Grid, Vector2> centers, Vector2 size,
            HashSet<Grid> visible, out int anchors, out int matches)
        {
            anchors = matches = 0;
            if (centers.TryGetValue(target, out var direct) && InView(direct, size) &&
                centers.Count(p => Vector2.DistanceSquared(p.Value, direct) < 16) == 1)
                return direct;

            var screen = centers.Where(p => InView(p.Value, size)).ToArray();
            List<(double Gx, double Gy, double Sx, double Sy)> Samples(bool onlyVisible) =>
                screen.Where(p => !onlyVisible || visible.Contains(p.Key))
                    .GroupBy(p => (Math.Round(p.Value.X / 4d), Math.Round(p.Value.Y / 4d)))
                    .Where(g => g.Count() == 1).Select(g => g.First())
                    .Select(p => ((double)p.Key.X, (double)p.Key.Y, (double)p.Value.X, (double)p.Value.Y))
                    .ToList();
            var points = Samples(true);
            if (points.Count < 12) points = Samples(false);
            anchors = points.Count;
            if (anchors < 12) return null;

            var tri = new List<(double Gx, double Gy, double Sx, double Sy)>(3);
            var best = new List<(double Gx, double Gy, double Sx, double Sy)>();
            var current = new List<(double Gx, double Gy, double Sx, double Sy)>();
            for (int i = 0; i < 150; i++)
            {
                tri.Clear();
                for (int k = 0; k < 3; k++) tri.Add(points[Random.Shared.Next(points.Count)]);
                if (!SolveAffine(tri, out var a, out var b, out var origin, 3)) continue;
                current.Clear();
                foreach (var q in points)
                {
                    var estimate = origin + a * (float)q.Gx + b * (float)q.Gy;
                    if (Vector2.DistanceSquared(estimate, new Vector2((float)q.Sx, (float)q.Sy)) <= 400)
                        current.Add(q);
                }
                if (current.Count > best.Count) (best, current) = (current, best);
                if (best.Count == points.Count) break;
            }

            matches = best.Count;
            if (!SolveAffine(best, out var dx, out var dy, out var offset, 8)) return null;
            if (dx.Length() < 10 || dy.Length() < 10 ||
                MathF.Abs(dx.X * dy.Y - dx.Y * dy.X) < .2f * dx.Length() * dy.Length()) return null;
            return offset + dx * target.X + dy * target.Y;
        }

        private static bool SolveAffine(List<(double Gx, double Gy, double Sx, double Sy)> pts, out Vector2 ax, out Vector2 ay, out Vector2 t, int minPts = 12)
        {
            ax = ay = t = default;
            int n = pts.Count;
            if (n < minPts)
                return false;
            double mgx = 0, mgy = 0, msx = 0, msy = 0;
            foreach (var p in pts)
            {
                mgx += p.Gx;
                mgy += p.Gy;
                msx += p.Sx;
                msy += p.Sy;
            }

            mgx /= n;
            mgy /= n;
            msx /= n;
            msy /= n;
            double gxx = 0, gxy = 0, gyy = 0, xgx = 0, xgy = 0, ygx = 0, ygy = 0;
            foreach (var p in pts)
            {
                double gx = p.Gx - mgx, gy = p.Gy - mgy, sx = p.Sx - msx, sy = p.Sy - msy;
                gxx += gx * gx;
                gxy += gx * gy;
                gyy += gy * gy;
                xgx += sx * gx;
                xgy += sx * gy;
                ygx += sy * gx;
                ygy += sy * gy;
            }

            double det = (gxx * gyy) - (gxy * gxy);
            if (det <= 1e-9 * gxx * gyy)
                return false;
            double a = ((xgx * gyy) - (xgy * gxy)) / det, b = ((xgy * gxx) - (xgx * gxy)) / det;
            double c2 = ((ygx * gyy) - (ygy * gxy)) / det, d = ((ygy * gxx) - (ygx * gxy)) / det;
            ax = new Vector2((float)a, (float)c2);   // screen delta per +1 grid X
            ay = new Vector2((float)b, (float)d);    // screen delta per +1 grid Y
            t = new Vector2((float)(msx - (a * mgx) - (b * mgy)), (float)(msy - (c2 * mgx) - (d * mgy)));
            return true;
        }

        private void AdvancePan(Dictionary<Grid,Vector2> centers,bool inventoryPanel,bool ritualLineMode,long now)
        {
            if(flashGrid is Grid done && now<flashUntil && centers.TryGetValue(done,out var hit))
            {
                var dl=ImGui.GetForegroundDrawList();
                dl.AddCircle(hit,32+6*MathF.Sin(now*.008f),0xff32dcff,48,4);
                dl.AddText(hit+new Vector2(28,-32),0xff32dcff,"目标");
            }
            if(panGrid is not Grid target)return;
            // Always address the original game window, never the active overlay.
            var hwnd = panWindow;
            if (Core.Process.Pid != panPid || !IsGameWindow(hwnd, panPid) || IsIconic(hwnd) ||
                !AllowAtlasFocus(ForegroundPid(), panPid, (uint)Environment.ProcessId))
            { CancelPan("游戏窗口已切换，定位停止"); return; }
            if (inventoryPanel) { CancelPan("请先关闭右侧面板再定位"); return; }
            if (ritualLineMode) { CancelPan("请先退出祭祀连线模式再定位"); return; }
            if (ImGui.IsKeyDown(ImGuiKey.Escape)) { CancelPan("已按 Esc 停止定位"); return; }
            if (!GetCursorPos(out var cursor) || Vector2.DistanceSquared(new Vector2(cursor.X, cursor.Y), panMouse) > 225)
            { CancelPan("鼠标已移动，定位停止"); return; }
            if(now>panDeadline){CancelPan("定位超时，请缩小地图后重试");return;}
            if(dragging!=0)
            {
                float t=Math.Clamp((now-dragTime)/190f,0,1);
                lastSent=Vector2.Lerp(dragStart,dragEnd,t);
                if(!SendAtlasMessage(hwnd,0x200,1,Pack(lastSent))){CancelPan("地图拖动失败");return;}
                if(t>=1){ReleaseDrag();nextPan=now+230;}
                return;
            }
            if(now<nextPan || ImGui.IsMouseDown(ImGuiMouseButton.Left))return;
            var size=ImGui.GetIO().DisplaySize;
            if (Locate(target, centers, size, visiblePanNodes, out int anchors, out int matches)
                is not Vector2 at || !float.IsFinite(at.X + at.Y))
            {
                if (++fitRetries < 6)
                {
                    nextPan = now + 200;
                    return;
                }
                CancelPan(anchors < 12 ? $"屏内有效节点 {anchors}/12，请缩小地图后重试"
                    : $"坐标拟合失败，匹配 {matches}/{anchors}，请移动地图后重试");
                return;
            }
            fitRetries = 0;
            var delta=size*.5f-at;
            if(delta.Length()<42)
            {
                if(!centers.TryGetValue(target,out var live) || Vector2.Distance(live,at)>40)
                {CancelPan("已到记忆位置，目标尚未加载");return;}
                flashGrid=target;flashUntil=now+4000;
                CancelPan();return;
            }
            stalled=Vector2.DistanceSquared(previousTarget,at)<100?stalled+1:0;
            if(stalled>=3){CancelPan("地图没有移动，请检查遮挡或边界");return;}
            previousTarget=at;
            var move=delta/MathF.Max(1,MathF.Max(MathF.Abs(delta.X)/(.42f*size.X),MathF.Abs(delta.Y)/(.48f*size.Y)));
            var start=(size-move)*.5f;
            for(int i=0;i<100;i++)
            {
                var point=start+new Vector2((i%10-5)*19,(i/10-5)*19);
                var end=point+move;
                bool Safe(Vector2 p)=>p.X>size.X*.2f && p.X<size.X*.8f && p.Y>size.Y*.15f && p.Y<size.Y*.85f;
                if(!Safe(point)||!Safe(end)||centers.Values.Any(c=>Vector2.DistanceSquared(c,point)<2304))continue;
                dragStart=lastSent=point;
                dragEnd=end;
                dragTime=now;
                if(SendAtlasMessage(hwnd,0x200,0,Pack(point)) && SendAtlasMessage(hwnd,0x201,1,Pack(point))) dragging=hwnd;
                else CancelPan("无法拖动地图");
                return;
            }
            CancelPan("没有空白拖动区域，请调整地图缩放");
        }
    }
}
