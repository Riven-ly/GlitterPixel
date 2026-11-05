using System;
using System.Collections.Generic;
using UnityEngine;

namespace GlitterPixel
{
    // tutorial_color_target.gd: visible 8-connected components, interior depth and nearest-selected exclusion.
    public static class GlitterTutorialTarget
    {
        static readonly Vector2Int[] Neighbors={new Vector2Int(-1,-1),new Vector2Int(0,-1),new Vector2Int(1,-1),new Vector2Int(-1,0),new Vector2Int(1,0),new Vector2Int(-1,1),new Vector2Int(0,1),new Vector2Int(1,1)};
        static readonly Vector2Int[] Cardinals={Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down};
        static bool Approx(float a,float b)=>a==b||Mathf.Abs(a-b)<Mathf.Max(.00001f,.00001f*Mathf.Abs(a));
        public static int Find(GlitterBoardView board,float pixelsPerUnit,int selected,Rect area,Vector2 focus,Func<Vector2,bool> overUI,float searchScale=-1,Func<int,bool> accept=null)
        {
            if(area.width<=0||area.height<=0)return -1;
            var b=board.State.Board;var state=board.State;float scale=searchScale>0?searchScale:board.Zoom;
            float cellSize=board.CellSize*pixelsPerUnit;Vector2 origin=board.ScreenCenter(0)-new Vector2(cellSize*.5f,-cellSize*.5f);
            var low=new Vector2Int(Mathf.Clamp(Mathf.FloorToInt((area.xMin-origin.x)/cellSize),0,b.Width-1),Mathf.Clamp(Mathf.FloorToInt((origin.y-area.yMax)/cellSize),0,b.Height-1));
            var high=new Vector2Int(Mathf.Clamp(Mathf.CeilToInt((area.xMax-origin.x)/cellSize),0,b.Width-1),Mathf.Clamp(Mathf.CeilToInt((origin.y-area.yMin)/cellSize),0,b.Height-1));
            var seen=new HashSet<int>();int best=-1,bestCount=0;float bestDistance=float.PositiveInfinity,focusRadius=cellSize*cellSize*.51f;
            bool SelectedNear(int cell)=>GlitterRules.Nearest(state,b.Cell(cell),selected,scale)>=0;
            for(int y=low.y;y<=high.y;y++)for(int x=low.x;x<=high.x;x++)
            {
                int seed=b.Index(x,y);if(seen.Contains(seed)||!state.CanFill(seed))continue;int group=b.Groups[seed];
                if(group==selected||accept!=null&&!accept(group))continue;
                var cells=new List<int>();var queue=new List<int>{seed};seen.Add(seed);
                for(int head=0;head<queue.Count;head++)
                {
                    int cell=queue[head];var point=board.ScreenCenter(cell);if(!area.Contains(point)||overUI(point))continue;cells.Add(cell);var p=b.Cell(cell);
                    foreach(var offset in Neighbors)
                    {
                        var next=p+offset;if(next.x<low.x||next.y<low.y||next.x>high.x||next.y>high.y)continue;
                        int index=b.Index(next.x,next.y);if(seen.Contains(index)||!state.CanFill(index)||b.Groups[index]!=group)continue;
                        seen.Add(index);queue.Add(index);
                    }
                }
                if(cells.Count==0||cells.Count<bestCount)continue;
                var depths=InteriorDepths(b,cells);Vector2 center=Vector2.zero;foreach(int cell in cells)center+=b.Cell(cell);center/=cells.Count;
                int candidate=-1,candidateDepth=-1;float nearestCenter=float.PositiveInfinity,nearest=float.PositiveInfinity;
                foreach(int cell in cells)
                {
                    var p=b.Cell(cell);bool interior=true;foreach(var offset in Cardinals){int neighbor=b.Index(p.x+offset.x,p.y+offset.y);if(!depths.ContainsKey(neighbor)){interior=false;break;}}
                    if(!interior)continue;float distance=(board.ScreenCenter(cell)-focus).sqrMagnitude;
                    if(distance>focusRadius||distance>nearest&&!Approx(distance,nearest))continue;float centerDistance=((Vector2)p-center).sqrMagnitude;
                    if(candidate>=0&&Approx(distance,nearest)){var other=b.Cell(candidate);if(p.y>other.y||p.y==other.y&&centerDistance>=nearestCenter)continue;}
                    if(SelectedNear(cell))continue;candidate=cell;nearest=distance;nearestCenter=centerDistance;
                }
                if(candidate>=0)
                {if(cells.Count>bestCount||nearest<bestDistance){best=candidate;bestCount=cells.Count;bestDistance=nearest;}continue;}
                foreach(int cell in cells)
                {
                    int depth=depths[cell];float centerDistance=((Vector2)b.Cell(cell)-center).sqrMagnitude;
                    if(depth<candidateDepth||depth==candidateDepth&&centerDistance>nearestCenter+.0001f)continue;
                    float distance=(board.ScreenCenter(cell)-focus).sqrMagnitude;
                    if(depth==candidateDepth&&Approx(centerDistance,nearestCenter)&&distance>=nearest)continue;
                    if(SelectedNear(cell))continue;candidate=cell;candidateDepth=depth;nearestCenter=centerDistance;nearest=distance;
                }
                if(candidate>=0&&(cells.Count>bestCount||nearest<bestDistance)){best=candidate;bestCount=cells.Count;bestDistance=nearest;}
            }
            return best;
        }
        static Dictionary<int,int> InteriorDepths(GlitterBoard board,List<int> cells)
        {
            var depths=new Dictionary<int,int>();var queue=new List<int>();foreach(int cell in cells)depths[cell]=-1;
            foreach(int cell in cells)
            {
                var p=board.Cell(cell);foreach(var offset in Neighbors)
                {if(!depths.ContainsKey(board.Index(p.x+offset.x,p.y+offset.y))){depths[cell]=0;queue.Add(cell);break;}}
            }
            for(int head=0;head<queue.Count;head++)
            {
                int cell=queue[head];var p=board.Cell(cell);foreach(var offset in Neighbors)
                {int next=board.Index(p.x+offset.x,p.y+offset.y);if(depths.TryGetValue(next,out int depth)&&depth<0){depths[next]=depths[cell]+1;queue.Add(next);}}
            }
            return depths;
        }
    }
}
