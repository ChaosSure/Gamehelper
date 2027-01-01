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
        private nint dragging;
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

        private static nint Pack(Vector2 p) => (nint)(((int)p.Y<<16) | ((int)p.X & 65535));

        private void StartPan(Grid target)
        {
            CancelPan();
            panGrid=target;
            panMouse=ImGui.GetMousePos();
            nextPan=Environment.TickCount64+180;
            panDeadline=nextPan+16000;
            previousTarget=new(float.NaN);
            stalled=0;
            flashGrid=null;
            messageUntil=0;
        }

        private void ReleaseDrag()
        {
            if (dragging==0) return;
            SendAtlasMessage(dragging,0x202,0,Pack(lastSent));
            dragging=0;
        }

        private void CancelPan(string message=null)
        {
            ReleaseDrag();
            panGrid=null;
            if (message!=null)
            {
                panMessage=message;
                messageUntil=Environment.TickCount64+3000;
            }
        }

        // Use a consensus of non-collinear triples. Unloaded map chunks often stack stale
        // coordinates in the corner; a single off-screen position cannot be trusted.
        private static Vector2? Locate(Grid target,Dictionary<Grid,Vector2> centers,Vector2 size)
        {
            bool Visible(Vector2 p)=>p.X>0 && p.X<size.X && p.Y>0 && p.Y<size.Y;
            if (centers.TryGetValue(target,out var direct) && Visible(direct) &&
                centers.Count(p=>Vector2.DistanceSquared(p.Value,direct)<16)==1) return direct;
            var points=centers.Where(p=>Visible(p.Value)).GroupBy(p=>((int)p.Value.X/6,(int)p.Value.Y/6))
                .Where(g=>g.Count()==1).Select(g=>g.First()).ToArray();
            if (points.Length<8) return null;
            var rng=new Random(42);
            int best=0;
            Vector2? prediction=null;
            for(int i=0;i<64;i++)
            {
                var a=points[rng.Next(points.Length)];
                var b=points[rng.Next(points.Length)];
                var c=points[rng.Next(points.Length)];
                float x1=b.Key.X-a.Key.X,y1=b.Key.Y-a.Key.Y,x2=c.Key.X-a.Key.X,y2=c.Key.Y-a.Key.Y;
                float det=x1*y2-y1*x2;
                if(MathF.Abs(det)<1) continue;
                var dx=((b.Value-a.Value)*y2-(c.Value-a.Value)*y1)/det;
                var dy=((c.Value-a.Value)*x1-(b.Value-a.Value)*x2)/det;
                if(dx.Length()<10 || dy.Length()<10 || MathF.Abs(dx.X*dy.Y-dx.Y*dy.X)<.2f*dx.Length()*dy.Length()) continue;
                Vector2 At(Grid g)=>a.Value+dx*(g.X-a.Key.X)+dy*(g.Y-a.Key.Y);
                int ok=0;
                foreach(var p in points) if(Vector2.DistanceSquared(At(p.Key),p.Value)<400) ok++;
                if(ok>best){best=ok;prediction=At(target);}
                if(best>.9f*points.Length)break;
            }
            return best>=Math.Max(7,points.Length/2)?prediction:null;
        }

        private void AdvancePan(Dictionary<Grid,Vector2> centers,bool obstructed)
        {
            long now=Environment.TickCount64;
            if(flashGrid is Grid done && now<flashUntil && centers.TryGetValue(done,out var hit))
            {
                var dl=ImGui.GetForegroundDrawList();
                dl.AddCircle(hit,32+6*MathF.Sin(now*.008f),0xff32dcff,48,4);
                dl.AddText(hit+new Vector2(28,-32),0xff32dcff,"目标");
            }
            if(panGrid is not Grid target)return;
            var hwnd=GetForegroundWindow();
            GetWindowThreadProcessId(hwnd,out var pid);
            if(obstructed || pid==0 || pid!=Core.Process.Pid || !Core.Process.Foreground ||
                Vector2.DistanceSquared(ImGui.GetMousePos(),panMouse)>64 || ImGui.IsKeyDown(ImGuiKey.Escape) ||
                (dragging!=0 && hwnd!=dragging))
            {CancelPan("定位已停止");return;}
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
            if(Locate(target,centers,size) is not Vector2 at || !float.IsFinite(at.X+at.Y))
            {CancelPan("无法确定地图位置，请缩小异界地图后重试");return;}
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
