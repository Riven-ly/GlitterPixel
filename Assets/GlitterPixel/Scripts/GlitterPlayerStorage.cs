using System;

namespace GlitterPixel
{
    public partial class GlitterPlayer
    {
        [NonSerialized] string profilePath;
        [NonSerialized] bool preserveProfileBackup;
        public string LoadedProfilePath {get;private set;}="";
        public int LoadedSchemaVersion {get;internal set;}
        public bool LoadedFromBackup {get;private set;}
        internal string ProfilePath=>profilePath??SavePath;
        internal bool PreserveProfileBackup=>preserveProfileBackup;
        internal void BindProfile(string primary,string loaded,bool backup)
        {profilePath=primary;LoadedProfilePath=loaded;LoadedFromBackup=preserveProfileBackup=backup;}
        internal void ProfileSaved(){preserveProfileBackup=false;}
        public static GlitterPlayer Load(GlitterConfig config,string path)=>GlitterProfileStorage.Load(config,path);
    }
}
