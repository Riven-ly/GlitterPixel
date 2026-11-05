using System;
using System.Collections.Generic;

namespace GlitterPixel
{
    // ColoringSkin's source launch_entries / owner / pending-entry rules; no extra UI.
    public sealed class GlitterLaunchEntries
    {
        readonly GlitterPlayer player;
        readonly Action save;
        readonly HashSet<object> owners=new HashSet<object>();
        public string PendingEntryId {get;private set;}="";
        public string CurrentEntryId {get;private set;}="";
        public bool HasOwners=>owners.Count>0;
        public string CurrentVariant=>player.skin=="gem"?player.gemVariant:GlitterArtworkCache.DefaultVariant(player.skin);
        public GlitterLaunchEntries(GlitterPlayer player,Action save){this.player=player;this.save=save;}
        public static bool Resolve(string entry,out string skin,out string variant)
        {
            skin=entry=="gem_multiline"?"gem":entry;variant=entry=="gem_multiline"?"multiline":skin=="yarn"?"thread":"single";
            return skin=="gem"||skin=="yarn"||skin=="shimmer";
        }
        public bool Apply(string entry)
        {
            if(!Resolve(entry,out string skin,out string variant))return false;
            if(owners.Count>0){PendingEntryId=entry;return true;}
            if(player.skin!=skin||CurrentVariant!=variant)
            {player.skin=skin;if(skin=="gem")player.gemVariant=variant;save();}
            CurrentEntryId=entry;PendingEntryId="";return true;
        }
        public void Acquire(object owner)
        {if(owners.Count==0&&PendingEntryId.Length>0)Apply(PendingEntryId);owners.Add(owner);}
        public void Release(object owner)=>owners.Remove(owner);
        public void ActiveSelectionAccepted()=>PendingEntryId="";
    }
}
