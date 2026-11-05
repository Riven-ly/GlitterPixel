using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    public static class GlitterDataVerification
    {
        [Serializable] class Group { public long centerColorArgb;public int pixelCount; }
        [Serializable] class Pixel { public int positionX,positionY,groupIndex;public long originalColorArgb; }
        [Serializable] class Fixture { public int width,height;public Group[] groups;public Pixel[] pixelItems;public int[] componentCounts; }
        [MenuItem("Glitter Pixel/Verification/03 Original board data")]
        public static void Verify()
        {
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,"..","work","glitter-pixel","verification"));
            foreach(string name in new[]{"artwork_072","artwork_013"})
            {
                var fixture=JsonUtility.FromJson<Fixture>(File.ReadAllText(Path.Combine(root,name+"-original.json")));
                var board=GlitterBoard.Load(name);
                Require(board.Width==fixture.width&&board.Height==fixture.height&&board.GroupColors.Length==fixture.groups.Length,name+" dimensions / groups");
                for(int g=0;g<fixture.groups.Length;g++)
                {
                    uint packed=unchecked((uint)fixture.groups[g].centerColorArgb);
                    var expected=new Color32((byte)(packed>>16),(byte)(packed>>8),(byte)packed,(byte)(packed>>24));
                    Require(board.GroupColors[g].Equals(expected),name+" group color "+g);
                    Require(board.Pixels[g].Count==fixture.groups[g].pixelCount,name+" group size "+g);
                    Require(board.ComponentCounts[g]==fixture.componentCounts[g],name+" component count "+g);
                }
                for(int i=0;i<fixture.pixelItems.Length;i++)
                {
                    var p=fixture.pixelItems[i];uint packed=unchecked((uint)p.originalColorArgb);
                    var color=new Color32((byte)(packed>>16),(byte)(packed>>8),(byte)packed,(byte)(packed>>24));
                    Require(board.Colors[i].Equals(color)&&board.Groups[i]==p.groupIndex,name+" pixel "+i);
                }
            }
            for(int group=0;group<3;group++)
            {
                var levels=GlitterLevel.Load(group);Require(levels.Length==100,"Catalog size");
                for(int i=0;i<levels.Length;i++)
                {
                    var b=GlitterBoard.Load(levels[i].artwork_id);
                    Require(levels[i].level_id=="level_"+(i+1).ToString("000"),"Level order");
                    Require(b.Width==levels[i].grid_width&&b.Height==levels[i].grid_height,"Catalog image dimensions");
                }
            }
            File.WriteAllText(Path.Combine(root,"data-unity-result.json"),"{\"success\":true,\"fixturesMatchOriginal\":true,\"catalogReferencesResolve\":true,\"scope\":\"03 data only; no visual validation\"}");
            Debug.Log("[GlitterPixel 03] Unity board data matches unmodified original GDScript fixtures. Catalog references resolve. Visual validation remains separate.");
        }
        static void Require(bool value,string detail){if(!value)throw new InvalidDataException("[GlitterPixel 03] "+detail);}
    }
}
