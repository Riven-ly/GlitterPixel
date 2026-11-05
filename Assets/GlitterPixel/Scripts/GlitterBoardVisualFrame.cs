using UnityEngine;
namespace GlitterPixel
{
    /// <summary>Values projected by the local gameplay controller; effects do not reference views or business services.</summary>
    public struct GlitterBoardVisualFrame
    {
        public Vector2 Origin, Right, Down;
        public int Width;
        public float CellSize, BaseCell, Zoom, PixelsPerUnit;
        public string Skin, GemVariant;
        public Color32[] Colors;
        public bool Valid=>Width>0;
        public Vector2 ScreenCenter(int cell)=>Origin+Right*(cell%Width)+Down*(cell/Width);
        public static GlitterBoardVisualFrame Capture(GlitterBoardView board,float pixelsPerUnit,string variant)
        {
            if(board==null||board.State==null)return default;
            var b=board.State.Board;var o=board.ScreenCenter(0);
            return new GlitterBoardVisualFrame { Origin=o,Right=b.Width>1?board.ScreenCenter(1)-o:Vector2.right*board.CellSize*pixelsPerUnit,
                Down=b.Height>1?board.ScreenCenter(b.Width)-o:Vector2.down*board.CellSize*pixelsPerUnit,Width=b.Width,
                CellSize=board.CellSize,BaseCell=board.BaseCell,Zoom=board.Zoom,PixelsPerUnit=pixelsPerUnit,Skin=board.Skin,GemVariant=variant,Colors=b.GroupColors };
        }
    }
}
